---
name: load-analysis-mysql
description: 부하 회차 하나의 구간을 받아 부하 환경 게임 DB(MySQL std_game)의 performance_schema 를 loadgen_tools 프로시저로 읽어 시간을 많이 먹은 문장, 느린 문장, 커밋 비용, 디스크 지연, 잠금 대기를 뽑고 서버가 잰 DB 지표와 대조해 회차 폴더에 mysql.md 를 남긴다. "DB 느린 쿼리 찾아줘", "MySQL 분석해줘", "커밋이 왜 느려", "28번 회차 DB 봐줘" 같은 요청에 쓴다. 서버 쪽 DB 지표(p95, 워커 대기)는 load-analysis-grafana 가 정본이고, 합치는 것은 load-test-report 의 몫이다.
---

# MySQL 분석

> **사용자에게 물을 때는 질문 카드(`AskUserQuestion`)로 묻습니다.** 글로 번호 붙인 질문을 늘어놓지 않습니다. 카드 한 번에 4개까지, 질문마다 첫 선택지는 권하는 답("(권장)"과 근거), 직접 입력은 카드가 붙이는 "기타" 빈칸으로 받고, 질문은 그것만 읽어도 알게 씁니다. 자세한 규칙은 `load-test-start` 의 "사용자에게 묻는 법 (카드)"입니다(사용자 결정 2026-12-08).

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다** (CLAUDE.md, 2026-10-07). 이 스킬의 모든 판정과 제안은 이 목표 다음입니다. 50ms 를 넘은 틱이 하나라도 있으면 그 회차는 목표 미달이고, 전송 지연은 우선순위가 낮습니다.

부하 환경 게임 DB `std_game`(인프라팀 MySQL 8.4, 10.178.15.211:10315)을 `load_mysql` MCP 로 읽습니다. 계정 `loadgen` 은 SUPER 가 없어 느린 쿼리 로그 설정을 못 바꾸므로 `performance_schema` 를 `loadgen_tools` 프로시저로 읽습니다. 이 스킬의 값은 **누적 통계를 회차 통계로 잘라 내는 것과 단위를 틀리지 않는 것**에 있습니다.

> 프로시저 정본: `LoadGenDocker/mysql/tools/loadgen_tools.sql`. 어제 분석 기록: `LoadGenTestServer/Docs/design/db-access.md` 10.4
> 설계: `LoadGenTestServer/Docs/design/2026-09-23-post-test-analysis-skill-set.md` 2.1, 2.2, 3.4

## 지켜야 할 것 넷

1. **타이머는 피코초입니다.** 프로시저가 1e9 로 나눠 ms 로 돌려줍니다. 직접 질의를 쓸 때도 1e9 입니다. 2026-09-22 에 1e6 으로 나눠 "커밋 3초" 라는 틀린 결론을 낸 적이 있습니다.
2. **누적과 구간을 가릅니다.** `events_statements_summary_by_digest` 는 마지막 초기화 이후 누적입니다. 회차 값은 `snapshot_digest(tag)` 를 회차 시작 직전에 불러 두고 `top_queries_since(tag)` 로 증분만 봅니다. 스냅샷이 없으면 누적값이라고 적고 회차 값으로 부르지 않습니다.
3. **서버가 잰 값과 대조합니다.** Grafana 스킬의 `db_command_duration_milliseconds` p95·평균과 여기 문장 평균이 크게 어긋나면 단위나 구간을 틀린 것입니다. 2026-09-22 의 실수도 이 대조로 잡았습니다.
4. **시각은 KST 로 넣고 KST 로 받습니다.** 프로시저가 안에서 UTC 로 바꿉니다. `run.md` 의 `window_kst` 를 그대로 넣습니다.

## 입력

`run.md` 의 `window_kst`, `mysql_capture`(회차 경계에서 `capture_start`/`capture_stop` 을 불렀는지), `task_no` 를 씁니다. 스냅샷 이름표는 `run-<task_no>` 로 씁니다. `run.md` 가 없으면 구간을 KST 로 받고 스냅샷은 없는 것으로 봅니다.

## 절차

1. `references/queries.md` 를 엽니다. **0절의 묶음 하나를 `mysql_execute_code` 로 부르면 2에서 5단계의 자료가 한 번에 옵니다.** 아래 단계는 그 결과를 읽는 순서입니다.
2. **상태를 확인합니다** (질의 1, 묶음의 `status`·`counters`·`hist`). `performance_schema` 가 켜져 있는지, 이력 수집 여부, 커밋 설정(`innodb_flush_log_at_trx_commit`, `sync_binlog`), 서버 기동 후 시간입니다. 기동 후 시간이 회차보다 짧으면 DB 가 회차 중 재시작한 것입니다.
3. **문장 유형별 시간을 봅니다** (질의 2, 묶음의 `top`). 스냅샷 `run-<task_no>` 가 있으면 `top_queries_since` 로 회차 증분을, 없으면 `top_queries` 누적을 읽고 "누적" 이라고 적습니다. 총 시간 순으로 위 열 개를 표로 만들고 커밋과 자동 커밋 UPDATE 의 평균을 따로 적습니다.
4. **문장 하나하나를 봅니다** (질의 3, 묶음의 `win`·`slow`). `window_statements` 로 구간 안의 문장 유형별 호출 수, 평균, p95, 최대를 내고, `slow_statements` 로 20ms 를 넘긴 문장을 봅니다. 먼저 질의 1 의 이력 범위를 보고 **구간의 몇 분이 이력에 남아 있는지** 적습니다. 이력은 최근 문장 1만 건 안팎만 남아 10분 회차면 끝의 2분에서 3분만 있습니다.
5. **디스크와 잠금을 봅니다** (질의 4, 묶음의 `io`·`locks`·`counters`). 누적 카운터(리두 fsync, 행 잠금 대기·시간)는 결과 파일 5장에 값 그대로 적고, `run.md` 나 앞 회차 `mysql.md` 에 같은 값이 있으면 빼서 회차 증분으로 적습니다. 리두 로그·이중 쓰기·데이터 파일의 쓰기 지연과 행 잠금 대기 누계입니다. 커밋이 느린데 잠금이 0 이면 디스크입니다.
6. **서버가 잰 값과 대조합니다.** `grafana.md` 의 `db_p95_login_ms`, `db_p95_game_ms`, `db_worker_wait_p95_ms` 와 나란히 놓습니다. 문장 평균이 서버 평균의 2배를 넘거나 절반 아래면 단위나 구간을 다시 봅니다.
7. **판정합니다.** 규칙은 셋입니다. 인덱스를 안 탄 문장(`no_index > 0`)이 있으면 `warn`, 100ms 를 넘긴 문장이 구간 안에 있거나 행 잠금 대기가 늘었으면 `warn`, 서버가 잰 DB p95 가 10ms 를 넘으면 `warn`. 셋 다 아니면 `ok`. MCP 가 안 붙으면 `unread`. `fail` 은 DB 오류(`db_command_errors`)나 워커 거부가 있을 때만 씁니다.
   느린 문장이 있으면 **종류를 가릅니다.** 같은 초 안에 여럿이 몰리고 행 잠금 대기가 0 이면 디스크 쓰기 정체입니다(2026-09-23 #29 에서 14:37:10 에 위치 저장 UPDATE 다섯이 45ms에서 159ms). 한 문장 유형만 꾸준히 느리면 문장이나 인덱스 문제이고, `lock_avg_ms` 가 크면 잠금입니다. `numbers` 에 `slow_burst_kst` 로 몰린 시각을 적어 로그 스킬의 스레드풀 대기·워커 큐 시각과 대조할 수 있게 합니다.
8. `references/result-template.md` 틀로 `mysql.md` 를 회차 폴더에 씁니다.
9. 결과를 한 문단으로 알립니다. 가장 무거운 문장, 커밋 비용, 디스크 지연, 판정입니다.

## 함정

- **회차 DB 시간 총합을 적습니다.** `top` 의 `total_ms` 를 더한 값이 회차가 DB 에서 쓴 시간이고(2026-09-23 #30 33초/10분, #31 108초/30분), 10분으로 환산해 앞 회차와 같은 자리인지 봅니다. 결과 머리의 `total_db_ms` 입니다.
- **이력이 짧습니다.** `events_statements_history_long` 은 최근 1만 건 안팎만 남습니다. 유저 200명 회차에서 서버가 초당 약 25문장을 보내고 EF Core 가 UPDATE 마다 `SELECT ROW_COUNT()` 를 하나씩 더하므로 3분 남짓이면 찹니다. `window_statements` 의 결과는 구간 끝부분의 표본이고 그렇게 적습니다.
- **`reset_query_stats` 는 부하 DB 에 없습니다.** `TRUNCATE` 가 MCP 검증기에 막혀 만들지 못했습니다. 대신 `snapshot_digest` 와 `top_queries_since` 로 증분을 봅니다. 스냅샷은 `load-hub-start` 가 회차를 걸 때 `run-<task_no>` 로 남기는 것이 절차입니다.
- **`top_queries_since` 의 최대값은 누적입니다.** 최대는 뺄 수 없어 열 이름을 `max_ms_cumulative` 로 두었습니다. 구간 최대는 `window_statements` 에서 봅니다.
- `SELECT ROW_COUNT()` 가 호출 수 1위로 보입니다. EF Core 가 UPDATE 뒤에 붙이는 것이고 평균 0.1ms 라 시간은 작습니다. 호출 수로 놀라지 않습니다.
- `slow_statements` 의 시각은 서버 기동 시각에 타이머를 더한 초 단위 근사입니다. 로그와 초까지 맞추지 않습니다.
- `slow_log_window` 는 `log_output=FILE` 인 지금 서버에서 항상 비어 있습니다. 인프라팀이 TABLE 로 바꿔 주면 그때부터 씁니다.
- 프로시저 결과가 둘 이상인 것(`io_latency`, `lock_waits`)은 MCP 가 첫 결과만 돌려줍니다. 둘째 결과(커밋 설정, 행 잠금 누계)는 질의 1 과 4 의 직접 SELECT 로 봅니다.
- 커밋 한 번이 약 3ms 인 것은 `innodb_flush_log_at_trx_commit=1`, `sync_binlog=1` 때문이고 유저 200명에서는 문제가 아닙니다. 1,000명에서 로그인 DB 풀이 차면 부하 시험용 DB 한정으로 2 와 0 을 요청하는 것이 첫 조치입니다(db-access.md 10.4).
