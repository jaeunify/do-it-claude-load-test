---
skill: mysql
verdict: ok
headline: 구간 안에 20ms 를 넘긴 문장이 없습니다. 쓰기 문장 평균 1.9ms에서 2.5ms 는 커밋마다 디스크에 동기화하는 비용입니다. 게임 문장의 인덱스 미사용 0, 행 잠금 대기 증분 0
numbers:
  stats_scope: run
  snapshot_tag: run-217
  top_statement: "COMMIT"
  top_statement_calls: 60
  top_statement_avg_ms: 2.47
  top_statement_total_ms: 148
  commit_avg_ms: 2.47
  commit_calls: 60
  total_db_ms: 218
  slow_over_100ms: 0
  slow_over_20ms: 0
  no_index_statements: 0
  row_lock_waits: 5
  redo_fsyncs_cumulative: 45621
  redo_write_avg_ms: 0.22
  redo_write_max_ms: 304.6
  dblwr_write_avg_ms: 1.06
  dblwr_write_max_ms: 18.7
  history_coverage: "11:24:16에서 14:12:27 KST, 7,680문장 (구간 60초 전부)"
  server_db_p95_login_ms: null
  server_db_p95_game_ms: null
  server_db_worker_wait_p95_ms: null
  flush_log_at_trx_commit: 1
  sync_binlog: 1
window_used: ["2026-12-10 14:10:10", "2026-12-10 14:11:10"]
unread: ["느린 쿼리 로그 파일 (log_output=FILE)", "서버가 잰 DB 지표 (이 회차 폴더에 grafana.md 가 아직 없음)"]
---

# MySQL 분석 · 회차 2026-12-10 14:10 (허브 #217)

## 1. 판정과 근거

판정은 `ok` 입니다. 회차 구간(14:10:10에서 14:11:10 KST)에 20ms 를 넘긴 문장이 없고, 구간 안 최대는 COMMIT 7.6ms 입니다. 게임 서버가 보낸 문장 가운데 인덱스를 안 탄 것은 없고, 행 잠금 대기는 회차 전후가 5건, 18ms 로 같아 늘지 않았습니다. 쓰기 문장의 평균(COMMIT 2.47ms, login_token UPDATE 1.92ms와 2.42ms)은 `innodb_flush_log_at_trx_commit=1`, `sync_binlog=1` 에서 커밋마다 디스크에 동기화하는 값입니다. 서버가 잰 DB p95 는 이 회차 폴더에 `grafana.md` 가 아직 없어 대조하지 못했습니다(unread). 그래서 판정 규칙 셋째(서버 DB p95 10ms 초과)는 보지 못했습니다. 유저 10명, 1분 회차라 문장 수가 적어 부하 판단의 근거로는 약합니다. 봇과 서버가 DB 를 정상 경로로 쓰는지 보는 정도로 읽습니다.

## 2. 상태

| 항목 | 값 |
|---|---|
| MySQL | 8.4.11 |
| performance_schema | 켜짐(1) |
| 느린 쿼리 로그 | 켜짐, `log_output=FILE`, `long_query_time=1` (파일이라 읽지 못함) |
| 커밋 설정 | `innodb_flush_log_at_trx_commit=1`, `sync_binlog=1`, `log_bin=1` |
| 기동 후 시간 | 20,607초(약 5시간 43분). 회차보다 길어 회차 중 재시작은 없습니다 |
| 연결 | Threads_connected 19, Threads_running 2 (분석 시점) |
| Innodb_log_waits | 0 |
| 이력 소비자 | `events_statements_history_long` 은 분석 시점에 NO 입니다. 회차 뒤 `capture_stop` 이 끈 것으로 봅니다. `events_statements_current`, `events_statements_history` 는 YES |
| 이력 범위 | 11:24:16에서 14:12:27 KST, 7,680문장. 회차 구간 60초가 모두 이력 안에 있습니다 |

이력 시각은 서버 기동 시각에 타이머를 더한 초 단위 근사입니다.

## 3. 문장 유형별 시간

**회차 증분입니다.** 스냅샷 `run-217` 이후의 `top_queries_since` 증분입니다. 다만 증분의 끝은 회차 끝이 아니라 이 분석을 부른 시각입니다. 그래서 회차 뒤의 접속 종료 저장과 이 분석이 부른 도구 문장도 들어 있습니다. 도구 문장(이력 범위 SELECT, `snapshot_digest`, `lock_waits`, `io_latency`)은 아래 표에서 따로 표시했습니다.

| 순위 | 문장 | 호출 | 총 ms | 평균 ms | 최대 ms(누적) | 인덱스 미사용 | 비고 |
|---|---|---|---|---|---|---|---|
| 1 | COMMIT | 60 | 148 | 2.47 | 29.0 | 0 | |
| 2 | SELECT COUNT(*) … events_statements_history_long | 1 | 56 | 56.44 | 56.4 | 1 | 분석 도구 문장(이력 범위 질의). 게임 문장 아님 |
| 3 | CALL loadgen_tools.snapshot_digest | 1 | 32 | 32.16 | 46.5 | 0 | 회차 경계 도구 문장 |
| 4 | UPDATE login_token SET consumed_at | 10 | 24 | 2.42 | 4.2 | 0 | 자동 커밋 UPDATE |
| 5 | UPDATE login_token SET world_id | 9 | 17 | 1.92 | 282.8 | 0 | 자동 커밋 UPDATE. 최대는 누적값 |
| 6 | INSERT INTO login_token | 10 | 10 | 0.96 | 6.2 | 0 | |
| 7 | CALL loadgen_tools.lock_waits | 1 | 9 | 8.68 | 8.7 | 0 | 분석 도구 문장 |
| 8 | UPDATE game_character SET pos_x, pos_y, pos_z | 26 | 7 | 0.25 | 30.5 | 0 | 위치 저장 |
| 9 | CALL loadgen_tools.io_latency | 1 | 5 | 5.38 | 5.4 | 0 | 분석 도구 문장 |
| 10 | INSERT INTO game_character | 10 | 2 | 0.23 | 1.2 | 0 | |

그 밖에 계정·캐릭터 SELECT 각 10회, BEGIN 60회, `SELECT ROW_COUNT()` 40회, `SAVEPOINT __EFSavePoint` 50회가 모두 평균 0.25ms 아래입니다.

- **회차 DB 시간 총합(`total_db_ms`)**: 위 15줄의 `total_ms` 합은 320ms 입니다. 분석·경계 도구 문장 넷(102ms)을 빼면 게임 문장은 218ms 입니다. 머리에는 218 을 적었습니다. 10분으로 환산하면 약 2.2초입니다.
- **커밋 비용**: COMMIT 평균 2.47ms, 자동 커밋 UPDATE 는 `login_token.consumed_at` 2.42ms, `login_token.world_id` 1.92ms 입니다. 2ms 안팎이라 문장이 아니라 디스크 동기화가 값입니다. `account.last_login_at` UPDATE 는 위 15줄에 나오지 않았습니다. 위치 저장 UPDATE 는 0.25ms 로 짧은데, BEGIN·SAVEPOINT 와 함께 트랜잭션 안에서 돌고 커밋 비용은 COMMIT 줄에 잡힌 것으로 봅니다.
- **인덱스 미사용**: `no_index=1` 은 이 분석이 performance_schema 이력을 읽은 질의 하나뿐입니다. 게임 문장은 0 이라 `no_index_statements` 를 0 으로 적었습니다.
- **증분과 구간의 차이**: 증분이 구간보다 COMMIT 은 10회, 위치 저장 UPDATE 는 9회 많습니다. 회차가 끝난 뒤 봇이 접속을 끊을 때 저장한 것으로 봅니다(구간 끝 14:11:10 뒤, 이력 마지막 14:12:27). `login_token.world_id` UPDATE 는 증분 9회, 구간 10회로 거꾸로입니다. 스냅샷을 뜬 시각과 구간 시작 시각이 어긋났거나 이력 시각 근사 때문으로 보이나, 확인하지 못했습니다.
- 이전 회차와 견주지 않음(사용자 요청: 처음 테스트처럼).

## 4. 구간 안의 문장

`window_statements('2026-12-10 14:10:10', '2026-12-10 14:11:10', 15)` 결과입니다. 이력이 구간 전부를 덮으므로 표본이 아니라 구간 전체입니다.

| 문장 | 호출 | 총 ms | 평균 ms | p95 ms | 최대 ms |
|---|---|---|---|---|---|
| COMMIT | 50 | 125 | 2.51 | 6.0 | 7.6 |
| UPDATE login_token SET consumed_at | 10 | 24 | 2.42 | 3.1 | 3.1 |
| UPDATE login_token SET world_id | 10 | 19 | 1.95 | 2.7 | 2.7 |
| INSERT INTO login_token | 10 | 10 | 0.96 | 1.8 | 1.8 |
| SHOW COLLATION | 2 | 6 | 2.78 | 2.8 | 2.8 |
| UPDATE game_character SET pos_* | 17 | 5 | 0.28 | 0.5 | 0.5 |
| SET TRANSACTION ISOLATION LEVEL REPEATABLE READ | 50 | 3 | 0.06 | 0.1 | 0.1 |
| INSERT INTO game_character | 10 | 2 | 0.23 | 0.4 | 0.4 |
| SELECT account JOIN game_user | 10 | 2 | 0.23 | 0.6 | 0.6 |
| SELECT game_character (캐릭터 목록) | 10 | 2 | 0.23 | 0.4 | 0.4 |
| SELECT COUNT(*) FROM game_character | 10 | 2 | 0.19 | 0.3 | 0.3 |
| BEGIN | 50 | 2 | 0.04 | 0.1 | 0.2 |
| SELECT game_character (캐릭터 하나) | 10 | 2 | 0.18 | 0.3 | 0.3 |
| INSERT INTO account | 10 | 2 | 0.17 | 0.2 | 0.2 |
| INSERT INTO game_user | 10 | 2 | 0.16 | 0.2 | 0.2 |

구간 안 위 15줄의 총합은 208ms 입니다. 봇 10명이 저마다 계정 생성(account, game_user INSERT), 로그인 토큰 발급과 소비, 캐릭터 생성과 선택을 한 번씩 했고(각 10회), 위치 저장은 구간 안에 17회입니다.

`slow_statements('2026-12-10 14:10:10', '2026-12-10 14:11:10', 20, 30)` 결과는 **비어 있습니다.** 구간 안에 20ms 를 넘긴 문장이 없으므로 몰린 시각(`slow_burst_kst`)도 없습니다.

## 5. 디스크와 잠금

`io_latency()` 첫 결과입니다. 기동 이후 누적입니다.

| 파일 종류 | 작업 | 쓰기 | 총 ms | 평균 ms | 최대 ms | 쓰기 평균 ms | 쓰기 최대 ms |
|---|---|---|---|---|---|---|---|
| 리두 로그 | 114,884 | 68,085 | 25,166 | 0.22 | 304.6 | 0.02 | 1.4 |
| 이중 쓰기 | 3,754 | 3,746 | 3,987 | 1.06 | 18.7 | 1.06 | 8.9 |
| 데이터 파일 | 51,289 | 39,465 | 2,126 | 0.04 | 23.3 | 0.01 | 8.1 |
| 임시 파일 | 60 | 20 | 21 | 0.35 | 3.5 | 0.60 | 3.5 |

리두 로그의 평균 0.22ms 와 최대 304.6ms 는 fsync 를 포함한 모든 작업의 값입니다(쓰기만은 평균 0.02ms, 최대 1.4ms). 최대 304.6ms 는 누적이라 이 회차에 생긴 것인지 알 수 없습니다. 구간 안에 20ms 를 넘긴 문장이 없으니 이 회차의 값은 아닌 것으로 봅니다.

누적 카운터입니다. 회차 시작 값은 `run.md` 에 있습니다.

| 카운터 | 회차 시작(run.md) | 분석 시점 | 증분 |
|---|---|---|---|
| Innodb_os_log_fsyncs | 45,404 | 45,621 | 217 |
| Innodb_row_lock_waits | 5 | 5 | 0 |
| Innodb_row_lock_time (ms) | 18 | 18 | 0 |
| Innodb_row_lock_time_max (ms) | 없음 | 5 | 셈하지 않음 |
| Innodb_row_lock_current_waits | 없음 | 0 | |

리두 fsync 증분 217 은 회차 뒤 접속 종료 저장과 이 분석 시점까지를 포함합니다. COMMIT 60회와 자동 커밋 UPDATE·INSERT 를 더한 수와 같은 자리입니다. `lock_waits()` 첫 결과는 비어 있어 분석 시점에 잠금을 기다리는 트랜잭션이 없습니다. 커밋이 2ms 대이고 잠금이 0 이므로 커밋 비용은 디스크 동기화입니다.

## 6. 서버가 잰 값과 대조

이 회차 폴더에 `grafana.md` 가 아직 없어 `db_p95_login_ms`, `db_p95_game_ms`, `db_worker_wait_p95_ms` 를 대조하지 못했습니다(unread). `grafana.md` 가 생기면 아래 값과 나란히 놓습니다.

- 로그인 경로 문장(구간 안): login_token UPDATE 평균 1.95ms와 2.42ms, p95 2.7ms와 3.1ms, COMMIT p95 6.0ms
- 게임 경로 문장(구간 안): 위치 저장 UPDATE 평균 0.28ms, p95 0.5ms (커밋은 COMMIT 줄에 따로)

서버 평균이 이 값의 2배를 넘거나 절반 아래면 단위나 구간을 다시 봅니다.

## 7. 다시 확인하는 질의

```sql
-- 상태와 누적 카운터
SELECT @@performance_schema, @@log_output, @@innodb_flush_log_at_trx_commit, @@sync_binlog, @@version;
SELECT VARIABLE_NAME, VARIABLE_VALUE FROM performance_schema.global_status
WHERE VARIABLE_NAME IN ('Uptime','Innodb_os_log_fsyncs','Innodb_row_lock_waits','Innodb_row_lock_time','Innodb_row_lock_time_max','Innodb_row_lock_current_waits');

-- 회차 증분 (분석 시점까지)
CALL loadgen_tools.top_queries_since('run-217', 'std_game', 15);

-- 구간 안 문장과 20ms 초과 문장
CALL loadgen_tools.window_statements('2026-12-10 14:10:10', '2026-12-10 14:11:10', 15);
CALL loadgen_tools.slow_statements('2026-12-10 14:10:10', '2026-12-10 14:11:10', 20, 30);

-- 디스크와 잠금
CALL loadgen_tools.io_latency();
CALL loadgen_tools.lock_waits();
```

다음 회차가 뺄 누적값: `Innodb_os_log_fsyncs` 45,621, `Innodb_row_lock_waits` 5, `Innodb_row_lock_time` 18 (모두 2026-12-10 분석 시점).
