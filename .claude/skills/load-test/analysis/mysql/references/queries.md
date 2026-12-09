# MySQL 질의 모음

`load_mysql` MCP 로 부릅니다. 프로시저는 `mysql_execute_code` 안에서 `mysql.core.readQuery({ query: "CALL ..." })` 로 부르는 것이 확실합니다. 직접 SELECT 는 `mysql_read_query` 입니다. 시각은 KST `'YYYY-MM-DD HH:mm:ss'` 입니다. `run.md` 의 `window_kst` 두 값을 `:FROM_KST`, `:TO_KST` 로, 태스크 번호를 `:TAG` (`run-28` 꼴)로 씁니다.

프로시저 정본은 `LoadGenDocker/mysql/tools/loadgen_tools.sql` 입니다. 부하 DB 에 없는 프로시저가 있으면 그 파일을 `mysql` 클라이언트로 흘리거나, `TRUNCATE` 가 없는 것은 MCP 의 `writeQuery` 로 `CREATE PROCEDURE` 를 보내 만듭니다.

## 0. 한 번에 부르는 묶음 (먼저 이것부터)

1에서 4절을 하나씩 부르면 여덟 번입니다. `mysql_execute_code` 안에서는 `await` 를 이어 쓸 수 있으니 **한 번**에 다 받습니다(2026-09-23 #31 에서 15초 걸렸습니다). `:TAG`, `:FROM_KST`, `:TO_KST` 만 회차 값으로 바꿉니다. 결과의 `top` 이 비어 있으면 스냅샷이 없는 것이니 `top_queries('std_game', 15)` 누적으로 바꿔 한 번 더 부르고 "누적" 이라고 적습니다.

```javascript
const q = s => mysql.core.readQuery({ query: s });
const strip = r => (r && r.data && (r.data.rows || r.data)) || r;
const status = await q("SELECT @@performance_schema ps, @@slow_query_log slow_log, @@log_output log_output, @@long_query_time long_query_time, @@innodb_flush_log_at_trx_commit flush_commit, @@sync_binlog sync_binlog, @@version version");
const counters = await q("SELECT VARIABLE_NAME, VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME IN ('Uptime','Threads_connected','Threads_running','Innodb_log_waits','Innodb_os_log_fsyncs','Innodb_row_lock_waits','Innodb_row_lock_time','Innodb_row_lock_time_max','Innodb_row_lock_current_waits')");
const hist = await q("SELECT COUNT(*) statements, MIN(CONVERT_TZ(TIMESTAMPADD(MICROSECOND, FLOOR(TIMER_START/1000000), (SELECT NOW(6) - INTERVAL VARIABLE_VALUE SECOND FROM performance_schema.global_status WHERE VARIABLE_NAME='Uptime')), '+00:00','+09:00')) first_kst, MAX(CONVERT_TZ(TIMESTAMPADD(MICROSECOND, FLOOR(TIMER_START/1000000), (SELECT NOW(6) - INTERVAL VARIABLE_VALUE SECOND FROM performance_schema.global_status WHERE VARIABLE_NAME='Uptime')), '+00:00','+09:00')) last_kst FROM performance_schema.events_statements_history_long WHERE SQL_TEXT IS NOT NULL");
const top = await q("CALL loadgen_tools.top_queries_since(':TAG', 'std_game', 15)");
const win = await q("CALL loadgen_tools.window_statements(':FROM_KST', ':TO_KST', 15)");
const slow = await q("CALL loadgen_tools.slow_statements(':FROM_KST', ':TO_KST', 20, 30)");
const io = await q("CALL loadgen_tools.io_latency()");
const locks = await q("CALL loadgen_tools.lock_waits()");
return { status: strip(status), counters: strip(counters), hist: strip(hist), top: strip(top), win: strip(win), slow: strip(slow), io: strip(io), locks: strip(locks) };
```

**한 번에 보내면 30초 실행 제한에 걸릴 수 있습니다** (2026-09-28 #32 에서 걸림). 그러면 둘로 나눕니다. 첫 호출은 `status`, `counters`, `hist`, `io`, `locks`, 둘째 호출은 `top`, `win`, `slow` 입니다.

읽는 법입니다. `status` 와 `counters` 가 2장(상태), `hist` 가 이력 범위, `top` 이 3장(문장 유형별, 증분), `win` 과 `slow` 가 4장(구간 안 문장), `io` 와 `locks` 와 `counters` 의 잠금 넷이 5장(디스크와 잠금)입니다. `counters` 의 `Innodb_os_log_fsyncs`, `Innodb_row_lock_waits`, `Innodb_row_lock_time` 은 누적이라 결과 파일에 그대로 적어 두고, 다음 회차가 뺄 수 있게 합니다. 회차를 건 쪽([hub/hub.md](../../../hub/hub.md))이 `capture_start` 때 같은 셋을 `run.md` 에 적으면 회차 증분은 여기서 바로 나옵니다.

**타이머 단위 함정은 프로시저 안에서 끝납니다.** 이 묶음의 `avg_ms`, `total_ms`, `p95_ms` 는 이미 ms 입니다. 직접 SELECT 를 더할 때만 1e9 로 나눕니다.

## 1. 상태

```sql
SELECT @@performance_schema ps, @@slow_query_log slow_log, @@log_output log_output, @@long_query_time long_query_time,
       @@innodb_flush_log_at_trx_commit flush_commit, @@sync_binlog sync_binlog, @@log_bin log_bin, @@version version;

SELECT VARIABLE_NAME, VARIABLE_VALUE FROM performance_schema.global_status
WHERE VARIABLE_NAME IN ('Uptime','Threads_connected','Threads_running','Innodb_log_waits');

SELECT NAME, ENABLED FROM performance_schema.setup_consumers WHERE NAME LIKE 'events_statements%';

-- 이력이 구간의 어디부터 남아 있나 (기동 시각 + 타이머, 초 단위 근사)
SELECT COUNT(*) statements,
  MIN(CONVERT_TZ(TIMESTAMPADD(MICROSECOND, FLOOR(TIMER_START/1000000), (SELECT NOW(6) - INTERVAL VARIABLE_VALUE SECOND FROM performance_schema.global_status WHERE VARIABLE_NAME='Uptime')), '+00:00','+09:00')) first_kst,
  MAX(CONVERT_TZ(TIMESTAMPADD(MICROSECOND, FLOOR(TIMER_START/1000000), (SELECT NOW(6) - INTERVAL VARIABLE_VALUE SECOND FROM performance_schema.global_status WHERE VARIABLE_NAME='Uptime')), '+00:00','+09:00')) last_kst
FROM performance_schema.events_statements_history_long WHERE SQL_TEXT IS NOT NULL;
```

## 2. 문장 유형별 시간

```sql
-- 스냅샷이 있으면 회차 증분 (회차 시작 직전에 CALL loadgen_tools.snapshot_digest(:TAG) 를 불러 둔 경우)
CALL loadgen_tools.top_queries_since(:TAG, 'std_game', 15);

-- 스냅샷이 없으면 누적. "누적" 이라고 적습니다. first_seen_kst 가 누적의 시작입니다
CALL loadgen_tools.top_queries('std_game', 15);
```

열은 `calls`, `total_ms`, `avg_ms`, `p95_ms`(누적만), `max_ms`, `lock_avg_ms`, `rows_examined`, `no_index`, `digest` 입니다. 커밋 비용은 `COMMIT` 줄과 자동 커밋 UPDATE(`account.last_login_at`, `login_token.world_id`, `login_token.consumed_at`, `game_character.pos_*`)의 `avg_ms` 로 봅니다. 셋이 다 2ms에서 4ms 이면 문장이 아니라 디스크 동기화가 값입니다.

## 3. 문장 하나하나 (capture_start 뒤의 이력)

```sql
-- 구간 안의 문장 유형별 호출 수, 평균, p95, 최대. 이력에 남은 부분만입니다
CALL loadgen_tools.window_statements(:FROM_KST, :TO_KST, 15);

-- 20ms 를 넘긴 문장 하나하나
CALL loadgen_tools.slow_statements(:FROM_KST, :TO_KST, 20, 30);
```

## 4. 디스크와 잠금

```sql
CALL loadgen_tools.io_latency();      -- 첫 결과: 파일 종류별 쓰기 지연. 리두 로그 avg 0.3ms, 이중 쓰기 avg 4.6ms 가 2026-09-23 값입니다
CALL loadgen_tools.lock_waits();      -- 첫 결과: 지금 잠금을 기다리는 트랜잭션. 비어 있으면 없음

-- 둘째 결과는 MCP 가 안 돌려주므로 직접 봅니다
SELECT VARIABLE_NAME, VARIABLE_VALUE FROM performance_schema.global_status
WHERE VARIABLE_NAME IN ('Innodb_row_lock_waits','Innodb_row_lock_time','Innodb_row_lock_time_avg','Innodb_row_lock_time_max','Innodb_row_lock_current_waits');
SELECT VARIABLE_VALUE redo_fsyncs FROM performance_schema.global_status WHERE VARIABLE_NAME='Innodb_os_log_fsyncs';
```

행 잠금 누계도 누적입니다. 회차 전후 두 번 읽어 차이를 보거나, 첫 읽기 값을 `mysql.md` 에 적어 다음 회차가 뺄 수 있게 합니다.

## 5. 회차 경계에서 부르는 것 ([hub/hub.md](../../../hub/hub.md) 의 몫)

```sql
CALL loadgen_tools.snapshot_digest('run-<task_no>');   -- 회차 시작 직전
CALL loadgen_tools.capture_start();                    -- 회차 시작 직전
CALL loadgen_tools.capture_stop();                     -- 회차 끝난 뒤
```

## 6. 인덱스를 안 탄 문장이 보일 때

```sql
EXPLAIN <그 문장을 실제 값으로>;
SELECT TABLE_NAME, INDEX_NAME, COLUMN_NAME FROM information_schema.statistics WHERE table_schema='std_game' AND table_name='<표>' ORDER BY 1,2,SEQ_IN_INDEX;
```
