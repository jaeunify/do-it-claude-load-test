---
skill: grafana
verdict: ok
headline: 틱 0.80ms(예산 1.6%)로 서버는 한가했고, 10명 모두 로그인부터 이동까지 마쳐 예산 대비 걸린 것이 없습니다. 첫 핑 10건은 여전히 모두 2ms 를 넘었습니다
numbers:
  tick_avg_ms: 0.80                # 안정 구간, 묶음 G (전체 구간도 0.80)
  stage_top: "8_sync 0.31ms"
  users_avg: 10                    # 안정 구간
  agents: 2
  cpu_cores_game: 0.036            # 안정 구간 (전체 구간도 0.036)
  cpu_cores_login: 0.0008          # 안정 구간 (전체 구간 0.0015)
  working_set_game_mb: 332
  working_set_login_mb: 238
  gc_pause_game_ms: 0
  gc_count_game: 0
  exceptions_game: 0               # 원시 차이도 0
  lock_contentions_game: 3         # 원시 차이. increase 외삽 2.18
  db_p95_login_ms: 4.75            # 원시 차이 히스토그램, 5ms 버킷 상한 값
  db_p95_game_ms: 4.75             # 5ms 버킷 상한 값
  db_avg_login_ms: 1.86            # 원시 차이
  db_avg_game_ms: 1.16             # 원시 차이(56건)
  db_worker_wait_p95_ms: 4.75      # 5ms 버킷 상한 값. 평균 0.14ms, 46건
  db_worker_queue_max: 0
  db_cmds_login: 50                # 원시 차이
  db_cmds_game: 56                 # 원시 차이
  task_fail_ratio: null            # fail·timerover 시계열이 생기지 않음. 정본은 pglog.md 의 fail_ratio
  task_fail_count: null
  http_error_count: 0              # 서버 30건 모두 200, LoadGen 30건 모두 200
  http_login_p95_ms: 24.25         # 서버 쪽, 원시 차이 히스토그램
  loadgen_http_login_p95_ms: 93.75 # LoadGen 쪽 (8.1), 원시 누적 히스토그램
  ping_rtt_p50_ms: 0.70
  ping_rtt_p95_ms: 8.57
  ping_rtt_avg_ms: 1.96
  ping_rtt_count: 60
  kestrel_active_max: 10
  kestrel_queued_max: 0
  threadpool_queue_max: 0          # 게임 서버. 정본은 pglog.md
  threadpool_threads_max: 3
  tick_trend_5min: null            # 길이 1분이라 묶음 H 대상 아님
  host_cpu_game_pct: 3.2           # 자빅스, 구간 안 표본 1개(05:27:17, 05:26:17~05:27:17 평균)
  host_cpu_login_pct: 1.2
  host_cpu_db_pct: 0.46            # 구간 안 표본(05:26:29). 회차 대부분을 덮는 다음 표본 0.48
  host_cpu_agent1_pct: 5.1
  host_cpu_agent2_pct: 5.7
  host_mem_game_pct: 37.6
  host_mem_db_pct: 23.5
  host_net_out_game_mbps: 0.15     # 3분 표본(05:25:03~05:28:03 평균). 회차 1분이 섞인 값
  host_net_in_agent1_mbps: 0.057   # 3분 표본(05:24:59~05:27:59 평균)
  host_disk_wait_db_ms: 0          # 구간 안 표본(05:27:20). 다음 표본 0.75
window_used: ["2026-12-10T05:26:24Z", "2026-12-10T05:27:24Z"]
unread: ["운영체제 소켓 수 (자빅스에 항목 없음)", "태스크 실패 건수·비율 (fail·timerover 시계열이 생기지 않아 0 으로 두지 않음, 정본은 pglog.md)", "틱 최대·50ms 초과 틱 수 (Prometheus 에 없음, 정본은 pglog.md 의 world.summary)", "병렬 도수 (world.summary)"]
---

# Grafana 지표 · 회차 2026-12-10 14:26 KST (허브 #218)

- 전체 구간: 2026-12-10 14:26:24 ~ 14:27:24 KST (05:26:24Z ~ 05:27:24Z), 60초
- 안정 구간: 2026-12-10 14:26:29 ~ 14:27:24 KST (05:26:29Z ~ 05:27:24Z), 55초. `run.md` 의 `steady_utc` 에 적었습니다.
- 조건: 에이전트 2대(load-gen-agent-g01, g02) × 5명 = 10명, `scenario_move.json`, 게임 장비 n2-custom-2-4096(2 vCPU). 봇만 r99 에서 r100(TCP 로그인 직후 첫 핑)으로 바뀌었고 나머지는 #217 과 같습니다.
- 견줌: 같은 조건의 #217(`../2026-12-10-1410/grafana.md`)과만 견줍니다.

## 1. 판정과 근거

판정은 `ok` 입니다. 안정 구간 틱 평균이 0.80ms 로 예산 50ms 의 1.6% 이고, 게임 서버는 2 vCPU 중 0.036코어(1.8%)만 썼으며, 10명이 Login, GameLogin, Character, FieldEnter 를 각 10번 모두 성공하고 Move 를 53번 마쳤습니다. 서버 HTTP 30건과 LoadGen HTTP 30건이 전부 200 이었고, DB 명령 실패·거부, 스레드풀 대기, DB 워커 큐, 로직 큐가 모두 0 이었습니다. 서버 쪽 숫자는 #217 과 거의 같습니다(틱 0.80 → 0.80ms, 게임 CPU 0.037 → 0.036코어). 바뀐 것은 봇 쪽 핑으로, 핑이 50건에서 60건이 되었고 TCP 로그인 직후 첫 핑 10건이 모두 2ms 를 넘었습니다(평균 8.0ms). 나머지 50건은 평균 0.74ms 입니다.

## 2. 지표 표

값은 전체 구간(60초) 기준이고, 안정 구간 값은 따로 적었습니다. #217 에서 정한 대로 **게임 서버 지표는 `job`·`instance` 라벨이 없어** `job=""` 로 골랐고, 로그인 서버는 `job="LoginServer"` 입니다. 회차 중에 처음 생긴 시계열은 `increase([60s])` 가 크게 덜 세므로(이번에도 Login 성공 0, 로그인 HTTP 0, 로그인 DB 명령 0 으로 나옴) **LoadGen 은 원시 누적 값(프로세스마다 0 에서 시작), 서버 카운터는 `x - x offset 70s` 차이**로 다시 읽었습니다. 05:26:20Z 에 `{job="LoadGen"}` 시계열이 하나도 없어 원시 누적 값은 이번 회차 프로세스의 값입니다. 표에서 "원시" 라고 적은 값이 그것입니다.

### 묶음 1. 회차 조건

| 항목 | 값 |
|---|---|
| 에이전트 수 | 2 |
| LoadGen 동시 유저 최대 | 10 |
| 서버 유저 평균 / 최대 (전체) | 10 / 10 |
| 서버 유저 평균 (안정) | 10 |
| 유저 흐름 (5초 간격) | 05:26:24 0명 → 05:26:29 10명 → 05:27:24 10명 → 05:27:29 0명 |

### 묶음 2. 서버 스펙

| 항목 | 게임 | 로그인 |
|---|---|---|
| vCPU (`dotnet_process_cpu_count`) | 2 | 2 |
| 병렬 도수 | 다른 문서(world.summary) | - |

### 묶음 3. CPU (프로세스 / 장비)

| 항목 | 게임 | 로그인 |
|---|---|---|
| 프로세스 사용 코어 (전체) | 0.036 | 0.0015 |
| 프로세스 사용 코어 (안정) | 0.036 | 0.0008 |
| 장비 CPU % (자빅스, 구간 안 표본) | 3.2 (05:27:17) | 1.2 (05:26:53) |
| 장비 CPU % (자빅스, 앞 표본) | 5.5 (05:26:17) | 1.2 (05:25:53) |
| 장비 CPU % (자빅스, 다음 표본) | 2.6 (05:28:17) | 1.2 (05:27:53) |
| 장비 부하 평균 1분 | 0.16 (05:27:02) | - |

| 장비 | CPU % 구간 안 | CPU % 다음 표본 | 메모리 % |
|---|---|---|---|
| load-skybarley-gamedb-g01 | 0.46 (05:26:29) | 0.48 (05:27:29) | 23.5 (05:27:09) |
| load-gen-agent-g01 | 5.1 (05:27:05) | 2.2 (05:28:05) | 37.5 (05:26:45) |
| load-gen-agent-g02 | 5.7 (05:27:16) | 1.6 (05:28:16) | 37.1 (05:26:56) |

자빅스 CPU 는 1분 표본이고 값은 앞 1분의 평균입니다. 게임 장비의 구간 안 표본(05:27:17, 3.2%)은 05:26:17~05:27:17 을 덮어 회차 53초가 들어 있습니다. 프로세스 0.036코어는 2 vCPU 의 1.8% 라 장비 3.2% 와 같은 자리로 봅니다. 회차 앞 1분을 덮는 표본(05:26:17)은 5.5% 로 회차 중보다 높습니다. #217 에서도 회차 앞 표본이 6.0% 로 높았습니다. 무엇인지는 이 문서에서 가리지 않습니다.

### 묶음 4. 메모리, GC, 예외, 잠금, 스레드풀

| 항목 | 게임 | 로그인 |
|---|---|---|
| 작업 집합 최대 MB | 332 | 238 |
| 장비 메모리 % (자빅스) | 37.6 (05:26:57) | 32.0 (05:26:33) |
| GC 멈춤 합 ms | 0 | 0 |
| GC 횟수 | 0 | 0 |
| 예외 수 | 0 (원시 차이도 0) | 0 |
| 잠금 경합 수 | 3 (원시 차이, 외삽 2.18) | 3 (원시 차이, 외삽 2.18) |
| 스레드풀 대기 최대 | 0 | 0 |
| 스레드풀 스레드 최대 | 3 | 4 |

### 묶음 5. 틱

| 항목 | 안정 구간 | 전체 구간 |
|---|---|---|
| 틱 평균 ms (단계 합 / 2_think 수) | 0.80 | 0.80 |
| 틱 수 | 1,100 (55초, 초당 20) | 1,200 |
| 5분 추세 (묶음 H) | 대상 아님(1분 회차) | |
| 틱 최대, 50ms 초과 수 | 다른 문서(pglog.md) | |

### 묶음 6. 단계별 평균 ms (아홉 단계 전부, 안정 구간)

| 단계 | 평균 ms | 전체 구간 |
|---|---|---|
| 1_spawn | 0.0009 | 0.0009 |
| 2_think | 0.174 | 0.173 |
| 3_act | 0.056 | 0.056 |
| 4_receive | 0.043 | 0.043 |
| 5_move | 0.150 | 0.150 |
| 7_commit | 0.054 | 0.054 |
| 8_enter | 0.014 | 0.014 |
| 8_attack | 0.0011 | 0.0011 |
| 8_sync | 0.308 | 0.308 |

단계 p95 는 5ms 버킷이라 적지 않습니다. 아홉 단계 모두 #217 과 0.002ms 안에서 같습니다.

### 묶음 7. 객체

| 항목 | 값 |
|---|---|
| NPC 평균 | 1,000 |
| Player 평균 | 10 |

### 묶음 8. 소켓 (대리 값)

| 항목 | 값 |
|---|---|
| 게임 TCP 세션 최대 | 10 |
| 로그인 Kestrel 활성 연결 최대 | 10 |
| 로그인 Kestrel 대기 연결 최대 | 0 |
| 운영체제 소켓 수 | 못 읽음(자빅스에 항목 없음) |

### 묶음 9. 동기화 패킷·셀 넘김

다른 문서(world.summary). 참고로 Prometheus 의 게임 서버 패킷 수(원시 차이, 05:26:14~05:27:24)는 CsPingRequest 60, CsMoveRequest 60, InternalConnectNotification·CsLoginRequest·CsCharacterListRequest·CsCharacterSelectRequest·CsFieldEnterRequest 각 10, CsCharacterCreateRequest 0, InternalDisconnectNotification 0(접속 종료는 05:27:24 뒤)입니다. 길찾기 요청은 found 8,321, trivial 195, 보낸 패킷은 11,428 입니다.

#217 과 견주면 CsPingRequest 가 50 에서 60 으로 10건(유저마다 1건) 늘었고, CsCharacterCreateRequest 가 10 에서 0 이 되었습니다.

### 묶음 10. DB

| 항목 | 게임 | 로그인 |
|---|---|---|
| 명령 수 (원시 차이) | 56 (select 30, update 26, insert 0) | 50 (select 20, update 20, insert 10) |
| 명령 수 (`increase` 외삽, 참고) | select 0, update 16.4, insert 0 | select 0, update 0, insert 0 |
| 명령 p95 ms (원시 차이 히스토그램) | 4.75 (5ms 버킷 상한) | 4.75 (5ms 버킷 상한) |
| 명령 평균 ms (원시 차이) | 1.16 | 1.86 |
| DB 워커 큐 대기 p95 ms | 4.75 (5ms 버킷 상한), 평균 0.14, 46건 | - |
| 워커 큐 길이 최대 | 0 | - |
| 큐 가득 거부 | 0 (시계열 없음 → `or vector(0)`) | |
| 명령 실패 | 0 (시계열 없음 → `or vector(0)`) | |
| DB 장비 sda 쓰기 대기 ms | 0 (05:27:20), 앞 0, 다음 0.75 | |

`increase([60s])` 는 로그인 DB 명령을 전부 0, p95 를 NaN 으로 읽었습니다. 원시 차이를 정본으로 씁니다. #217 과 견주면 게임 DB 는 78 에서 56 건(insert 10 → 0, select 40 → 30), 로그인 DB 는 60 에서 50 건(insert 30 → 10, update 10 → 20)입니다. 캐릭터 생성 요청이 0 인 것과 맞물려, #217 에서 만든 계정과 캐릭터를 이번에 다시 쓴 것으로 보입니다(같은 `--user_prefix=sb`). 확인은 로그 문서에서 합니다.

### 묶음 11. 느린 쿼리

다른 문서(MySQL).

### 묶음 12. 로그인 HTTP 와 LoadGen 결과

| 경로 | 서버 건수 (원시 차이) | 상태 | 서버 p95 ms (원시 차이) | 서버 평균 ms |
|---|---|---|---|---|
| api/Login | 10 | 200 | 24.25 | 12.8 |
| api/World/list | 10 | 200 | 4.75 | 0.20 |
| api/World/select | 10 | 200 | 9.7 | 6.2 |

| 태스크 | succ (원시) | fail | timerover |
|---|---|---|---|
| Login | 10 | 시계열 없음 | 시계열 없음 |
| GameLogin | 10 | 시계열 없음 | 시계열 없음 |
| Character | 10 | 시계열 없음 | 시계열 없음 |
| FieldEnter | 10 | 시계열 없음 | 시계열 없음 |
| Move | 53 | 시계열 없음 | 시계열 없음 |

LoadGen 이 받은 HTTP 상태는 200 만 30건(에이전트마다 15건, api 마다 10건)입니다. `scenario_creation_total` 10, 회차 끝 `task_running` 은 Move 9 입니다. Login·GameLogin·Character·FieldEnter 는 05:26:32 표본에서 이미 각 10건이었습니다.

### LoadGen 응답 시간 (8.1)

이 봇의 `http_latency_milliseconds` 는 `task_name` 이 아니라 `api` 라벨을 씁니다. 묶음 E 의 `by (task_name)` 은 한 줄로 뭉쳐 비었고(`http_n` 0), `by (api)` 로 원시 누적 히스토그램을 다시 읽었습니다.

| HTTP API | 건수 | p50 ms | p95 ms | 평균 ms | 서버 평균 ms | 차이(평균) |
|---|---|---|---|---|---|---|
| api/Login | 10 | 45.8 | 93.75 | 46.4 | 12.8 | 33.7 |
| api/World/list | 10 | 6.9 | 9.7 | 5.8 | 0.20 | 5.6 |
| api/World/select | 10 | 16.7 | 24.2 | 13.2 | 6.2 | 7.0 |

| TCP 핑 왕복 | 전체 | 첫 핑 10건 (05:26:30 표본) | 나머지 50건 |
|---|---|---|---|
| 건수 | 60 (10명 × 6번) | 10 | 50 |
| p50 ms | 0.70 | 버킷 5~10 안 | 1 이하(43건) |
| p95 ms | 8.57 | 10~20 버킷 1건 | 1.82 (`increase` 값) |
| 평균 ms | 1.96 | 8.04 | 0.74 |
| 버킷 분포 | ≤1: 43, 1~2: 6, 2~5: 3, 5~10: 7, 10~20: 1 | ≤1: 0, 1~2: 0, 2~5: 2, 5~10: 7, 10~20: 1 | ≤1: 43, 1~2: 6, 2~5: 1 |

핑 누적 수는 05:26:30 에 10, 그 뒤 10초마다 10씩 올라 05:26:40 에 60 이 되었습니다. 첫 묶음 10건의 합은 80.4ms 이고 다음 묶음부터는 묶음마다 6.7~9.5ms(건당 0.7~1.0ms)입니다.

| 태스크 | 건수 | 평균 ms | p50 ms | p95 ms |
|---|---|---|---|---|
| Login | 10 | 84.3 | 75 | 97.5 |
| GameLogin | 10 | 121.0 | 175 | 242.5 |
| Character | 10 | 63.9 | 75 | 97.5 |
| FieldEnter | 10 | 38.0 | 30 | 48 |
| Move | 53 | 9,805 | 10,536 | 19,054 |

시나리오 단계 이름은 Login, GameLogin, Character, FieldEnter, Move 다섯이고 문서 라벨 표의 나머지 단계는 이 시나리오에 없습니다. 10건뿐인 태스크의 p50·p95 는 버킷 보간 값이라 평균을 먼저 봅니다. Move 는 이동 도착을 기다리는 태스크라 10초 안팎이 이 시나리오의 범위로 보입니다. p95 가 10,000 을 넘으므로 제한 시간 상한 값은 아닙니다.

### 서버 안의 줄 넷 (12절)

| 항목 | 값 |
|---|---|
| 로직 큐 최대 | 0 |
| 전송 큐 최대 | 1 |
| 전송 대기 평균 ms | 0.13 |
| 전송 대기 최대 ms | 2.83 |
| 전송 버림 | 0 (시계열 없음 → `or vector(0)`) |
| 스레드풀 앞 대기 최대 (`game_threadpool_pending`) | 0 |

### 장비 네트워크 (자빅스, 3분 표본)

네트워크 항목은 표본 간격이 3분이라 1분 회차를 따로 떼어 읽지 못합니다. 회차를 덮는 표본만 적습니다.

| 장비 | 표본 시각 | 수신 Mbps | 송신 Mbps |
|---|---|---|---|
| 게임 | 05:28:00, 05:28:03 (회차 전체 포함) | 0.061 | 0.15 |
| 에이전트 g01 | 05:27:59, 05:28:02 (회차 전체 포함) | 0.057 | 0.090 |
| 에이전트 g02 | 05:28:24, 05:28:27 (회차 전체 포함) | 0.059 | 0.091 |
| DB | 05:28:12, 05:28:15 (회차 전체 포함) | 0.025 | 0.0083 |
| 로그인 | 05:29:29, 05:29:32 (회차 55초 포함) | 0.022 | 0.061 |

## 3. 판정 세 표

### 예산 대비

| 항목 | 값 | 예산 | 비율 | 판정 |
|---|---|---|---|---|
| 틱 평균 (안정) | 0.80ms | 50ms | 1.6% | 통과 |
| 태스크 실패율 (건수) | fail 시계열 없음, succ 93건 | 20% (정본은 pglog.md) | 못 셈 | 판정 안 함 |
| DB p95 로그인 / 게임 | 4.75 / 4.75ms | 10ms | 48% / 48% | 통과 (5ms 버킷 안) |
| 스레드풀 대기 최대 | 0 / 0 | 0 근처 | - | 통과 |

### 스펙 대비

| 항목 | 값 | 스펙 | 비율 |
|---|---|---|---|
| 게임 프로세스 사용 코어 (안정) | 0.036 | 2 vCPU | 1.8% |
| 게임 장비 CPU (자빅스) | 3.2% (구간 안 표본) | 2 vCPU | - |
| 로그인 프로세스 사용 코어 (안정) | 0.0008 | 2 vCPU | 0.04% |
| 게임 작업 집합 | 332MB | 4,096MB | 8.1% |
| 게임 장비 메모리 | 37.6% | 4,096MB | - |
| 로그인 작업 집합 | 238MB | 장비 메모리 모름 | - |

### 부하 대비

| 항목 | 값 |
|---|---|
| 유저당 틱 | 0.080ms (0.80ms / 10명) |
| 유저당 게임 DB 명령 | 5.6건/분 (56 / 10명) |
| 로그인당 로그인 DB 명령 | 5건 (50 / 로그인 10번) |
| 유저당 게임 CPU | 0.0036코어 |

## 4. 걸린 것과 다음에 볼 곳

예산 대비로 걸린 것은 없습니다. 판정과 별개로 다음 사실을 적어 둡니다. 원인은 정하지 않습니다.

- **첫 핑이 느림 (r100 변경과 관련)**: 핑이 TCP 로그인 직후로 앞당겨져 건수가 50 에서 60 이 되었습니다. 첫 묶음 10건(05:26:30 표본)이 모두 2ms 를 넘었고(2~5ms 2건, 5~10ms 7건, 10~20ms 1건, 평균 8.0ms), 그 뒤 50건은 평균 0.74ms, 49건이 2ms 안입니다. 전체 p95 는 11.7 에서 8.57ms, 평균은 2.21 에서 1.96ms 로 내려갔지만 꼬리는 그대로 첫 핑에 있습니다. #217 에서도 튄 핑은 첫 10초 안쪽으로 보였습니다. 같은 시각 서버 지표는 전송 큐 최대 1, 전송 대기 최대 2.83ms 외에 튄 것이 없습니다. 첫 핑이 접속·필드 입장 직후 처리와 겹치는지는 로그 문서에서 봅니다.
- **로그인 왕복이 #217 보다 짧음**: 서버 쪽 api/Login 평균이 56.3 에서 12.8ms, p95 가 73.75 에서 24.25ms 로, LoadGen 쪽 평균이 91.5 에서 46.4ms, p95 가 212.5 에서 93.75ms 로 줄었습니다. 로그인 DB insert 가 30 에서 10, 캐릭터 생성 요청이 10 에서 0 이 된 것과 같은 회차입니다. 계정·캐릭터를 다시 쓴 몫으로 보이며 로그 문서에서 확인합니다. 클라이언트-서버 평균 차이는 33.7ms(#217 35.2ms)로 비슷합니다.
- **게임 장비 CPU 회차 앞 표본 5.5%**: 05:26:17 표본(회차 앞 1분)이 회차 중 표본 3.2% 보다 높습니다. #217 의 회차 앞 표본도 6.0% 였습니다.
- **분석 절차에 대한 사실** (#217 과 같음): 게임 서버 지표는 `job` 라벨이 없고, LoadGen HTTP 지표는 `api`·`status` 라벨을 쓰며, 1분 회차는 `increase` 가 크게 덜 셉니다. 이번에는 로그인 서버 카운터(HTTP, DB)까지 `increase` 가 0 으로 나왔습니다.

## 5. 못 읽은 것

- 운영체제 소켓 수: 자빅스에 항목이 없습니다. 게임 세션 10, Kestrel 활성 10, LoadGen active_users 10 이 대리 값입니다.
- 태스크 실패 건수·비율: `scenario_result_total` 에 `fail`·`timerover` 시계열이 생기지 않았습니다. 0 으로 적지 않고 비웁니다. 정본은 pglog.md 의 실패 유저 비율입니다.
- 틱 최대와 50ms 초과 틱 수: Prometheus 에 구간 값이 없습니다(누적 게이지는 쓰지 않음). 정본은 pglog.md(world.summary)입니다.
- 병렬 도수: world.summary 에서 옵니다.
- 장비 네트워크의 회차 1분 값: 3분 표본이라 섞인 값만 있습니다.

## 6. 다시 확인하는 질의

데이터소스 uid `prometheus`. 전체 구간 END=`2026-12-10T05:27:24Z`, W=`60s`, `<W초>`=60. 안정 구간 SEND=`2026-12-10T05:27:24Z`, SW=`55s`, `<SW초>`=55. 따로 적지 않은 것은 즉시 질의입니다.

라벨 확인

```promql
count by (__name__, job, instance) ({__name__=~"dotnet_process_cpu_count|dotnet_process_cpu_time_seconds_total|game_users|game_sessions|db_commands_total|kestrel_active_connections|http_server_request_duration_seconds_count|active_users|game_stage_duration_milliseconds_count"})
count({job="LoadGen"})   # endTime 2026-12-10T05:26:20Z → 빈 결과 (회차 전 LoadGen 시계열 없음)
```

안정 구간 정하기 (범위 질의)

```promql
sum(game_users)   # 05:25:24Z~05:29:24Z step 60, 그리고 05:26:04Z~05:27:44Z step 5
```

묶음 A

```promql
label_replace(count(count by (instance) (active_users{job="LoadGen"})), "m", "agents", "", "")
or label_replace(sum(max_over_time(active_users{job="LoadGen"}[60s])), "m", "lg_users_max", "", "")
or label_replace(avg_over_time(game_users[60s]), "m", "users_avg", "", "")
or label_replace(max_over_time(game_users[60s]), "m", "users_max", "", "")
or label_replace(max by (job) (dotnet_process_cpu_count{job="LoginServer"}), "m", "vcpu", "", "")
or label_replace(label_replace(max(dotnet_process_cpu_count{job=""}), "job", "GameServer(무라벨)", "", ""), "m", "vcpu", "", "")
or label_replace(max_over_time(game_sessions[60s]), "m", "sessions_max", "", "")
or label_replace(max(max_over_time(kestrel_active_connections{job="LoginServer"}[60s])), "m", "kestrel_active_max", "", "")
or label_replace(max(max_over_time(kestrel_queued_connections{job="LoginServer"}[60s])), "m", "kestrel_queued_max", "", "")
```

묶음 B (`job=~"LoginServer|"`, 결과에 job 이 없는 줄이 게임 서버)

```promql
label_replace(sum by (job) (increase(dotnet_process_cpu_time_seconds_total{job=~"LoginServer|"}[60s])) / 60, "m", "cpu_cores", "", "")
or label_replace(max by (job) (max_over_time(dotnet_process_memory_working_set_bytes{job=~"LoginServer|"}[60s])) / 1048576, "m", "ws_mb", "", "")
or label_replace(sum by (job) (increase(dotnet_gc_pause_time_seconds_total{job=~"LoginServer|"}[60s])) * 1000, "m", "gc_pause_ms", "", "")
or label_replace(sum by (job) (increase(dotnet_gc_collections_total{job=~"LoginServer|"}[60s])), "m", "gc_count", "", "")
or label_replace(sum by (job) (increase(dotnet_exceptions_total{job=~"LoginServer|"}[60s])), "m", "exceptions", "", "")
or label_replace(sum by (job) (increase(dotnet_monitor_lock_contentions_total{job=~"LoginServer|"}[60s])), "m", "lock_contentions", "", "")
or label_replace(max by (job) (max_over_time(dotnet_thread_pool_queue_length_total{job=~"LoginServer|"}[60s])), "m", "tp_queue_max", "", "")
or label_replace(max by (job) (max_over_time(dotnet_thread_pool_thread_count_total{job=~"LoginServer|"}[60s])), "m", "tp_threads_max", "", "")
```

묶음 C (`by (job, app, ...)` 로 넓힘)

```promql
label_replace(sum by (job, app, op) (increase(db_commands_total[60s])), "m", "db_cmds", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, job, app) (increase(db_command_duration_milliseconds_bucket[60s]))), "m", "db_p95", "", "")
or label_replace(sum by (job, app) (increase(db_command_duration_milliseconds_sum[60s])) / clamp_min(sum by (job, app) (increase(db_command_duration_milliseconds_count[60s])), 1), "m", "db_avg", "", "")
or label_replace(histogram_quantile(0.95, sum by (le) (increase(db_worker_wait_milliseconds_bucket[60s]))), "m", "db_worker_wait_p95", "", "")
or label_replace(max(max_over_time(db_worker_queue[60s])), "m", "db_worker_queue_max", "", "")
or label_replace(sum(increase(db_worker_rejected_total[60s])) or vector(0), "m", "db_rejected", "", "")
or label_replace(sum(increase(db_command_errors_total[60s])) or vector(0), "m", "db_errors", "", "")
```

묶음 D, E, F 는 문서 본문 그대로 `[60s]` 로 불렀고(로그인 HTTP 0, Login 등 succ 0, `http_n` 0, 핑 50.66건, Move 51.75건으로 덜 셈), 아래 원시 값 질의로 다시 읽었습니다.

```promql
label_replace(sum by (label, task_name) (scenario_result_total{job="LoadGen"}), "m", "lg_result_raw", "", "")
or label_replace(sum by (label, api) (http_status_total{job="LoadGen"}), "m", "lg_http_status_raw", "", "")
or label_replace(histogram_quantile(0.5, sum by (le, api) (http_latency_milliseconds_bucket{job="LoadGen"})), "m", "http_p50", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, api) (http_latency_milliseconds_bucket{job="LoadGen"})), "m", "http_p95", "", "")
or label_replace(sum by (api) (http_latency_milliseconds_sum{job="LoadGen"}) / sum by (api) (http_latency_milliseconds_count{job="LoadGen"}), "m", "http_avg", "", "")
or label_replace(sum by (api) (http_latency_milliseconds_count{job="LoadGen"}), "m", "http_n", "", "")
or label_replace(count(count by (instance) (scenario_result_total{job="LoadGen"})), "m", "lg_instances", "", "")
```

```promql
label_replace(sum by (status, api) (http_status_total{job="LoadGen"}), "m", "lg_http_status_raw", "", "")
or label_replace(sum by (le) (ping_rtt_milliseconds_bucket{job="LoadGen"}), "m", "ping_bucket", "", "")
or label_replace(sum by (instance) (ping_rtt_milliseconds_count{job="LoadGen"}), "m", "ping_n_by_agent", "", "")
or label_replace(sum by (instance) (http_status_total{job="LoadGen"}), "m", "http_by_agent", "", "")
```

```promql
label_replace(sum by (task_name) (task_elapsed_milliseconds_sum{job="LoadGen"}) / sum by (task_name) (task_elapsed_milliseconds_count{job="LoadGen"}), "m", "task_avg_raw", "", "")
or label_replace(sum by (task_name) (task_elapsed_milliseconds_count{job="LoadGen"}), "m", "task_n_raw", "", "")
or label_replace(histogram_quantile(0.5, sum by (le, task_name) (task_elapsed_milliseconds_bucket{job="LoadGen"})), "m", "task_p50_raw", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, task_name) (task_elapsed_milliseconds_bucket{job="LoadGen"})), "m", "task_p95_raw", "", "")
or label_replace(sum(ping_rtt_milliseconds_count{job="LoadGen"}), "m", "ping_n_raw", "", "")
or label_replace(sum(ping_rtt_milliseconds_sum{job="LoadGen"}) / sum(ping_rtt_milliseconds_count{job="LoadGen"}), "m", "ping_avg_raw", "", "")
or label_replace(histogram_quantile(0.5, sum by (le) (ping_rtt_milliseconds_bucket{job="LoadGen"})), "m", "ping_p50_raw", "", "")
or label_replace(histogram_quantile(0.95, sum by (le) (ping_rtt_milliseconds_bucket{job="LoadGen"})), "m", "ping_p95_raw", "", "")
or label_replace(sum by (label) (scenario_creation_total), "m", "creation", "", "")
or label_replace(sum by (task_name) (task_running), "m", "task_running", "", "")
```

첫 핑 묶음 (즉시 질의 endTime `2026-12-10T05:26:32Z`, 그리고 범위 질의 05:26:20Z~05:28:00Z step 5)

```promql
label_replace(sum by (le) (ping_rtt_milliseconds_bucket{job="LoadGen"}), "m", "ping_bucket_first", "", "")
or label_replace(sum(ping_rtt_milliseconds_count{job="LoadGen"}), "m", "ping_n", "", "")
or label_replace(sum by (task_name) (scenario_result_total{job="LoadGen"}), "m", "succ", "", "")
```

```promql
label_replace(sum(ping_rtt_milliseconds_count{job="LoadGen"}), "m", "ping_n", "", "") or label_replace(sum(ping_rtt_milliseconds_sum{job="LoadGen"}), "m", "ping_sum", "", "") or label_replace(sum(active_users{job="LoadGen"}), "m", "active", "", "") or label_replace(sum(scenario_result_total{job="LoadGen",task_name="Move"}), "m", "move_succ", "", "")
```

서버 카운터 원시 차이

```promql
label_replace(sum by (app, op) (db_commands_total) - sum by (app, op) (db_commands_total offset 70s), "m", "db_cmds_delta70", "", "")
or label_replace(sum by (http_route, http_response_status_code) (http_server_request_duration_seconds_count{job="LoginServer"}) - sum by (http_route, http_response_status_code) (http_server_request_duration_seconds_count{job="LoginServer"} offset 70s), "m", "http_count_delta", "", "")
or label_replace((sum(db_worker_wait_milliseconds_sum) - sum(db_worker_wait_milliseconds_sum offset 70s)) / clamp_min(sum(db_worker_wait_milliseconds_count) - sum(db_worker_wait_milliseconds_count offset 70s), 1), "m", "db_worker_wait_avg", "", "")
or label_replace(sum(db_worker_wait_milliseconds_count) - sum(db_worker_wait_milliseconds_count offset 70s), "m", "db_worker_wait_n", "", "")
or label_replace(sum by (packet) (game_packets_total) - (sum by (packet) (game_packets_total offset 70s) or sum by (packet) (game_packets_total) * 0), "m", "packets_delta70", "", "")
or label_replace(sum by (result) (game_path_requests_total) - sum by (result) (game_path_requests_total offset 70s), "m", "path_delta70", "", "")
or label_replace(sum(game_send_packets_total) - sum(game_send_packets_total offset 70s), "m", "send_packets_delta70", "", "")
or label_replace(sum(dotnet_exceptions_total{job=""}) - sum(dotnet_exceptions_total{job=""} offset 70s), "m", "exc_game_delta70", "", "")
```

```promql
label_replace(1000 * (sum by (http_route) (http_server_request_duration_seconds_sum{job="LoginServer"}) - sum by (http_route) (http_server_request_duration_seconds_sum{job="LoginServer"} offset 70s)) / clamp_min(sum by (http_route) (http_server_request_duration_seconds_count{job="LoginServer"}) - sum by (http_route) (http_server_request_duration_seconds_count{job="LoginServer"} offset 70s), 1), "m", "http_avg_ms_server", "", "")
or label_replace(1000 * histogram_quantile(0.95, sum by (le, http_route) (http_server_request_duration_seconds_bucket{job="LoginServer"} - http_server_request_duration_seconds_bucket{job="LoginServer"} offset 70s)), "m", "http_p95_ms_delta", "", "")
or label_replace((sum by (app) (db_command_duration_milliseconds_sum) - sum by (app) (db_command_duration_milliseconds_sum offset 70s)) / clamp_min(sum by (app) (db_command_duration_milliseconds_count) - sum by (app) (db_command_duration_milliseconds_count offset 70s), 1), "m", "db_avg_delta", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, app) (db_command_duration_milliseconds_bucket - db_command_duration_milliseconds_bucket offset 70s)), "m", "db_p95_delta", "", "")
or label_replace(histogram_quantile(0.95, sum by (le) (db_worker_wait_milliseconds_bucket - db_worker_wait_milliseconds_bucket offset 70s)), "m", "db_worker_wait_p95_delta", "", "")
or label_replace(sum by (job) (dotnet_monitor_lock_contentions_total{job=~"LoginServer|"}) - sum by (job) (dotnet_monitor_lock_contentions_total{job=~"LoginServer|"} offset 70s), "m", "lock_delta70", "", "")
```

묶음 G (안정 구간, `[55s]`, `/ 55`)

```promql
label_replace(sum by (stage) (increase(game_stage_duration_milliseconds_sum[55s])) / clamp_min(sum by (stage) (increase(game_stage_duration_milliseconds_count[55s])), 1), "m", "stage_avg", "", "")
or label_replace(sum by (stage) (increase(game_stage_duration_milliseconds_count[55s])), "m", "stage_n", "", "")
or label_replace(sum(increase(game_stage_duration_milliseconds_sum[55s])) / clamp_min(sum(increase(game_stage_duration_milliseconds_count{stage="2_think"}[55s])), 1), "m", "tick_avg", "", "")
or label_replace(sum by (job) (increase(dotnet_process_cpu_time_seconds_total{job=~"LoginServer|"}[55s])) / 55, "m", "cpu_cores_steady", "", "")
or label_replace(avg_over_time(game_users[55s]), "m", "users_avg_steady", "", "")
```

12절 서버 안의 줄과 전체 구간 단계 (`[60s]`)

```promql
label_replace(sum by (stage) (increase(game_stage_duration_milliseconds_sum[60s])) / clamp_min(sum by (stage) (increase(game_stage_duration_milliseconds_count[60s])), 1), "m", "stage_avg_full", "", "")
or label_replace(sum(increase(game_stage_duration_milliseconds_sum[60s])) / clamp_min(sum(increase(game_stage_duration_milliseconds_count{stage="2_think"}[60s])), 1), "m", "tick_avg_full", "", "")
or label_replace(sum(increase(game_stage_duration_milliseconds_count{stage="2_think"}[60s])), "m", "tick_n_full", "", "")
or label_replace(max_over_time(game_logic_queue[60s]), "m", "logic_queue_max", "", "")
or label_replace(max_over_time(game_send_queue_max[60s]), "m", "send_queue_max", "", "")
or label_replace(avg_over_time(game_send_wait_avg_milliseconds[60s]), "m", "send_wait_avg_ms", "", "")
or label_replace(max_over_time(game_send_wait_max_milliseconds[60s]), "m", "send_wait_max_ms", "", "")
or label_replace(sum(increase(game_send_dropped_total[60s])) or vector(0), "m", "send_dropped", "", "")
or label_replace(max_over_time(game_threadpool_pending[60s]), "m", "threadpool_pending_max", "", "")
or label_replace(avg_over_time(game_registry_objects{type=~"NPC|Player"}[60s]), "m", "objects_avg", "", "")
```

자빅스 (질의 11, `grafana_api_request` POST `/api/datasources/uid/ffzleqpzuyz28b/resources/zabbix-api`). 항목 id 는 #217 에서 `item.get` 으로 확인한 문서 표 그대로 썼고 모든 항목이 값을 돌려주었습니다.

```json
{"method":"history.get","params":{"output":["itemid","clock","value"],"history":0,"itemids":["50781","50782","50762","50828","50877","50878","50973","50974","50954","51020","51069","51070","51140","51141"],"time_from":"1796880324","time_till":"1796880504","sortfield":"clock","sortorder":"ASC"}}
{"method":"history.get","params":{"output":["itemid","clock","value"],"history":3,"itemids":["50820","50823","50909","50912","51012","51015","51179","51182","51204","51207"],"time_from":"1796880204","time_till":"1796880744","sortfield":"clock","sortorder":"ASC"}}
```

회차 구간 epoch 은 1796880384(05:26:24Z)~1796880444(05:27:24Z)입니다. 구간 안 표본이 항목마다 하나뿐이라 앞뒤 1분(네트워크는 3~5분)씩 넓혀 덮는 표본을 함께 읽었습니다.
