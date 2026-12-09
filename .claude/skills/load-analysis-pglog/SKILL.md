---
name: load-analysis-pglog
description: 부하 회차 하나의 구간을 받아 로그 DB(PostgreSQL std_log 의 server_log, loadgen_log)를 읽어 서버 오류, LoadGen 오류의 소음과 실제 실패 분류, 실패율, world.summary 의 틱·단계·동기화·GC 구간 값을 뽑고 회차 폴더에 pglog.md 를 남긴다. "로그 분석해줘", "서버 에러 있었어", "실패한 유저 몇 명이야", "28번 회차 로그 봐줘", "world.summary 값 뽑아줘" 같은 요청에 쓴다. Prometheus 지표는 load-analysis-grafana 의, 느린 쿼리는 load-analysis-mysql 의 몫이고 합치는 것은 load-test-report 의 몫이다.
---

# PostgreSQL 로그 분석

> **사용자에게 물을 때는 질문 카드(`AskUserQuestion`)로 묻습니다.** 글로 번호 붙인 질문을 늘어놓지 않습니다. 카드 한 번에 4개까지, 질문마다 첫 선택지는 권하는 답("(권장)"과 근거), 직접 입력은 카드가 붙이는 "기타" 빈칸으로 받고, 질문은 그것만 읽어도 알게 씁니다. 자세한 규칙은 `load-test-start` 의 "사용자에게 묻는 법 (카드)"입니다(사용자 결정 2026-12-08).

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다** (CLAUDE.md, 2026-10-07). 이 스킬의 모든 판정과 제안은 이 목표 다음입니다. 50ms 를 넘은 틱이 하나라도 있으면 그 회차는 목표 미달이고, 전송 지연은 우선순위가 낮습니다.

부하 환경 로그 DB `std_log` 를 `load_postgres` MCP(`execute_sql`, unrestricted)로 읽어 회차 하나를 판정합니다. 서버 로그는 `server_log`, LoadGen 로그는 `loadgen_log` 입니다. 이 스킬의 값은 질의가 아니라 **오류를 소음과 실제 실패로 가르는 규칙**에 있습니다. 규칙은 `references/rules.md`, 질의는 `references/queries.md` 에 있습니다.

> 설계: `LoadGenTestServer/Docs/design/2026-09-22-load-run-analysis-skill.md` 4.2에서 4.5, `2026-09-23-post-test-analysis-skill-set.md` 2.1, 2.2
> 스키마: `LoadGenDocker/postgres/init/01-schema.sql`

## 지켜야 할 것 넷

1. **실패 수의 정본은 `scenario.end` 의 `outcome = 'Failed'` 입니다.** Error 건수로 실패를 세지 않습니다. 판정문은 항상 "들어온 유저 N명 중 실패 M명" 으로 씁니다.
2. **소음은 이름으로 외우지 않고 규칙으로 가릅니다.** 어제 소음이던 이벤트가 오늘 진짜 누락일 수 있습니다. 규칙은 `references/rules.md` 넷입니다.
3. **모든 질의를 구간으로 묶습니다.** 유저 ID(`qwerg0116` 같은)는 회차마다 다시 씁니다. 구간 없이 한 유저를 따라가면 다른 날 회차가 섞여 나옵니다. "그 뒤에 시나리오가 계속됐나" 를 볼 때도 구간 끝까지만 봅니다.
4. **시각은 UTC 입니다.** `ts` 는 `timestamptz` 이고 KST 로 보일 때는 `at time zone 'Asia/Seoul'` 을 씁니다. `run.md` 의 `window_utc` 를 그대로 넣습니다.

## 입력

`run.md` 가 있으면 그 머리의 `window_utc`, `task_no`, `user_count_total` 을 씁니다. 없으면 구간을 KST 로 받아 UTC 로 바꾸고 회차 폴더와 `run.md` 를 `load-hub-start` 의 `references/run-template.md` 틀로 먼저 만듭니다.

> `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/run.md`

## 절차

1. `references/queries.md` 와 `references/rules.md` 를 엽니다. 기억으로 질의를 짓지 않습니다.
2. **빌드를 확인합니다** (질의 1). 구간 앞의 마지막 서버 `app.start` 와 구간 안의 LoadGen `app.start`, `config.loaded`(source `args`) 를 읽어 `run.md` 의 `server_build`, `loadgen_build`, `scenario_path`, `rampup` 을 채웁니다. 무엇이 실려 있는지 모르면 나머지의 전제가 틀립니다.
3. **서버 로그의 Error, Fatal, Warning 을 봅니다** (질의 2). 있으면 그것이 주인공입니다. 없으면 "서버는 정상" 이 판정의 축입니다. `evt` 가 비어 있는 줄은 SuperSocket 프레임워크 로그이니 뺍니다.
4. **LoadGen Error 를 이벤트·태스크·사유별로 세고 분류합니다** (질의 3, 4). 건수, 서로 다른 유저 수, 첫 발생 시각, 그 뒤 구간 안에서 시나리오를 끝낸 유저 수를 한 표에 놓고 `rules.md` 의 규칙 넷을 차례로 적용합니다.
5. **실패율을 냅니다** (질의 5). 들어온 유저(`game.character_select` 를 한 서로 다른 유저), 완주(`EndScenario`), 실패(`Failed`)입니다. 실패는 마지막 태스크별로 나눕니다.
6. **안정 구간을 정하고 `world.summary` 를 구간 값으로 만듭니다** (질의 11, 6, 7). 먼저 질의 11 로 유저가 목표의 90% 를 넘은 첫 줄과 마지막 줄, 유저 0 의 바닥 틱과 작업 집합을 한 방에 내고 `run.md` 의 `steady_utc` 를 채웁니다. 그 구간으로 질의 6, 7 을 돌립니다. 평균값은 줄 평균, 최대값은 줄 최대, 개수는 줄 합입니다. 단계는 **아홉 개 전부**를 순서대로 표에 넣습니다. 큰 것만 고르지 않습니다. 이 값이 Grafana 스킬이 못 읽는 틱 최대, 예산 초과, 동기화 패킷·객체, 병렬 도수, 스레드풀 대기의 정본입니다. **길이가 20분 이상이면 질의 12 로 5분 단위 추세를 내고** 결과 파일 6장에 한 줄로 적습니다. 틱이 한 방향으로 오르거나 작업 집합이 오르는데 GC 힙이 평평하지 않으면 "추세 의심" 입니다.
7. **스레드풀 대기의 종류와 크기를 봅니다** (질의 7.1, 7.2). 7.1 은 정점 틱 몇 개, 7.2 는 구간 전체의 종류별 비율과 5ms 를 넘긴 구간 수입니다. 2026-09-23 저녁 빌드부터 `threadPoolPeak` 에 정점 틱에 몰린 것(패킷, 전송, 접속)과 `threadPoolWaitMaxMs` 에 실제 대기 시간이 있습니다. 대기 시간이 틱 예산의 10%(5ms) 안이면 개수가 튀어도 걸림으로 세지 않습니다. 옛 빌드 줄에는 이 칸이 없으니 "종류 못 읽음" 으로 적습니다.
7.1 **50ms 를 넘은 처리의 원인을 가릅니다** (질의 15, 2026-10-15). 회차 전체 구간의 `tick.slow` 를 분류 규칙(CPU 대기, GC 섞임, GC, CPU 사용, 못 잼)대로 세고, 넘은 처리마다 가장 길었던 단계를 셉니다. 같은 질의로 회차 전체의 50ms 초과 수, 틱 수, 틱 최대를 내고 `tick.slow` 줄 수와 맞는지 봅니다. 줄이 모자라면 프로세스당 5,000줄 상한이니 그렇게 적습니다. 결과는 `pglog.md` 의 6.1 절과 머리의 `slow_*`, `*_window` 키입니다. 걸린 것의 다음 자리는 원인으로 정합니다. CPU 대기가 많으면 장비 측정, GC 가 많으면 할당 추적과 덤프, CPU 사용이 많으면 그 단계의 입력과 CPU 프로파일입니다.
8. **실패가 있으면 시각을 나란히 봅니다** (질의 8, 9, 13). 분 단위 실패 수와 `world.summary` 의 스레드풀 대기·틱 최대가 튄 줄을 같이 놓습니다. 실패 유저 한 명의 흐름을 마지막 태스크 종류마다 하나씩 구간 안에서 시간순으로 뽑습니다. 이동(`MoveNear`, `MoveFar`)이나 접근(`ApproachNpc`) 실패가 있으면 질의 13 으로 실패 유저의 입장 위치를 전체 유저와 견줍니다. 겹치는 사실만 적고 원인 확정은 하지 않습니다.
9. `references/result-template.md` 틀로 `pglog.md` 를 회차 폴더에 씁니다. `verdict` 는 서버 Error·Fatal 이 있거나 실패 유저 비율(`fail_ratio`)이 20% 를 넘으면 `fail`, 없고 실제 실패 유저가 있으면 `warn`, 둘 다 없으면 `ok`, 로그를 못 읽었으면 `unread` 입니다. 봇 실패율 20% 판정의 정본은 이 실패 유저 비율입니다(2026-10-15 사용자 결정). 다만 최우선 목표(CLAUDE.md, 로직 스레드의 틱은 언제나 50ms 안)가 먼저입니다. 판정 구간은 회차 전체이고(2026-10-15 사용자 결정) 7.1 단계의 질의 15 값(`tick_over_budget_window`, `ticks_window`, `tick_max_ms_window`)으로 판정합니다. 50ms 를 넘은 틱이 하나라도 있으면 `ok` 가 될 수 없어 `warn` 이고, 1% 를 넘거나 과부하가 발생했으면 `fail` 입니다. `headline` 의 첫 구절에 회차 전체의 넘은 틱 수와 틱 최대를 씁니다. 안정 구간 값은 함께 적기만 합니다.
10. 결과를 한 문단으로 사용자에게 알립니다. 서버 오류 유무, 들어온 유저 중 실패 유저, 소음으로 가른 것과 그 근거, 다음에 볼 곳입니다.

## 함정

- **유저 ID 가 회차마다 재사용됩니다.** `user_id` 만으로 묶으면 여러 날의 흐름이 한 줄에 이어집니다. 모든 질의에 구간 조건을 넣고, "그 뒤에 계속됐나" 도 구간 끝까지만 봅니다. 2026-09-23 에 이 조건 없이 돌려 어제 실패 유저 24명이 전부 "계속됨" 으로 잘못 나온 적이 있습니다.
- **회차 길이보다 제한 시간이 긴 태스크의 실패는 그 회차에서 절대 안 보입니다.** 시나리오의 이동 태스크(`MoveNear`, `MoveFar`)는 제한 시간이 600초라 10분 회차에서는 시간 초과가 날 수 없고, 2026-09-23 #31(30분)에서 처음 174명이 드러났습니다. 결과 파일 2장에 시나리오의 태스크별 제한 시간을 적고, 회차 길이보다 긴 것이 있으면 "이 회차는 그 실패를 볼 수 없음" 이라고 적습니다. 제한 시간은 `LoadGen/Source/scenario.json` 의 `timeoutMs` 입니다.
- LoadGen 의 Debug 로그(`random_dest`, `task.step`)는 로그 DB 에 오지 않습니다. 실패 유저 흐름에서 캐릭터 선택 뒤 시간 초과까지 줄이 없는 것은 그래서이고, 목적지가 필요하면 `unread` 에 적습니다.
- **`task.fail` 과 `task.timeout` 은 같은 사건을 두 번 적습니다.** 시간 초과 하나에 둘이 다 남습니다. 건수를 더하지 않고 `task.fail` 만 셉니다.
- **서버의 반복 억제.** 2026-09-22 부터 `packet.response_fail`, `path.fail`, `db.error` 같은 이벤트는 첫 건과 100번째마다만 남고 `occurrences` 에 몇 번째인지 실립니다. 줄 수가 아니라 마지막 줄의 `occurrences` 로 크기를 읽습니다.
- `packet.register` Warning 22건은 LoadGen 기동 때마다 나는 소음입니다. 기동 시각에 몰려 있으면 회차와 무관합니다.
- `tcp.recv_error` Warning 이 `socketError: Success`, `bytesTransferred: 0` 이면 정상 종료입니다.
- `game.login_success` 는 로그인 서버(HTTP)와 게임 서버(TCP)에서 한 번씩 나 유저마다 두 줄입니다.
- 서버 `evt` 가 비어 있는 Information 줄(`sourceContext = SuperSocketService`, 세션 연결 안내)은 회차마다 2,000줄 가까이 됩니다. 집계에서 뺍니다.
- 질의에서 `over` 는 PostgreSQL 예약어라 별칭으로 쓰면 문법 오류입니다. `over_budget` 처럼 씁니다.
- `world.summary` 는 10초마다 한 줄이고, 그 구간의 틱 중 50ms 를 넘은 것이 10% 를 넘어야 Warning 으로 올라갑니다. 그래서 Warning 이 없어도 50ms 를 넘은 틱이 있을 수 있습니다. 최우선 목표의 판정은 Warning 이 아니라 회차 전체의 `tickOverBudget` 합(질의 15, `tick_over_budget_window`)으로 합니다. 질의 6 의 합(`tick_over_budget`)은 안정 구간 값이라 함께 적기만 합니다.
- `load_postgres` MCP 가 붙지 않아도 서버가 살아 있을 수 있습니다. `http://34.64.249.68:5012/mcp` 에 JSON-RPC 를 직접 보내는 우회가 있습니다. 그것도 안 되면 `verdict: unread` 로 남깁니다.
