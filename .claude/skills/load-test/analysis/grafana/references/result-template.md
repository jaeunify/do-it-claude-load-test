# grafana.md 틀

회차 폴더 `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/grafana.md` 에 씁니다. 머리의 YAML 은 [report/report.md](../../../report/report.md) 가 읽는 부분이라 키 이름을 바꾸지 않습니다. `verdict` 는 `ok`, `warn`, `fail`, `unread` 넷 중 하나입니다.

```markdown
---
skill: grafana
verdict: warn
headline: 틱 3.8ms(예산 7.5%)로 서버는 한가했고, 태스크 실패율 10.5% 가 걸렸습니다
numbers:
  tick_avg_ms: 3.75                # 안정 구간, 묶음 G
  stage_top: "8_sync 2.24ms"
  users_avg: 193                   # 안정 구간
  agents: 2
  cpu_cores_game: 0.20             # 안정 구간
  cpu_cores_login: 0.02
  working_set_game_mb: 396
  working_set_login_mb: 275
  gc_pause_game_ms: 2325
  gc_count_game: 480
  exceptions_game: 3
  lock_contentions_game: 1688
  db_p95_login_ms: 8.2
  db_p95_game_ms: 5.0
  db_avg_login_ms: 2.2
  db_avg_game_ms: 2.4
  db_worker_wait_p95_ms: 65
  db_worker_queue_max: 12
  db_cmds_login: 6211
  db_cmds_game: 11829
  task_fail_ratio: 0.105           # 외삽. 정본은 pglog.md 의 fail_ratio
  task_fail_count: 132
  http_error_count: 0
  http_login_p95_ms: 43.5          # 서버 쪽
  loadgen_http_login_p95_ms: 49.0  # LoadGen 쪽 (8.1)
  ping_rtt_p50_ms: 0.82            # 옛 빌드면 null 과 비고 "미측정(옛 빌드)"
  ping_rtt_p95_ms: 4.9
  ping_rtt_avg_ms: 1.43
  ping_rtt_count: 22622
  kestrel_active_max: 431
  kestrel_queued_max: 0            # 0 이 아니면 4장에 한 줄
  threadpool_queue_max: 103        # 15초 표본. 정본은 pglog.md
  threadpool_threads_max: 7
  tick_trend_5min: null            # 길이 20분 이상이면 묶음 H 값을 "4.26, 4.09, 4.19" 처럼
  host_cpu_game_pct: 8.0           # 자빅스 (질의 11). 회차 구간 평균. 못 읽으면 null 과 unread
  host_cpu_login_pct: 1.5
  host_cpu_db_pct: 2.2
  host_cpu_agent1_pct: 8.6
  host_cpu_agent2_pct: 7.3
  host_mem_game_pct: 22.6          # 최대
  host_mem_db_pct: 24.0
  host_net_out_game_mbps: 1.9      # 평균
  host_net_in_agent1_mbps: 0.9
  host_disk_wait_db_ms: 5.0        # DB 장비 sda 쓰기 요청 평균 대기의 최대
window_used: ["2026-09-23T03:05:20Z", "2026-09-23T03:14:20Z"]
unread: ["운영체제 소켓 수 (자빅스에 항목 없음)"]
---

# Grafana 지표 · 회차 <날짜 시각> (허브 #N)

## 1. 판정과 근거

한 문단. 판정 한 줄과 그 근거가 된 숫자 셋.

## 2. 지표 표

12개 묶음 순서로. Prometheus 에 없는 묶음(9 동기화, 11 느린 쿼리)은 "다른 문서" 이라고 적습니다.

## 3. 판정 세 표

예산 대비, 스펙 대비, 부하 대비.

## 4. 걸린 것과 다음에 볼 곳

없으면 "없음". 있으면 지표 설계 4.4 순서로 한 단계 내려간 결과와, 시각이 겹치는 사실.

## 5. 못 읽은 것

빈칸 셋과 붙는 조건.

## 6. 다시 확인하는 질의

실제로 던진 질의를 END 와 W 값과 함께 그대로.
```
