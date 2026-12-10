---
skill: pglog
verdict: ok
headline: 회차 전체 50ms 초과 틱 0개(1,203틱 중), 틱 최대 1.523ms. 서버 Error·Fatal·Warning 0건. 들어온 유저 10명 중 실패 0명(0%), 이동 54번 모두 도착했습니다
numbers:
  server_error: 0
  server_fatal: 0
  server_warning: 0
  entered_users: 10
  completed_users: 0                 # 순환 시나리오(Move → Move)라 완주(EndScenario)가 나올 수 없습니다
  failed_users: 0
  fail_ratio: 0                      # 이 봇은 실패하면 scenario.end Failed 를 남기므로 0/10 으로 셉니다
  scenario_loops: true
  task_attempts_move: 54             # game.move 54 + task.fail 0
  task_timeouts_move: 0
  noise_errors: 0
  tick_avg_ms: 0.811
  tick_max_ms: 1.523
  tick_over_budget: 0
  ticks: 1203
  tick_over_budget_window: 0
  ticks_window: 1203
  tick_max_ms_window: 1.523
  slow_ticks: 0                      # tick.slow 줄 0 (넘은 틱이 0 이라 맞습니다)
  slow_cpu_wait: 0
  slow_gc_mixed: 0
  slow_gc: 0
  slow_cpu_work: 0
  slow_unmeasured: 0
  slow_wait_major: 0
  slow_top_stage: null               # 넘은 처리가 없어 해당 없음
  slow_capped: false
  tick_trend_5min: null              # 길이 1분이라 해당 없음
  sync_packets: 10314
  sync_objects: 22599
  parallel_degree: 2
  threadpool_pending_max: 0
  threadpool_pending_avg: 0
  threadpool_pending_rows: 0
  threadpool_rows: 6
  threadpool_wait_max_ms: 1.612
  threadpool_wait_avg_ms: 0.078
  threadpool_rows_wait_over_5ms: 0
  threadpool_peak_kind: null         # 대기가 한 번도 0 을 넘지 않아 정점 틱이 없습니다
  threadpool_sends_ratio: null       # send.inline 이 켜진 빌드라 계산하지 않습니다(인라인 전송)
  users_avg: 10
  cpu_cores: 0.038
  working_set_mb: 335.0
  working_set_min_mb: 333.3
  gc_heap_mb: 118.0
  gc_gen2: 0
  idle_tick_ms: 0.73
  idle_ws_mb: 332.1
  server_started_kst: "2026-12-10 08:30:38"
window_used: ["2026-12-10T05:10:13Z", "2026-12-10T05:11:04Z"]
unread:
  - "이동 목적지(random_dest 등 Debug 로그)는 로그 DB 에 오지 않아 읽지 못했습니다"
  - "Move 시간 초과(제한 60초)는 회차 길이 1분과 같아 이 회차에서는 볼 수 없습니다"
---

# 로그 분석 · 회차 2026-12-10 14:10 (허브 #217)

## 1. 판정과 근거

판정은 `ok` 입니다. 회차 전체(05:10:10Z~05:11:10Z)의 world.summary 6줄에서 50ms 를 넘은 틱은 1,203틱 중 0개이고 틱 최대는 1.523ms 라 최우선 목표(로직 스레드 틱 50ms 안)를 지켰습니다. `tick.slow` 줄도 0입니다. 서버 로그에는 Error, Fatal, Warning 이 하나도 없습니다. 서버에 남은 것은 Information 인 `session.connect`·`character.create`·`character.select` 각 10건, `login.success`·`world.select` 각 10건, `world.summary` 6줄과 `evt` 가 빈 SuperSocket 줄 10건(집계에서 뺌)입니다. LoadGen 로그에도 Error·Warning 이 없어 소음으로 가를 것이 없었습니다(`noise_errors: 0`). 들어온 유저 10명 중 실패 0명(0%)입니다. 시나리오는 Move 를 회차 끝까지 되풀이하는 순환형이라 완주(`EndScenario`)는 0명이 정상입니다. 이동은 10명 모두 합쳐 54번 시도해 54번 도착했습니다. 이전 회차와 견주지 않음(사용자 요청: 처음 테스트처럼).

## 2. 빌드와 조건

| 항목 | 값 |
|---|---|
| 서버 빌드 | `1.0.0+90af071` (builtAt 2026-10-19T17:11:50Z, environment load) |
| 서버 기동 | Game 2026-12-10 08:30:38 KST, Login 08:30:39 KST |
| 구간 안 재시작 | 0번 |
| LoadGen 빌드 | `skybarley-bot+b230f87.20261210T050255Z.b230f87a…` (bot `skybarley-bot`, builtAt 2026-12-10T05:03:33Z), g01·g02 같음 |
| LoadGen 기동 | g01 14:10:11.110, g02 14:10:11.115 KST |
| 최종 적용 조건(source `final`) | 장비당 user_count 5, duration_min 1, scenario_path `scenario_move.json`, rampup_step 10, rampup_interval 1000ms, runner_loop 200, workers 4, world_id 1, user_prefix `sb` |
| 허브가 덧씌운 값(source `args`) | user_count 5, user_prefix sb, duration_min 1, scenario_path scenario_move.json |
| 서버 전송 설정 | `send.inline: true`, `dedicatedThread: true`, threads 2 (서버 `config.loaded` component `send`, 08:30:41 KST) |
| 안정 구간 | 2026-12-10T05:10:13Z ~ 05:11:03Z (질의 11, 유저 ≥ 9 인 첫 줄과 마지막 줄). 마지막 줄의 시각이 05:11:03.684 라 질의 상한은 05:11:04Z 로 두었습니다 |

시나리오의 태스크별 제한 시간(`skybarley/bot-src/scenario_move.json` 의 `timeoutMs`)과 회차 길이입니다.

| 태스크 | 제한 시간 | 회차 길이 1분과 견줌 |
|---|---|---|
| Login, GameLogin, Character, FieldEnter | 15초(기본값) | 볼 수 있음 |
| Move (`MoveRandom`, 회차 끝까지 반복) | 60초 | 회차 길이와 같습니다. 이동이 시작된 14:10:12 부터 구간 끝 14:11:10 까지 58초라 **이 회차에서는 Move 시간 초과 실패를 볼 수 없음**입니다. 다만 멈춤(`stallMs` 4초)과 갈 수 없는 목적지 10번 초과(`maxInvalid`)는 볼 수 있습니다 |

## 3. 서버 로그

Error·Fatal·Warning 없음. 구간 뒤 05:11:10.013Z 에 `session.disconnect` 10건(Information)이 있고, 허브가 봇 프로세스를 끝낸 시각과 맞습니다.

## 4. LoadGen 오류 분류

없음. 구간 안 LoadGen Error·Warning 0건이라 규칙 넷을 적용할 묶음이 없습니다. `task.fail`, `task.timeout`, `tcp.*`, `http.*` 이벤트도 0건입니다.

구간 안 LoadGen 이벤트는 다음과 같습니다(장비 g01 / g02).

| 이벤트 | g01 | g02 |
|---|---|---|
| app.start | 1 | 1 |
| config.loaded (args, final) | 2 | 2 |
| game.login_success | 5 | 5 |
| game.character_select | 5 | 5 |
| game.field_enter | 5 | 5 |
| game.move | 26 | 28 |
| runner.stat | 5 | 5 |

봇은 허브가 끝내면서 `app.stop` 없이 내려갔고 구간 뒤로 LoadGen 줄은 없습니다(마지막 줄 14:11:06.778 KST). 이 봇에서는 예상된 모양입니다.

## 5. 실패율

| 항목 | 값 |
|---|---|
| 들어온 유저(`game.character_select` 서로 다른 유저) | 10 |
| 완주(`EndScenario`) | 0 (순환 시나리오라 정상) |
| 실패(`Failed`) | 0 |
| 실패 유저 비율 | 0% |

이동(`game.move`) 54번은 모두 `arrived` 이고 `stalled` 0, 갈 수 없는 목적지(`invalid`) 0입니다. 10명 모두 이동했습니다. 한 번 이동에 걸린 시간은 평균 9.2초, 중앙값 9.2초, 95번째 16.7초, 최대 18.3초입니다. 출발 거리를 걸린 시간으로 나눈 평균 속도는 초당 3.04 입니다.

## 6. world.summary 구간 값

안정 구간 6줄(05:10:13Z~05:11:03Z, 질의 6, 7) 값입니다. 첫 줄(05:10:13Z)은 10초 구간이라 유저가 들어오기 전 약 8초가 섞여 있습니다.

| 항목 | 값 |
|---|---|
| 틱 수 | 1,203 |
| 틱 평균 / 최대 | 0.811ms / 1.523ms |
| 50ms 초과(안정 구간) | 0 |
| 유저 평균 / 최대 | 10 / 10 |
| NPC / 객체 최대 | 1,000 / 1,010 |
| 병렬 도수 | 2 |
| CPU 코어 | 0.038 |
| 작업 집합 최소 / 최대 | 333.3MB / 335.0MB |
| GC 힙 최대 | 118.0MB |
| GC 멈춤 합 | 2.7ms (Gen0 1, Gen1 0, Gen2 0) |
| 동기화 패킷 / 객체 | 10,314 / 22,599 |
| 셀 넘음 | 7,099 |
| 동기화 만들기 CPU / 직렬화 CPU | 158.8ms / 0ms |
| 길찾기 성공 / 실패 / 평균 | 7,199 / 0 / 0.008ms |
| 스레드풀 대기 최대 / 스레드 최대 | 0 / 3 |
| 전송 스레드(sendWorker) | 보냄 10,570, 대기 평균 0.143ms, 대기 최대 3.666ms, 줄 깊이 최대 0, 버림 0, 5ms 넘긴 줄 0 |

단계 아홉 개(평균 / 최대, ms)입니다.

| 단계 | 평균 | 최대 |
|---|---|---|
| 1_spawn | 0.001 | 0.018 |
| 2_think | 0.173 | 0.456 |
| 3_act | 0.055 | 0.140 |
| 4_receive | 0.044 | 0.096 |
| 5_move | 0.151 | 0.283 |
| 7_commit | 0.054 | 0.197 |
| 8_attack | 0.001 | 0.008 |
| 8_enter | 0.015 | 0.083 |
| 8_sync | 0.294 | 0.725 |

추세는 길이 1분이라 내지 않습니다(질의 12 해당 없음). 유저 0 의 바닥(질의 11, 회차 앞뒤 30초를 더한 12줄 중 유저 0 인 6줄)은 틱 평균 0.73ms, 작업 집합 최소 332.1MB 입니다. 회차 뒤 유저 0 줄의 작업 집합은 335.3~336.3MB 로, 회차 앞 332.1~332.9MB 보다 3MB 남짓 높습니다.

### 6.1 50ms 를 넘은 처리의 원인

회차 전체에서 50ms 를 넘은 틱이 0개이고 `tick.slow` 줄도 0이라 가를 것이 없습니다. world.summary 합(0)과 `tick.slow` 줄 수(0)가 맞고 상한(5,000줄)에도 걸리지 않았습니다.

## 7. 스레드풀 대기의 종류

회차 전체 6줄(질의 7.2)입니다. 스레드풀이 마친 일 684, 그중 이 서버가 넘긴 일은 패킷 158, 접속 10, 종료 0, 뷰어 0 입니다. `sends` 10,620 은 `send.inline` 이 켜진 빌드라 스레드풀 작업이 아니고 보낸 횟수입니다. 그래서 전송 비율은 계산하지 않습니다(인라인 전송). 스레드풀 대기(`threadPoolPending`)는 6줄 모두 0이고, 빈 일감이 도는 데 걸린 시간은 최대 1.612ms(14:11:03 줄), 평균 0.078ms 라 5ms 를 넘긴 줄은 0입니다. 대기가 0 을 넘은 틱이 없어 정점 틱 내역(질의 7.1)은 비어 있습니다.

## 8. 시각을 나란히

실패(`task.fail`)가 0건이고 서버가 튄 줄(스레드풀 대기 > 0, 틱 최대 > 12ms, 50ms 초과 > 0)도 0줄이라 나란히 놓을 것이 없습니다. 실패 유저가 없어 실패 유저 흐름(질의 9)과 입장 위치 비교(질의 13)는 돌리지 않았습니다.

흐름은 이렇습니다. 로그인 14:10:11.48~11.49, 캐릭터 선택 11.87, 필드 입장 12.05~12.13, 첫 도착 14:10:14.6, 마지막 도착 14:11:06.8 KST 입니다. 10명이 1초 안에 모두 들어왔습니다(장비당 10명/1초 램프업과 맞음).

관측 계약과 질의 쪽에서 본 사실입니다.

- `game.login_success` 가 유저마다 한 줄입니다(Login 태스크, HTTP). 문서의 "유저마다 두 줄(HTTP, TCP)" 과 다릅니다.
- `config.loaded` source `args` 는 값을 `data.values` 아래에 둡니다. 질의 1 의 `data->>'user_count'` 꼴로는 비어 나오므로 이번에는 source `final` 줄(최상위 키)로 조건을 읽었습니다.
- `game.character_select` 의 x, y 와 `game.field_enter` 의 x, y 가 10명 모두 다릅니다. 질의 13 은 입장 위치를 `game.character_select` 에서 읽으므로, 이 봇으로 이동 실패를 볼 때는 어느 쪽이 실제 입장 위치인지 먼저 정해야 합니다.
- `runner.stat` 은 10초마다 장비당 한 줄이고 needed 5, created 5, running 5 로 유저가 내내 유지됐습니다. 다만 다 만든 뒤에도 `creating: true` 로 남습니다.

## 9. 다시 확인하는 질의

:FROM = `'2026-12-10T05:10:10Z'`, :TO = `'2026-12-10T05:11:10Z'`, :SFROM = `'2026-12-10T05:10:13Z'`, :STO = `'2026-12-10T05:11:04Z'`, :TARGET = 10.

```sql
-- 10. 줄이 있나
select app, count(*) n, min(ts), max(ts) from server_log where ts between :FROM and :TO group by 1;
select host, count(*) n from loadgen_log where ts between :FROM and :TO group by 1;

-- 이벤트별 세기 (서버, LoadGen 모두 level 별)
select app, level, evt, count(*) from server_log where ts between :FROM and :TO group by 1,2,3;
select host, level, evt, count(*) from loadgen_log where ts between :FROM and :TO group by 1,2,3;

-- 1. 빌드와 조건
select to_char(ts at time zone 'Asia/Seoul','YYYY-MM-DD HH24:MI:SS') kst, data from server_log where app='Host' and evt='app.start' and ts < :TO order by ts desc limit 2;
select count(*) restarts from server_log where app='Host' and evt='app.start' and ts between :FROM and :TO;
select host, evt, data from loadgen_log where evt in ('app.start','config.loaded') and ts between :FROM and :TO;
select data from server_log where evt='config.loaded' and data->>'component'='send' and ts between '2026-12-09T23:30:00Z' and '2026-12-09T23:32:00Z';

-- 2, 3, 4, 5. 오류와 실패율 (모두 0 행 또는 0)
select count(distinct user_id) filter (where evt='game.character_select') entered,
       count(*) filter (where evt='scenario.end' and data->>'outcome'='EndScenario') completed,
       count(*) filter (where evt='scenario.end' and data->>'outcome'='Failed') failed
from loadgen_log where ts between :FROM and :TO;

-- 이동 결과
select count(*), count(*) filter (where data->>'result'='arrived'), sum((data->>'invalid')::int),
       percentile_cont(0.5) within group (order by (data->>'elapsedMs')::numeric)/1000,
       percentile_cont(0.95) within group (order by (data->>'elapsedMs')::numeric)/1000
from loadgen_log where ts between :FROM and :TO and evt='game.move';

-- 11. 안정 구간과 바닥 (queries.md 11절 그대로, :TARGET = 10)
-- 6, 7. 안정 구간 값과 단계 (queries.md 6, 7절 그대로, :SFROM/:STO 위 값)
-- 7.2 스레드풀 합 (queries.md 7.2절 그대로, :FROM/:TO), sendWorker (7.2절 둘째 질의, :SFROM/:STO)
-- 15. 회차 전체 50ms 초과와 tick.slow (queries.md 15절 셋째 질의, :FROM/:TO)
```
