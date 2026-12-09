# mysql.md 틀

회차 폴더 `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/mysql.md` 에 씁니다. 머리의 YAML 은 [report/report.md](../../../report/report.md) 가 읽는 부분이라 키 이름을 바꾸지 않습니다. `verdict` 는 `ok`, `warn`, `fail`, `unread` 넷 중 하나입니다.

```markdown
---
skill: mysql
verdict: ok
headline: 느린 SQL 은 없고 쓰기 문장 평균 2.8ms에서 4.1ms 는 커밋마다의 디스크 동기화 값입니다. 인덱스 미사용 0, 잠금 대기 0
numbers:
  stats_scope: cumulative | run          # 스냅샷 증분이면 run
  snapshot_tag: run-31                   # 없으면 null
  top_statement: "UPDATE game_character SET pos_*"
  top_statement_calls: 18837
  top_statement_avg_ms: 2.83
  top_statement_total_ms: 44752
  commit_avg_ms: 3.27
  commit_calls: 8603
  total_db_ms: 107500                    # top 의 total_ms 합. 회차가 DB 에서 쓴 시간
  slow_over_100ms: 0
  slow_over_20ms: 0
  no_index_statements: 0
  row_lock_waits: 0                      # 누적 (Innodb_row_lock_waits). 증분은 본문 5장
  redo_fsyncs_cumulative: 172734         # 누적. 다음 회차가 뺄 값
  redo_write_avg_ms: 0.31
  redo_write_max_ms: 74.3                # 누적
  dblwr_write_avg_ms: 4.62
  dblwr_write_max_ms: 44.2
  history_coverage: "18:11:59에서 18:13:23 KST, 5,398문장 (구간 끝 53초)"
  server_db_p95_login_ms: 7.0            # grafana.md 에서 옮김
  server_db_p95_game_ms: 4.9
  server_db_worker_wait_p95_ms: 62
  flush_log_at_trx_commit: 1
  sync_binlog: 1
window_used: ["2026-09-23 13:20:37", "2026-09-23 13:30:37"]
unread: ["느린 쿼리 로그 파일 (log_output=FILE)"]
---

# MySQL 분석 · 회차 <날짜 시각> (허브 #N)

## 1. 판정과 근거

한 문단.

## 2. 상태

performance_schema, 이력 수집, 커밋 설정, 기동 후 시간, 이력이 남은 범위.

## 3. 문장 유형별 시간

증분인지 누적인지 먼저. 위 열 개 표. 커밋과 자동 커밋 UPDATE 의 평균.

## 4. 구간 안의 문장

window_statements 표와 slow_statements 결과. 이력 범위 안이라는 것을 적습니다.

## 5. 디스크와 잠금

## 6. 서버가 잰 값과 대조

## 7. 다시 확인하는 질의
```
