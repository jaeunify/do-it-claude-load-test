---
skill: pglog
verdict: ok
headline: 회차 전체 50ms 초과 틱 0개(1,203틱 중), 틱 최대 1.523ms. 서버 Error·Fatal·Warning 0건. 들어온 유저 10명 중 실패 0명(0%), 이동 52번 모두 도착했습니다
numbers:
  server_error: 0
  server_fatal: 0
  server_warning: 0
  entered_users: 10
  completed_users: 0                 # 순환 시나리오(Move → Move)라 완주(EndScenario)가 나올 수 없습니다
  failed_users: 0
  fail_ratio: 0                      # 이 봇은 실패하면 scenario.end Failed 를 남기므로 0/10 으로 셉니다
  scenario_loops: true
  task_attempts_move: 52             # game.move 52 + task.fail 0
  task_timeouts_move: 0
  noise_errors: 0
  tick_avg_ms: 0.808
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
  sync_packets: 10145
  sync_objects: 16420
  parallel_degree: 2
  threadpool_pending_max: 0
  threadpool_pending_avg: 0
  threadpool_pending_rows: 0
  threadpool_rows: 6
  threadpool_wait_max_ms: 0.275
  threadpool_wait_avg_ms: 0.073
  threadpool_rows_wait_over_5ms: 0
  threadpool_peak_kind: null         # 대기가 한 번도 0 을 넘지 않아 정점 틱이 없습니다
  threadpool_sends_ratio: null       # send.inline 이 켜진 빌드라 계산하지 않습니다(인라인 전송)
  users_avg: 10
  cpu_cores: 0.038
  working_set_mb: 331.9
  working_set_min_mb: 330.0
  gc_heap_mb: 111.1
  gc_gen2: 0
  idle_tick_ms: 0.73
  idle_ws_mb: 328.9
  server_started_kst: "2026-12-10 08:30:38"
window_used: ["2026-12-10T05:26:26Z", "2026-12-10T05:27:17Z"]
unread:
  - "이동 목적지(random_dest 등 Debug 로그)는 로그 DB 에 오지 않아 읽지 못했습니다"
  - "봇의 핑 송수신(이번에 바꾼 첫 핑 시점)은 서버·LoadGen 어느 쪽 로그 DB 에도 줄이 없어 직접 읽지 못했습니다. 구간 안 session.disconnect 0건으로 끊김이 없었다는 것만 확인했습니다"
  - "Move 시간 초과(제한 60초)는 회차 길이 1분과 같아 이 회차에서는 볼 수 없습니다"
---

# 로그 분석 · 회차 2026-12-10 14:26 (허브 #218)

## 1. 판정과 근거

판정은 `ok` 입니다. 회차 전체(05:26:24Z~05:27:24Z)의 world.summary 6줄에서 50ms 를 넘은 틱은 1,203틱 중 0개입니다. 틱 최대는 1.523ms 라 최우선 목표(로직 스레드 틱 50ms 안)를 지켰고, `tick.slow` 줄도 0입니다. 서버 로그에는 Error, Fatal, Warning 이 하나도 없습니다. 서버에 남은 것은 모두 Information 입니다. `session.connect`·`character.select`·`login.success`·`world.select` 각 10건, `world.summary` 6줄, `evt` 가 빈 SuperSocket 줄 10건(집계에서 뺌)입니다. LoadGen 로그에도 Error·Warning 이 없어 소음으로 가를 것이 없었습니다(`noise_errors: 0`). 들어온 유저 10명 중 실패 0명(0%)입니다. 시나리오는 Move 를 회차 끝까지 되풀이하는 순환형이라 완주(`EndScenario`)가 0명인 것이 정상입니다. 이동은 10명 합쳐 52번 시도해 52번 도착했습니다. 구간 안에 `session.disconnect` 가 0건이라 회차 중 끊긴 연결은 없습니다. 서버 빌드, 조건, 틱 값은 #217 과 같고, 다른 것은 봇 빌드 하나입니다.

## 2. 빌드와 조건

| 항목 | 값 |
|---|---|
| 서버 빌드 | `1.0.0+90af071` (builtAt 2026-10-19T17:11:50Z, environment load). #217 과 같음 |
| 서버 기동 | Game 2026-12-10 08:30:38 KST, Login 08:30:39 KST. #217 과 같은 프로세스 |
| 구간 안 재시작 | 0번 |
| LoadGen 빌드 | `skybarley-bot+8ef245e.20261210T052527Z.8ef245e0081967b4b2c7e3424eee398fab98a6cc` (bot `skybarley-bot`, builtAt 2026-12-10T05:25:40Z). g01·g02 같음. #217 은 `+b230f87` |
| LoadGen 기동 | g02 14:26:24.727, g01 14:26:24.803 KST |
| 최종 적용 조건(source `final`) | 장비당 user_count 5, duration_min 1, scenario_path `scenario_move.json`, rampup_step 10, rampup_interval 1000ms, runner_loop 200, workers 4, world_id 1, user_prefix `sb` |
| 허브가 덧씌운 값(source `args`, `data.values` 아래) | user_count 5, user_prefix sb, duration_min 1, scenario_path scenario_move.json |
| 서버 전송 설정 | `send.inline: true`, `dedicatedThread: true`, threads 2 (서버 `config.loaded` component `send`, 08:30 기동 때) |
| 안정 구간 | 2026-12-10T05:26:26.434Z ~ 05:27:16.584Z (질의 11, 유저 ≥ 9 인 첫 줄과 마지막 줄). 질의에는 05:26:26Z ~ 05:27:17Z 를 썼습니다. 이 6줄은 회차 전체 구간의 6줄과 같습니다 |

시나리오의 태스크별 제한 시간과 회차 길이입니다.

| 태스크 | 제한 시간 | 회차 길이 1분과 견줌 |
|---|---|---|
| Login, GameLogin, Character, FieldEnter | 15초(기본값) | 볼 수 있음 |
| Move (`MoveRandom`, 회차 끝까지 반복) | 60초 | 회차 길이와 같습니다. 필드 입장(14:26:25.7) 뒤 구간 끝 14:27:24 까지 58초라 **이 회차에서는 Move 시간 초과 실패를 볼 수 없음**입니다. 멈춤과 갈 수 없는 목적지 초과는 볼 수 있습니다 |

## 3. 서버 로그

Error·Fatal·Warning 없음. 구간 안 `session.disconnect` 도 0건입니다. 구간 끝 바로 뒤인 14:27:24.013~.018 KST 에 `session.disconnect` 10건(Information)이 있습니다. 허브가 봇 프로세스를 끝낸 시각과 맞습니다.

## 4. LoadGen 오류 분류

없음. 구간 안 LoadGen Error·Warning 이 0건이라 규칙 넷을 적용할 묶음이 없습니다. `task.fail`, `task.timeout`, `scenario.end` 도 0건입니다.

구간 안 LoadGen 이벤트입니다(장비 g01 / g02).

| 이벤트 | g01 | g02 |
|---|---|---|
| app.start | 1 | 1 |
| config.loaded (args, final) | 2 | 2 |
| game.login_success | 5 | 5 |
| game.character_select | 5 | 5 |
| game.field_enter | 5 | 5 |
| game.move | 28 | 24 |
| runner.stat | 5 | 5 |

봇은 `app.stop` 없이 내려갔고(이 봇에서 알려진 모양), 마지막 LoadGen 줄은 g01 14:27:22.494, g02 14:27:22.200 KST 입니다.

## 5. 실패율

| 항목 | 값 |
|---|---|
| 들어온 유저(`game.character_select` 서로 다른 유저) | 10 |
| 완주(`EndScenario`) | 0 (순환 시나리오라 정상) |
| 실패(`Failed`) | 0 |
| 실패 유저 비율 | 0% |

이동(`game.move`) 52번은 모두 `arrived` 이고 갈 수 없는 목적지(`invalid`) 합은 0입니다. 10명 모두 이동했고 유저당 4~8번입니다. 한 번 이동에 걸린 시간은 평균 9.8초, 중앙값 10.0초, 95번째 15.3초, 최대 16.3초입니다. 출발 거리를 걸린 시간으로 나눈 평균 속도는 초당 3.01 입니다. #217 은 54번 시도, 평균 9.2초, 초당 3.04 였습니다.

## 6. world.summary 구간 값

안정 구간 6줄(05:26:26Z~05:27:17Z, 질의 6, 7) 값입니다.

| 항목 | 값 |
|---|---|
| 틱 수 | 1,203 |
| 틱 평균 / 최대 | 0.808ms / 1.523ms |
| 50ms 초과(안정 구간) | 0 |
| 유저 평균 / 최대 | 10 / 10 |
| NPC / 객체 최대 | 1,000 / 1,010 |
| 병렬 도수 | 2 |
| CPU 코어 | 0.038 |
| 작업 집합 최소 / 최대 | 330.0MB / 331.9MB |
| GC 힙 최대 | 111.1MB |
| GC 멈춤 합 | 1.7ms (Gen0 1, Gen1 0, Gen2 0) |
| 동기화 패킷 / 객체 | 10,145 / 16,420 |
| 셀 넘음 | 7,138 |
| 동기화 만들기 CPU / 직렬화 CPU | 147.3ms / 0ms |
| 길찾기 성공 / 실패 / 평균 | 7,159 / 0 / 0.008ms |
| 스레드풀 대기 최대 / 스레드 최대 | 0 / 3 |
| 전송 스레드(sendWorker) | 보냄 10,344, 대기 평균 0.132ms, 대기 최대 2.826ms, 줄 깊이 최대 1, 버림 0, 5ms 넘긴 줄 0 |

단계 아홉 개(평균 / 최대, ms)입니다.

| 단계 | 평균 | 최대 |
|---|---|---|
| 1_spawn | 0.001 | 0.004 |
| 2_think | 0.172 | 0.359 |
| 3_act | 0.056 | 0.138 |
| 4_receive | 0.043 | 0.107 |
| 5_move | 0.150 | 0.341 |
| 7_commit | 0.054 | 0.160 |
| 8_attack | 0.001 | 0.008 |
| 8_enter | 0.014 | 0.114 |
| 8_sync | 0.293 | 0.644 |

추세는 길이 1분이라 내지 않습니다(질의 12 해당 없음). 유저 0 의 바닥(질의 11, 회차 앞뒤 30초를 더한 12줄 중 유저 0 인 6줄)은 틱 평균 0.73ms, 작업 집합 최소 328.9MB 입니다. 작업 집합은 회차 앞 328.9~329.7MB 에서 회차 뒤 332.4~333.0MB 로 3MB 남짓 높습니다. #217 과 견주면 틱 수(1,203)와 틱 최대(1.523ms)가 같습니다. 틱 평균은 0.811 에서 0.808ms, 동기화 객체는 22,599 에서 16,420 입니다.

### 6.1 50ms 를 넘은 처리의 원인

회차 전체에서 50ms 를 넘은 틱이 0개이고 `tick.slow` 줄도 0이라 가를 것이 없습니다. world.summary 합(0)과 `tick.slow` 줄 수(0)가 맞고, 상한(5,000줄)에도 걸리지 않았습니다.

## 7. 스레드풀 대기의 종류

회차 전체 6줄(질의 7.2)입니다. 스레드풀이 마친 일은 675이고, 그중 이 서버가 넘긴 일은 패킷 156, 접속 10, 종료 0, 뷰어 0 입니다. `sends` 10,404 는 `send.inline` 이 켜진 빌드라 스레드풀 작업이 아니라 보낸 횟수입니다. 그래서 전송 비율은 계산하지 않습니다(인라인 전송). 스레드풀 대기(`threadPoolPending`)는 6줄 모두 0입니다. 빈 일감이 도는 데 걸린 시간은 최대 0.275ms, 평균 0.073ms 라 5ms 를 넘긴 줄은 0입니다. 대기가 0 을 넘은 틱이 없어 정점 틱 내역(질의 7.1)은 비어 있습니다.

## 8. 시각을 나란히

실패(`task.fail`)가 0건이고 서버가 튄 줄(스레드풀 대기 > 0, 틱 최대 > 12ms, 50ms 초과 > 0)도 0줄이라 나란히 놓을 것이 없습니다. 실패 유저가 없어 실패 유저 흐름(질의 9)과 입장 위치 비교(질의 13)는 돌리지 않았습니다.

흐름입니다. 로그인(HTTP) 14:26:25.03~25.14, 게임 서버 접속(`session.connect`) 25.20~25.30, 캐릭터 선택 25.47~25.56, 필드 입장 25.65~25.75 KST 입니다. 10명이 1초 남짓 안에 모두 들어왔습니다(장비당 10명/1초 램프업과 맞음). 첫 도착은 14:26:27.1, 마지막 도착은 14:27:22.5 KST 입니다. 유저별 첫 도착은 14:26:27~14:26:42 에 흩어져 있습니다.

관측 계약과 질의 쪽에서 본 사실입니다.

- `game.login_success` 가 유저마다 한 줄입니다(HTTP 만). #217 과 같습니다.
- `config.loaded` source `args` 는 값을 `data.values` 아래에 둡니다. 그래서 조건은 source `final` 줄에서 읽었습니다.
- `game.character_select` 와 `game.field_enter` 의 x, y 가 10명 모두 다릅니다. 앞의 것은 저장된 캐릭터 위치이고 뒤의 것이 실제 입장 위치입니다.
- `runner.stat` 은 10초마다 장비당 한 줄이고 needed 5, created 5, running 5 로 유저가 내내 유지됐습니다. 다 만든 뒤에도 `creating: true` 로 남는 것은 #217 과 같습니다.
- 이번에 바꾼 첫 핑은 로그 DB 에 줄이 없어 직접 볼 수 없습니다. 접속 뒤 구간 끝까지 약 59초 동안 서버 `session.disconnect` 가 0건이었다는 것만 확인했습니다.

## 9. 다시 확인하는 질의

:FROM = `'2026-12-10T05:26:24Z'`, :TO = `'2026-12-10T05:27:24Z'`, :SFROM = `'2026-12-10T05:26:26Z'`, :STO = `'2026-12-10T05:27:17Z'`, :TARGET = 10.

```sql
-- 10. 줄이 있나 + 이벤트별 세기 (서버, LoadGen 모두 level 별)
select app, level, coalesce(evt,'') evt, count(*) n, min(ts), max(ts) from server_log where ts between :FROM and :TO group by 1,2,3;
select host, level, evt, count(*) n, min(ts), max(ts) from loadgen_log where ts between :FROM and :TO group by 1,2,3;

-- 1. 빌드와 조건
select to_char(ts at time zone 'Asia/Seoul','YYYY-MM-DD HH24:MI:SS') kst, app, data from server_log where app='Host' and evt='app.start' and ts < :TO order by ts desc limit 3;
select count(*) restarts from server_log where app='Host' and evt='app.start' and ts between :FROM and :TO;
select host, evt, data from loadgen_log where evt in ('app.start','config.loaded') and ts between :FROM and :TO;
select data from server_log where evt='config.loaded' and data->>'component'='send' and ts between '2026-12-09T23:30:00Z' and '2026-12-09T23:32:00Z';

-- 2, 3. Error/Fatal/Warning 수 (둘 다 0)
select count(*) from server_log where ts between :FROM and :TO and level not in ('Information','Debug');
select count(*) from loadgen_log where ts between :FROM and :TO and level not in ('Information','Debug');

-- 5. 실패율과 이동 결과
select count(distinct user_id) filter (where evt='game.character_select') entered,
       count(*) filter (where evt='scenario.end' and data->>'outcome'='EndScenario') completed,
       count(*) filter (where evt='scenario.end' and data->>'outcome'='Failed') failed,
       count(*) filter (where evt='task.fail') task_fail,
       count(*) filter (where evt='game.move') moves,
       count(*) filter (where evt='game.move' and data->>'result'='arrived') arrived,
       sum((data->>'invalid')::int) filter (where evt='game.move') invalid,
       percentile_cont(0.5) within group (order by (data->>'elapsedMs')::numeric) filter (where evt='game.move')/1000 p50,
       percentile_cont(0.95) within group (order by (data->>'elapsedMs')::numeric) filter (where evt='game.move')/1000 p95
from loadgen_log where ts between :FROM and :TO;

-- 구간 뒤 줄 (봇 종료 확인)
select app, evt, count(*), min(ts), max(ts) from server_log where ts between :TO and '2026-12-10T05:28:30Z' and coalesce(evt,'')<>'world.summary' group by 1,2;

-- 11. 안정 구간과 바닥 (queries.md 11절 그대로, :TARGET = 10)
-- 6, 7. 안정 구간 값과 단계 (queries.md 6, 7절 그대로, :SFROM/:STO 위 값)
-- 7.2 스레드풀 합 (queries.md 7.2절 그대로, :FROM/:TO), sendWorker (7.2절 둘째 질의, :SFROM/:STO)
-- 15. 회차 전체 50ms 초과와 tick.slow (queries.md 15절 셋째 질의, :FROM/:TO)
```
