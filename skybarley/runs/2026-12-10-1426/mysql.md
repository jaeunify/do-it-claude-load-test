---
skill: mysql
verdict: ok
headline: 구간 안에 20ms 를 넘긴 문장이 없고 최대는 COMMIT 3.6ms 입니다. 쓰기 문장 평균 1.9ms에서 2.8ms 는 커밋마다 디스크에 동기화하는 비용입니다. 게임 문장의 인덱스 미사용 0, 행 잠금 대기 증분 0
numbers:
  stats_scope: run
  snapshot_tag: run-218
  top_statement: "COMMIT"
  top_statement_calls: 36
  top_statement_avg_ms: 2.00
  top_statement_total_ms: 72
  commit_avg_ms: 2.00
  commit_calls: 36
  total_db_ms: 185
  slow_over_100ms: 0
  slow_over_20ms: 0
  no_index_statements: 0
  row_lock_waits: 5
  redo_fsyncs_cumulative: 45783
  redo_write_avg_ms: 0.22
  redo_write_max_ms: 304.6
  dblwr_write_avg_ms: 1.06
  dblwr_write_max_ms: 18.7
  history_coverage: "11:24:26에서 14:28:27 KST, 7,572문장 (구간 60초 전부)"
  server_db_p95_login_ms: null
  server_db_p95_game_ms: null
  server_db_worker_wait_p95_ms: null
  flush_log_at_trx_commit: 1
  sync_binlog: 1
window_used: ["2026-12-10 14:26:24", "2026-12-10 14:27:24"]
unread: ["느린 쿼리 로그 파일 (log_output=FILE)", "서버가 잰 DB 지표 (이 회차 폴더에 grafana.md 가 아직 없음)"]
---

# MySQL 분석 · 회차 2026-12-10 14:26 (허브 #218)

## 1. 판정과 근거

판정은 `ok` 입니다. 회차 구간(14:26:24에서 14:27:24 KST)에 20ms 를 넘긴 문장이 없고, 구간 안 최대는 COMMIT 3.6ms 입니다. 게임 서버가 보낸 문장 가운데 인덱스를 안 탄 것은 없습니다. 행 잠금 대기는 회차 시작 값(`run.md`)과 분석 시점 값이 5건, 18ms 로 같아 늘지 않았습니다. 쓰기 문장의 평균(COMMIT 2.00ms, 자동 커밋 UPDATE 2.07ms에서 2.80ms)은 `innodb_flush_log_at_trx_commit=1`, `sync_binlog=1` 에서 커밋마다 디스크에 동기화하는 값입니다. 서버가 잰 DB p95 는 이 회차 폴더에 `grafana.md` 가 아직 없어 대조하지 못했습니다(unread). 그래서 판정 규칙 셋째(서버 DB p95 10ms 초과)는 보지 못했습니다. 바뀐 것이 봇의 첫 핑 시점 하나뿐이라 #217 과 DB 동작이 같을 것으로 보았고, 실제로 문장 종류와 비용이 같은 자리입니다. 다만 이번에는 계정·캐릭터를 새로 만들지 않고 기존 계정으로 로그인한 흔적이 보입니다(3장). 유저 10명, 1분 회차라 문장 수가 적어 부하 판단의 근거로는 약합니다. 봇과 서버가 DB 를 정상 경로로 쓰는지 보는 정도로 읽습니다.

## 2. 상태

| 항목 | 값 |
|---|---|
| MySQL | 8.4.11 |
| performance_schema | 켜짐(1) |
| 느린 쿼리 로그 | 켜짐, `log_output=FILE`, `long_query_time=1` (파일이라 읽지 못함) |
| 커밋 설정 | `innodb_flush_log_at_trx_commit=1`, `sync_binlog=1`, `log_bin=1` |
| 기동 후 시간 | 21,537초(약 5시간 59분). 회차보다 길어 회차 중 재시작은 없습니다. #217 분석 때 20,607초에서 이어져 그 사이에도 재시작이 없습니다 |
| 연결 | Threads_connected 17, Threads_running 2 (분석 시점) |
| Innodb_log_waits | 0 |
| 이력 소비자 | `events_statements_history_long` 은 분석 시점에 NO 입니다. 회차 뒤 `capture_stop` 이 끈 것으로 봅니다. `events_statements_current`, `events_statements_history` 는 YES |
| 이력 범위 | 11:24:26에서 14:28:27 KST, 7,572문장. 회차 구간 60초가 모두 이력 안에 있습니다 |

이력 시각은 서버 기동 시각에 타이머를 더한 초 단위 근사입니다.

## 3. 문장 유형별 시간

**회차 증분입니다.** 스냅샷 `run-218` 이후의 `top_queries_since` 증분입니다. 증분의 끝은 회차 끝이 아니라 이 분석을 부른 시각이므로, 이 분석과 회차 경계가 부른 도구 문장도 들어 있습니다. 도구 문장은 아래 표에서 따로 표시했습니다.

| 순위 | 문장 | 호출 | 총 ms | 평균 ms | 최대 ms(누적) | 인덱스 미사용 | 비고 |
|---|---|---|---|---|---|---|---|
| 1 | COMMIT | 36 | 72 | 2.00 | 29.0 | 0 | |
| 2 | SELECT COUNT(*) … events_statements_history_long | 1 | 37 | 36.78 | 56.4 | 1 | 분석 도구 문장(이력 범위 질의). 게임 문장 아님 |
| 3 | UPDATE login_token SET consumed_at | 10 | 28 | 2.80 | 4.2 | 0 | 자동 커밋 UPDATE |
| 4 | UPDATE account SET last_login_at | 10 | 25 | 2.55 | 10.7 | 0 | 자동 커밋 UPDATE. #217 증분 위 15줄에는 없던 문장 |
| 5 | UPDATE login_token SET world_id | 10 | 21 | 2.07 | 282.8 | 0 | 자동 커밋 UPDATE. 최대는 누적값 |
| 6 | INSERT INTO login_token | 10 | 19 | 1.94 | 6.2 | 0 | |
| 7 | CALL loadgen_tools.snapshot_digest | 1 | 7 | 6.71 | 46.5 | 0 | 회차 경계 도구 문장 |
| 8 | UPDATE game_character SET pos_x, pos_y, pos_z | 25 | 6 | 0.26 | 30.5 | 0 | 위치 저장 |
| 9 | CALL loadgen_tools.io_latency | 1 | 3 | 2.85 | 5.4 | 0 | 분석 도구 문장 |
| 10 | SELECT game_character (캐릭터) | 10 | 2 | 0.25 | 9.4 | 0 | |

그 밖에 계정 SELECT(account JOIN game_user) 9회, 캐릭터 SELECT 9회, `SELECT ROW_COUNT()` 36회, inventory_item SELECT 10회, login_token SELECT 9회가 모두 평균 0.25ms 아래입니다.

- **회차 DB 시간 총합(`total_db_ms`)**: 위 15줄의 `total_ms` 합은 232ms 입니다. 분석·경계 도구 문장 셋(47ms)을 빼면 게임 문장은 185ms 입니다. 머리에는 185 를 적었습니다. 10분으로 환산하면 약 1.9초입니다(#217 은 218ms, 약 2.2초).
- **커밋 비용**: COMMIT 평균 2.00ms, 자동 커밋 UPDATE 는 `login_token.consumed_at` 2.80ms, `account.last_login_at` 2.55ms, `login_token.world_id` 2.07ms 입니다. 셋 다 2ms에서 3ms 라 문장이 아니라 디스크 동기화가 값입니다. 위치 저장 UPDATE 는 0.26ms 로 짧은데, BEGIN·SAVEPOINT 와 함께 트랜잭션 안에서 돌고 커밋 비용은 COMMIT 줄에 잡힌 것으로 봅니다.
- **인덱스 미사용**: `no_index=1` 은 이 분석이 performance_schema 이력을 읽은 질의 하나뿐입니다. 게임 문장은 0 이라 `no_index_statements` 를 0 으로 적었습니다.
- **증분과 구간의 차이**: COMMIT(36), 위치 저장 UPDATE(25), 로그인 UPDATE 셋(각 10)은 증분과 구간이 같습니다. #217 과 달리 회차 뒤 접속 종료 저장이 증분에 더 잡히지 않았습니다. 계정 SELECT, 캐릭터 SELECT, login_token SELECT 는 증분 9회, 구간 10회로 하나씩 적습니다. #217 의 `login_token.world_id` 와 같은 모양으로, 스냅샷을 뜬 시각과 구간 시작 시각의 어긋남이나 이력 시각 근사 때문으로 보이나 확인하지 못했습니다.

## 4. 구간 안의 문장

`window_statements('2026-12-10 14:26:24', '2026-12-10 14:27:24', 15)` 결과입니다. 이력이 구간 전부를 덮으므로 표본이 아니라 구간 전체입니다.

| 문장 | 호출 | 총 ms | 평균 ms | p95 ms | 최대 ms |
|---|---|---|---|---|---|
| COMMIT | 36 | 72 | 2.00 | 3.5 | 3.6 |
| UPDATE login_token SET consumed_at | 10 | 28 | 2.80 | 3.4 | 3.4 |
| UPDATE account SET last_login_at | 10 | 25 | 2.55 | 3.4 | 3.4 |
| UPDATE login_token SET world_id | 10 | 21 | 2.07 | 2.5 | 2.5 |
| INSERT INTO login_token | 10 | 19 | 1.94 | 3.6 | 3.6 |
| UPDATE game_character SET pos_* | 25 | 6 | 0.26 | 0.3 | 0.5 |
| SELECT game_character (캐릭터) | 10 | 3 | 0.29 | 0.4 | 0.4 |
| SET TRANSACTION ISOLATION LEVEL REPEATABLE READ | 36 | 2 | 0.07 | 0.1 | 0.1 |
| SELECT account JOIN game_user | 10 | 2 | 0.23 | 0.4 | 0.4 |
| SELECT game_character (캐릭터, 다른 꼴) | 10 | 2 | 0.23 | 0.3 | 0.3 |
| SELECT ROW_COUNT() | 36 | 2 | 0.06 | 0.1 | 0.2 |
| SELECT login_token | 10 | 2 | 0.19 | 0.3 | 0.3 |
| SELECT inventory_item | 10 | 2 | 0.18 | 0.3 | 0.3 |
| BEGIN | 36 | 1 | 0.04 | 0.1 | 0.1 |
| RELEASE SAVEPOINT __EFSavePoint | 26 | 1 | 0.04 | 0.1 | 0.1 |

구간 안 위 15줄의 총합은 188ms 입니다. 봇 10명이 저마다 로그인 토큰 발급과 소비, 마지막 로그인 시각 갱신, 계정·캐릭터·인벤토리 조회를 한 번씩 했고(각 10회), 위치 저장은 구간 안에 25회입니다.

`slow_statements('2026-12-10 14:26:24', '2026-12-10 14:27:24', 20, 30)` 결과는 **비어 있습니다.** 구간 안에 20ms 를 넘긴 문장이 없으므로 몰린 시각(`slow_burst_kst`)도 없습니다.

**#217 과 견줌(같은 조건, 봇만 바뀜)**:

| 문장(구간 안) | #217 호출 / 평균 / 최대 | #218 호출 / 평균 / 최대 |
|---|---|---|
| COMMIT | 50 / 2.51ms / 7.6ms | 36 / 2.00ms / 3.6ms |
| UPDATE login_token SET consumed_at | 10 / 2.42ms / 3.1ms | 10 / 2.80ms / 3.4ms |
| UPDATE login_token SET world_id | 10 / 1.95ms / 2.7ms | 10 / 2.07ms / 2.5ms |
| INSERT INTO login_token | 10 / 0.96ms / 1.8ms | 10 / 1.94ms / 3.6ms |
| UPDATE game_character SET pos_* | 17 / 0.28ms / 0.5ms | 25 / 0.26ms / 0.5ms |
| INSERT INTO account, game_user, game_character | 각 10 | 구간 위 15줄에 없음 |
| UPDATE account SET last_login_at | 위 15줄에 없음 | 10 / 2.55ms / 3.4ms |

문장 하나의 비용은 같은 자리(2ms 안팎의 동기화 비용)입니다. 달라진 것은 문장 구성입니다. #217 은 계정·게임 유저·캐릭터 INSERT 가 10회씩 있었고, #218 은 그것이 위 15줄에 없으며 대신 `account.last_login_at` UPDATE 가 10회 있습니다. 같은 접두어(`sb`)의 계정이 #217 에서 이미 만들어져 이번에는 기존 계정으로 로그인한 것으로 봅니다(추정, 계정 표는 보지 않음). COMMIT 이 50회에서 36회로 준 것도 생성 트랜잭션이 빠진 만큼으로 봅니다. 위치 저장이 17회에서 25회로 는 것은 봇 쪽 이동 차례 차이로 보이나 DB 쪽에서는 가리지 못합니다.

## 5. 디스크와 잠금

`io_latency()` 첫 결과입니다. 기동 이후 누적입니다.

| 파일 종류 | 작업 | 쓰기 | 총 ms | 평균 ms | 최대 ms | 쓰기 평균 ms | 쓰기 최대 ms |
|---|---|---|---|---|---|---|---|
| 리두 로그 | 115,289 | 68,309 | 25,265 | 0.22 | 304.6 | 0.02 | 1.4 |
| 이중 쓰기 | 3,765 | 3,757 | 4,004 | 1.06 | 18.7 | 1.06 | 8.9 |
| 데이터 파일 | 51,685 | 39,802 | 2,151 | 0.04 | 23.3 | 0.01 | 8.1 |
| 임시 파일 | 60 | 20 | 21 | 0.35 | 3.5 | 0.60 | 3.5 |

리두 로그의 평균 0.22ms 와 최대 304.6ms 는 fsync 를 포함한 모든 작업의 값입니다(쓰기만은 평균 0.02ms, 최대 1.4ms). 최대 304.6ms 는 #217 분석 때와 같은 값이라 이 회차에 생긴 것이 아닙니다. 최대값들이 모두 #217 분석 때와 같아 이 회차에 새 최대가 생기지 않았습니다.

누적 카운터입니다. 회차 시작 값은 `run.md` 에 있습니다.

| 카운터 | 회차 시작(run.md) | 분석 시점 | 증분 |
|---|---|---|---|
| Innodb_os_log_fsyncs | 45,624 | 45,783 | 159 |
| Innodb_row_lock_waits | 5 | 5 | 0 |
| Innodb_row_lock_time (ms) | 18 | 18 | 0 |
| Innodb_row_lock_time_max (ms) | 없음 | 5 | 셈하지 않음 |
| Innodb_row_lock_current_waits | 없음 | 0 | |

리두 fsync 증분 159 는 회차 시작부터 이 분석 시점까지입니다. COMMIT 36회와 자동 커밋 UPDATE·INSERT 40회를 더한 수보다 크지만, 바이너리 로그 동기화와 백그라운드 플러시가 함께 세이므로 같은 자리로 봅니다(#217 은 217). `lock_waits()` 첫 결과는 비어 있어 분석 시점에 잠금을 기다리는 트랜잭션이 없습니다. 커밋이 2ms 대이고 잠금이 0 이므로 커밋 비용은 디스크 동기화입니다.

## 6. 서버가 잰 값과 대조

이 회차 폴더에 `grafana.md` 가 아직 없어 `db_p95_login_ms`, `db_p95_game_ms`, `db_worker_wait_p95_ms` 를 대조하지 못했습니다(unread). `grafana.md` 가 생기면 아래 값과 나란히 놓습니다.

- 로그인 경로 문장(구간 안): login_token UPDATE 평균 2.07ms와 2.80ms, `account.last_login_at` UPDATE 평균 2.55ms, p95 2.5ms에서 3.4ms, INSERT login_token p95 3.6ms, COMMIT p95 3.5ms
- 게임 경로 문장(구간 안): 위치 저장 UPDATE 평균 0.26ms, p95 0.3ms (커밋은 COMMIT 줄에 따로)

참고로 #217 의 `grafana.md` 는 `db_avg_login_ms` 2.25, `db_avg_game_ms` 0.89, `db_p95_login_ms` 4.9, `db_p95_game_ms` 4.75(5ms 버킷 상한)였습니다. 이번 문장 평균은 그 값의 절반에서 2배 사이에 들어 단위와 구간이 맞는 것으로 보이나, 이 회차의 서버 값이 아니므로 대조로 치지 않습니다. 서버 평균이 위 값의 2배를 넘거나 절반 아래면 단위나 구간을 다시 봅니다.

## 7. 다시 확인하는 질의

```sql
-- 상태와 누적 카운터
SELECT @@performance_schema, @@log_output, @@innodb_flush_log_at_trx_commit, @@sync_binlog, @@version;
SELECT VARIABLE_NAME, VARIABLE_VALUE FROM performance_schema.global_status
WHERE VARIABLE_NAME IN ('Uptime','Innodb_os_log_fsyncs','Innodb_row_lock_waits','Innodb_row_lock_time','Innodb_row_lock_time_max','Innodb_row_lock_current_waits');

-- 회차 증분 (분석 시점까지)
CALL loadgen_tools.top_queries_since('run-218', 'std_game', 15);

-- 구간 안 문장과 20ms 초과 문장
CALL loadgen_tools.window_statements('2026-12-10 14:26:24', '2026-12-10 14:27:24', 15);
CALL loadgen_tools.slow_statements('2026-12-10 14:26:24', '2026-12-10 14:27:24', 20, 30);

-- 디스크와 잠금
CALL loadgen_tools.io_latency();
CALL loadgen_tools.lock_waits();
```

다음 회차가 뺄 누적값: `Innodb_os_log_fsyncs` 45,783, `Innodb_row_lock_waits` 5, `Innodb_row_lock_time` 18 (모두 2026-12-10 분석 시점).
