# pglog.md 틀

회차 폴더 `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/pglog.md` 에 씁니다. 머리의 YAML 은 [report/report.md](../../../report/report.md) 가 읽는 부분이라 키 이름을 바꾸지 않습니다. `verdict` 는 `ok`, `warn`, `fail`, `unread` 넷 중 하나입니다.

```markdown
---
skill: pglog
verdict: warn
headline: 서버 Error 0건. 들어온 유저 1,022명 중 실패 26명(2.5%), 전부 ApproachNpc 에서 멈췄고 그중 23명은 시간 초과, 3명은 정상 경쟁입니다
numbers:
  server_error: 0
  server_fatal: 0
  server_warning: 1
  entered_users: 1022
  completed_users: 801
  failed_users: 26
  fail_ratio: 0.025
  failed_approach_timeover: 23      # 마지막 태스크·사유별 실패. 키는 failed_<태스크 소문자>_<timeover|contest>. 있는 것만 씁니다
  failed_approach_contest: 3
  noise_errors: 0
  tick_avg_ms: 4.038
  tick_max_ms: 16.9
  tick_over_budget: 0              # 안정 구간의 50ms 초과 수. 함께 적기만 하고 판정은 아래 _window 로 합니다(2026-10-15)
  ticks: 10214                     # 안정 구간의 틱 수
  tick_over_budget_window: 0       # 회차 전체 구간의 50ms 초과 수 (질의 15). 최우선 목표 판정의 정본(2026-10-15)
  ticks_window: 11919              # 회차 전체 구간의 틱 수 (분모)
  tick_max_ms_window: 16.9         # 회차 전체 구간의 틱 최대
  slow_ticks: 0                    # tick.slow 줄 수. 아래 다섯의 합 (질의 15). 2026-10-12 이전 빌드면 null
  slow_cpu_wait: 0                 # GC 없이 그 밖이 절반 넘음
  slow_gc_mixed: 0                 # GC 가 절반 이하로 낌
  slow_gc: 0                       # GC 멈춤이 절반 넘음
  slow_cpu_work: 0                 # GC 없이 CPU 를 오래 씀
  slow_unmeasured: 0               # CPU 시간을 못 읽음
  slow_wait_major: 0               # GC 와 상관없이 그 밖이 절반 넘은 수(#88 규칙, gc_mixed 와 겹침)
  slow_top_stage: null             # 넘은 처리에서 가장 자주 가장 길었던 단계
  slow_capped: false               # tick.slow 가 프로세스당 5,000줄 상한에 걸려 줄이 모자람
  tick_trend_5min: null            # 길이 20분 이상이면 5분 단위 틱 평균을 "4.25, 4.16, 4.20" 처럼. 아니면 null
  sync_packets: 550339
  sync_objects: 10233691
  parallel_degree: 2
  threadpool_pending_max: 53
  threadpool_pending_avg: 12       # 10초 구간 평균 (질의 7.2)
  threadpool_pending_rows: 20      # 스레드풀 대기가 0 이 아닌 world.summary 줄 수
  threadpool_rows: 54              # 구간의 world.summary 줄 수 (분모)
  threadpool_wait_max_ms: null     # 2026-09-23 저녁 빌드부터. 빈 일감이 도는 데 걸린 최대. 옛 빌드면 null
  threadpool_wait_avg_ms: null     # 같음. 구간 평균
  threadpool_rows_wait_over_5ms: null   # 대기 시간 최대가 5ms 를 넘긴 줄 수 (질의 7.2). 옛 빌드면 null
  threadpool_peak_kind: null       # 정점 틱에 몰린 것: packets | sends | connects | runtime. 옛 빌드면 null
  threadpool_sends_ratio: null     # sends / completed (질의 7.2). 옛 빌드면 null
  users_avg: 193
  cpu_cores: 0.203
  working_set_mb: 399.7            # 안정 구간 최대
  working_set_min_mb: 380.1        # 안정 구간 최소. 최대와 차이가 크면 질의 12 의 추세를 봅니다
  gc_heap_mb: 161.1
  gc_gen2: 11
  idle_tick_ms: 1.2                # 유저 0 일 때(회차 앞뒤 줄)의 틱 평균. 회차끼리 바닥을 견주는 값 (질의 11)
  idle_ws_mb: 359.6                # 유저 0 일 때의 작업 집합 최소. 회차 뒤에 돌아오는지 보는 값 (질의 11)
  server_builds:                   # 서버(host, mode)마다 구간 앞 마지막 기동 (질의 1)
    - { host: g01, mode: Game, build: 90af071, started_kst: "2026-09-23 10:18:19" }
    - { host: g01, mode: Login, build: bd17bf7, started_kst: "2026-09-23 10:18:20" }
window_used: ["2026-09-23T04:21:30Z", "2026-09-23T04:30:30Z"]
unread: []
---

# 로그 분석 · 회차 <날짜 시각> (허브 #N)

## 1. 판정과 근거

한 문단. 서버 오류 유무, 들어온 유저 중 실패 유저, 소음으로 가른 것과 근거.

## 2. 빌드와 조건

서버 빌드와 기동 시각, 구간 안 재시작 여부, LoadGen 빌드, 최종 적용 조건, 안정 구간. 시나리오의 태스크별 제한 시간과 회차 길이를 나란히 적고, 회차보다 긴 제한 시간이 있으면 "이 회차에서는 볼 수 없는 실패" 라고 적습니다.

## 3. 서버 로그

Error·Fatal·Warning 표. 없으면 "없음".

## 4. LoadGen 오류 분류

이벤트·태스크·사유별 건수, 유저 수, 계속된 유저 수, 첫 발생, 적용한 규칙과 판정.

## 5. 실패율

들어온 유저, 완주, 실패. 실패의 마지막 태스크별 내역.

## 6. world.summary 구간 값

틱, 단계, 자원, 동기화, 길찾기, 스레드풀. Grafana 분석이 못 읽는 값이 여기 있습니다. 길이 20분 이상이면 5분 단위 추세 한 줄(질의 12). 유저 0 의 바닥 틱과 작업 집합(질의 11).

## 7. 스레드풀 대기의 종류

구간 전체의 종류별 비율과 5ms 를 넘긴 구간 수(질의 7.2), 정점 틱 몇 개의 내역(질의 7.1). 옛 빌드면 "종류 못 읽음".

## 8. 시각을 나란히

분 단위 실패와 서버가 튄 줄. 마지막 태스크 종류마다 실패 유저 한 명의 흐름. 이동·접근 실패면 입장 위치 비교(질의 13). 겹치는 사실만.

## 9. 다시 확인하는 질의

실제로 던진 질의를 :FROM, :TO 값과 함께.
```
