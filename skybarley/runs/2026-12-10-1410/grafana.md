---
skill: grafana
verdict: ok
headline: 틱 0.80ms(예산 1.6%)로 서버는 한가했고, 10명 모두 로그인부터 이동까지 마쳐 예산 대비 걸린 것이 없습니다
numbers:
  tick_avg_ms: 0.80                # 안정 구간, 묶음 G (전체 구간도 0.80)
  stage_top: "8_sync 0.31ms"
  users_avg: 10                    # 안정 구간
  agents: 2
  cpu_cores_game: 0.037            # 안정 구간
  cpu_cores_login: 0.0008          # 안정 구간 (전체 구간 0.0057)
  working_set_game_mb: 335
  working_set_login_mb: 238
  gc_pause_game_ms: 0
  gc_count_game: 0
  exceptions_game: 0
  lock_contentions_game: 4         # 외삽 4.36
  db_p95_login_ms: 4.9             # 5ms 버킷 안이라 뜻이 약함
  db_p95_game_ms: 4.75             # 5ms 버킷 상한 값
  db_avg_login_ms: 2.25
  db_avg_game_ms: 0.89             # 원시 카운터 차이(78건)
  db_worker_wait_p95_ms: 4.75      # 5ms 버킷 상한 값. 평균 0.63ms
  db_worker_queue_max: 0
  db_cmds_login: 60                # 원시 카운터 차이
  db_cmds_game: 78                 # 원시 카운터 차이
  task_fail_ratio: null            # fail·timerover 시계열이 생기지 않음. 정본은 pglog.md 의 fail_ratio
  task_fail_count: null
  http_error_count: 0              # 서버 30건 모두 200, LoadGen 30건 모두 200
  http_login_p95_ms: 73.75         # 서버 쪽
  loadgen_http_login_p95_ms: 212.5 # LoadGen 쪽 (8.1), 원시 누적 히스토그램
  ping_rtt_p50_ms: 0.68
  ping_rtt_p95_ms: 11.7
  ping_rtt_avg_ms: 2.21
  ping_rtt_count: 50
  kestrel_active_max: 10
  kestrel_queued_max: 0
  threadpool_queue_max: 0          # 게임 서버. 정본은 pglog.md
  threadpool_threads_max: 3
  tick_trend_5min: null            # 길이 1분이라 묶음 H 대상 아님
  host_cpu_game_pct: 6.0           # 자빅스, 구간 안 표본 1개(05:10:17, 앞 1분 평균). 다음 표본 3.1
  host_cpu_login_pct: 1.4
  host_cpu_db_pct: 0.58
  host_cpu_agent1_pct: 6.4
  host_cpu_agent2_pct: 3.1
  host_mem_game_pct: 37.1
  host_mem_db_pct: 23.4
  host_net_out_game_mbps: 0.16     # 3분 표본(05:10:03~05:13:03 평균). 회차 1분이 섞인 값
  host_net_in_agent1_mbps: 0.06    # 3분 표본(05:09:59~05:12:59 평균)
  host_disk_wait_db_ms: 0.67
window_used: ["2026-12-10T05:10:10Z", "2026-12-10T05:11:10Z"]
unread: ["운영체제 소켓 수 (자빅스에 항목 없음)", "태스크 실패 건수·비율 (fail·timerover 시계열이 생기지 않아 0 으로 두지 않음, 정본은 pglog.md)", "틱 최대·50ms 초과 틱 수 (Prometheus 에 없음, 정본은 pglog.md 의 world.summary)", "병렬 도수 (world.summary)"]
---

# Grafana 지표 · 회차 2026-12-10 14:10 KST (허브 #217)

- 전체 구간: 2026-12-10 14:10:10 ~ 14:11:10 KST (05:10:10Z ~ 05:11:10Z), 60초
- 안정 구간: 2026-12-10 14:10:15 ~ 14:11:10 KST (05:10:15Z ~ 05:11:10Z), 55초. `run.md` 의 `steady_utc` 에 적었습니다.
- 조건: 에이전트 2대(load-gen-agent-g01, g02) × 5명 = 10명, `scenario_move.json`, 게임 장비 n2-custom-2-4096(2 vCPU)
- 이전 회차와 견주지 않음(사용자 요청: 처음 테스트처럼).

## 1. 판정과 근거

판정은 `ok` 입니다. 안정 구간 틱 평균이 0.80ms 로 예산 50ms 의 1.6% 이고, 게임 서버는 2 vCPU 중 0.037코어(1.8%)만 썼으며, 10명이 Login, GameLogin, Character, FieldEnter 를 각 10번 모두 성공하고 Move 를 54번 마쳤습니다. 서버 HTTP 30건과 LoadGen HTTP 30건이 전부 200 이었고, DB 명령 실패·거부, 스레드풀 대기, DB 워커 큐, 전송 큐가 모두 0 이었습니다. 1분에 10명이라 서버에 부하라 할 만한 것이 걸리지 않은 회차이고, 이 회차의 쓸모는 새 봇의 관측 지표가 다 들어오는지 확인한 데 있습니다.

## 2. 지표 표

값은 전체 구간(60초) 기준이고, 안정 구간 값은 따로 적었습니다. 이 Prometheus 에서는 **게임 서버 지표에 `job`·`instance` 라벨이 없어** `job=""` 로 골랐고, 로그인 서버는 `job="LoginServer"` 가 붙어 있습니다. 회차 중에 처음 생긴 시계열(LoadGen 전부, 일부 서버 카운터)은 `increase([60s])` 가 크게 덜 세므로(예: Login 성공 0, FieldEnter 1.02) **원시 카운터 값(시작 0)이나 `x - x offset 70s` 차이**로 다시 읽었습니다. 표에서 "원시" 라고 적은 값이 그것입니다.

### 묶음 1. 회차 조건

| 항목 | 값 |
|---|---|
| 에이전트 수 | 2 |
| LoadGen 동시 유저 최대 | 10 |
| 서버 유저 평균 / 최대 (전체) | 10 / 10 |
| 서버 유저 평균 (안정) | 10 |
| 유저 흐름 (5초 간격) | 05:10:10 0명 → 05:10:15 10명 → 05:11:10 10명 → 05:11:15 0명 |

### 묶음 2. 서버 스펙

| 항목 | 게임 | 로그인 |
|---|---|---|
| vCPU (`dotnet_process_cpu_count`) | 2 | 2 |
| 병렬 도수 | 다른 문서(world.summary) | - |

### 묶음 3. CPU (프로세스 / 장비)

| 항목 | 게임 | 로그인 |
|---|---|---|
| 프로세스 사용 코어 (전체) | 0.037 | 0.0057 |
| 프로세스 사용 코어 (안정) | 0.037 | 0.0008 |
| 장비 CPU % (자빅스, 구간 안 표본) | 6.0 (05:10:17) | 1.4 (05:10:53) |
| 장비 CPU % (자빅스, 다음 표본) | 3.1 (05:11:17) | 1.2 (05:11:53) |
| 장비 부하 평균 1분 | 0.12 | - |

| 장비 | CPU % 구간 안 | CPU % 다음 표본 | 메모리 % |
|---|---|---|---|
| load-skybarley-gamedb-g01 | 0.58 (05:10:29) | 0.53 (05:11:29) | 23.4 |
| load-gen-agent-g01 | 6.4 (05:11:05) | 1.6 (05:12:05) | 36.9 |
| load-gen-agent-g02 | 3.1 (05:10:16) | 4.2 (05:11:16) | 36.3 |

자빅스 CPU 는 1분 표본이고 값은 앞 1분의 평균입니다. 게임 장비 6.0% 표본(05:10:17)은 05:09:17~05:10:17 을 덮어 회차 시작 7초만 들어 있고, 회차 대부분을 덮는 표본은 05:11:17 의 3.1% 입니다. 프로세스 0.037코어는 2 vCPU 의 1.8% 라 장비 3.1% 와 같은 자리로 봅니다. 6.0% 는 회차 전 1분에 다른 일이 있었던 값으로 보이고, 무엇인지는 이 문서에서 가리지 않습니다.

### 묶음 4. 메모리, GC, 예외, 잠금, 스레드풀

| 항목 | 게임 | 로그인 |
|---|---|---|
| 작업 집합 최대 MB | 335 | 238 |
| 장비 메모리 % (자빅스) | 37.1 (05:10:57) | 32.0 (05:10:33) |
| GC 멈춤 합 ms | 0 | 0 |
| GC 횟수 | 0 | 0 |
| 예외 수 | 0 (원시 차이도 0) | 0 |
| 잠금 경합 수 | 4 (외삽 4.36) | 4 (외삽 4.36) |
| 스레드풀 대기 최대 | 0 | 0 |
| 스레드풀 스레드 최대 | 3 | 4 |

### 묶음 5. 틱

| 항목 | 안정 구간 | 전체 구간 |
|---|---|---|
| 틱 평균 ms (단계 합 / 2_think 수) | 0.80 | 0.80 |
| 틱 수 | 1,100 (55초, 초당 20) | 1,200 (외삽 1,199.98) |
| 5분 추세 (묶음 H) | 대상 아님(1분 회차) | |
| 틱 최대, 50ms 초과 수 | 다른 문서(pglog.md) | |

### 묶음 6. 단계별 평균 ms (아홉 단계 전부, 안정 구간)

| 단계 | 평균 ms | 전체 구간 |
|---|---|---|
| 1_spawn | 0.0009 | 0.0010 |
| 2_think | 0.174 | 0.175 |
| 3_act | 0.055 | 0.055 |
| 4_receive | 0.044 | 0.044 |
| 5_move | 0.151 | 0.151 |
| 7_commit | 0.055 | 0.055 |
| 8_enter | 0.016 | 0.016 |
| 8_attack | 0.0011 | 0.0011 |
| 8_sync | 0.306 | 0.307 |

단계 p95 는 5ms 버킷이라 적지 않습니다.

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

다른 문서(world.summary). 참고로 Prometheus 의 게임 서버 패킷 수(원시 차이, 05:10:00~05:11:10)는 CsMoveRequest 63, CsPingRequest 50, InternalConnectNotification·CsLoginRequest·CsCharacterListRequest·CsCharacterSelectRequest·CsCharacterCreateRequest·CsFieldEnterRequest 각 10, InternalDisconnectNotification 0(접속 종료는 05:11:10 뒤)입니다. 길찾기 요청은 found 8,361, trivial 190, 보낸 패킷은 11,236 입니다.

### 묶음 10. DB

| 항목 | 게임 | 로그인 |
|---|---|---|
| 명령 수 (원시 차이) | 78 (select 40, update 28, insert 10) | 60 (insert 30, select 20, update 10) |
| 명령 수 (`increase` 외삽, 참고) | select 0, update 19.6, insert 0 | select 21.8, update 10.9, insert 32.7 |
| 명령 p95 ms | 4.75 (5ms 버킷 상한) | 4.9 |
| 명령 평균 ms | 0.89 (원시 차이) | 2.25 |
| DB 워커 큐 대기 p95 ms | 4.75 (5ms 버킷 상한), 평균 0.63, 58건 | - |
| 워커 큐 길이 최대 | 0 (워커 0~7 전부) | - |
| 큐 가득 거부 | 0 (시계열 없음 → `or vector(0)`) | |
| 명령 실패 | 0 (시계열 없음 → `or vector(0)`) | |
| DB 장비 sda 쓰기 대기 ms | 0.67 (05:10:20), 다음 0.50 | |

게임 DB 명령은 회차 첫 몇 초(05:10:10 부근)에 몰려 `increase([60s])` 가 select·insert 를 0 으로 읽었습니다. 원시 차이를 정본으로 씁니다.

### 묶음 11. 느린 쿼리

다른 문서(MySQL).

### 묶음 12. 로그인 HTTP 와 LoadGen 결과

| 경로 | 서버 건수 (원시 차이) | 상태 | 서버 p95 ms | 서버 평균 ms |
|---|---|---|---|---|
| api/Login | 10 | 200 | 73.75 | 56.3 |
| api/World/list | 10 | 200 | 4.75 | 0.11 |
| api/World/select | 10 | 200 | 9.5 | 5.7 |

| 태스크 | succ (원시) | fail | timerover |
|---|---|---|---|
| Login | 10 | 시계열 없음 | 시계열 없음 |
| GameLogin | 10 | 시계열 없음 | 시계열 없음 |
| Character | 10 | 시계열 없음 | 시계열 없음 |
| FieldEnter | 10 | 시계열 없음 | 시계열 없음 |
| Move | 54 | 시계열 없음 | 시계열 없음 |

LoadGen 이 받은 HTTP 상태는 200 만 30건(에이전트마다 15건)입니다. `scenario_creation_total` 10, 회차 끝 `task_running` 은 Move 10(이동 중에 끝남)입니다.

### LoadGen 응답 시간 (8.1)

이 봇의 `http_latency_milliseconds` 는 `task_name` 이 아니라 **`api` 라벨**을 씁니다. 그래서 묶음 E 의 `by (task_name)` 은 한 줄로 뭉쳐 비었고(`http_n` 0), `by (api)` 로 원시 누적 히스토그램을 다시 읽었습니다.

| HTTP API | 건수 | p50 ms | p95 ms | 평균 ms | 서버 평균 ms | 차이(평균) |
|---|---|---|---|---|---|---|
| api/Login | 10 | 81.3 | 212.5 | 91.5 | 56.3 | 35.2 |
| api/World/list | 10 | 6.9 | 9.7 | 6.2 | 0.11 | 6.1 |
| api/World/select | 10 | 16.7 | 24.2 | 13.1 | 5.7 | 7.4 |

| TCP 핑 왕복 | 값 |
|---|---|
| 건수 | 50 (10명 × 10초 간격 5번) |
| p50 ms | 0.68 |
| p95 ms | 11.7 |
| 평균 ms | 2.21 |

`increase([60s])` 로는 핑이 41건, p95 1.47ms 로 나와 앞쪽 표본이 빠집니다. 원시 누적 값을 씁니다.

| 태스크 | 건수 | 평균 ms | p50 ms | p95 ms |
|---|---|---|---|---|
| Login | 10 | 128.5 | 175 | 242.5 |
| GameLogin | 10 | 123.4 | 175 | 242.5 |
| Character | 10 | 77.8 | 75 | 97.5 |
| FieldEnter | 10 | 62.6 | 75 | 175 |
| Move | 54 | 9,200 | 9,167 | 18,875 |

시나리오 단계 이름은 문서 라벨 표의 `SignIn`…`SignOut` 이 아니라 Login, GameLogin, Character, FieldEnter, Move 다섯입니다. 아홉 단계 중 나머지는 이 시나리오에 없습니다. 10건뿐인 태스크의 p50·p95 는 버킷 보간 값이라 평균을 먼저 봅니다. Move 는 이동 도착을 기다리는 태스크라 9초 안팎이 정상 범위로 보입니다.

### 서버 안의 줄 넷 (12절)

| 항목 | 값 |
|---|---|
| 로직 큐 최대 | 0 |
| 전송 큐 최대 | 0 |
| 전송 대기 평균 ms | 0.13 |
| 전송 대기 최대 ms | 3.67 |
| 전송 버림 | 0 (시계열 없음 → `or vector(0)`) |
| 스레드풀 앞 대기 최대 (`game_threadpool_pending`) | 0 |

### 장비 네트워크 (자빅스, 3분 표본)

네트워크 항목은 표본 간격이 3분이라 1분 회차를 따로 떼어 읽지 못합니다. 회차를 덮는 표본만 적습니다.

| 장비 | 표본 시각 | 수신 Mbps | 송신 Mbps |
|---|---|---|---|
| 게임 | 05:13:00, 05:13:03 (05:10~05:13 평균) | 0.061 | 0.16 |
| 에이전트 g01 | 05:12:59, 05:13:02 | 0.057 | 0.096 |
| 로그인 | 05:11:29, 05:11:32 | 0.026 | 0.065 |
| 에이전트 g02 | 05:10:24, 05:10:27 (회차 앞 3분 평균, 회차 14초 포함) | 0.030 | 0.065 |
| DB | 05:10:12, 05:10:15 (회차 앞 3분 평균, 회차 5초 포함) | 0.025 | 0.017 |

## 3. 판정 세 표

### 예산 대비

| 항목 | 값 | 예산 | 비율 | 판정 |
|---|---|---|---|---|
| 틱 평균 (안정) | 0.80ms | 50ms | 1.6% | 통과 |
| 태스크 실패율 (건수) | fail 시계열 없음, succ 94건 | 20% (정본은 pglog.md) | 못 셈 | 판정 안 함 |
| DB p95 로그인 / 게임 | 4.9 / 4.75ms | 10ms | 49% / 48% | 통과 (5ms 버킷 안) |
| 스레드풀 대기 최대 | 0 / 0 | 0 근처 | - | 통과 |

### 스펙 대비

| 항목 | 값 | 스펙 | 비율 |
|---|---|---|---|
| 게임 프로세스 사용 코어 (안정) | 0.037 | 2 vCPU | 1.8% |
| 게임 장비 CPU (자빅스) | 6.0% (구간 안 표본), 3.1% (회차를 덮는 표본) | 2 vCPU | - |
| 로그인 프로세스 사용 코어 (안정) | 0.0008 | 2 vCPU | 0.04% |
| 게임 작업 집합 | 335MB | 4,096MB | 8.2% |
| 게임 장비 메모리 | 37.1% | 4,096MB | - |
| 로그인 작업 집합 | 238MB | 장비 메모리 모름 | - |

### 부하 대비

| 항목 | 값 |
|---|---|
| 유저당 틱 | 0.080ms (0.80ms / 10명) |
| 유저당 게임 DB 명령 | 7.8건/분 (78 / 10명) |
| 로그인당 로그인 DB 명령 | 6건 (60 / 로그인 10번) |
| 유저당 게임 CPU | 0.0037코어 |

## 4. 걸린 것과 다음에 볼 곳

예산 대비로 걸린 것은 없습니다. 판정과 별개로 다음 사실을 적어 둡니다. 원인은 정하지 않습니다.

- **로그인 왕복의 클라이언트-서버 차이**: LoadGen 쪽 api/Login 평균 91.5ms, p95 212.5ms 에 견주어 서버 쪽은 평균 56.3ms, p95 73.75ms 입니다. 평균 35ms 차이는 네트워크, Kestrel 대기, 첫 연결 수립이 섞인 값입니다. 10건뿐이고 첫 요청이라 연결 수립 몫이 클 수 있습니다. 시각별 분포는 로그 문서에서 봅니다.
- **핑 p95 11.7ms**: 평균 2.2ms, p50 0.68ms 에 비해 꼬리가 깁니다. 50건 중 몇 건이 튄 것이고 `increase` 로 본 뒤쪽 41건의 p95 는 1.47ms 라 튄 핑은 회차 첫 10초 안쪽(접속 직후)으로 보입니다. 같은 시각 서버 지표는 전송 대기 최대 3.67ms 외에 튄 것이 없습니다.
- **게임 장비 CPU 6.0%(05:10:17 표본)**: 이 표본은 회차 앞 1분을 덮고 프로세스 CPU 와 맞지 않습니다. 회차 대부분을 덮는 다음 표본은 3.1% 로 프로세스 1.8% 와 같은 자리입니다.
- **분석 절차에 대한 사실** (다음 회차 질의 손볼 곳):
  1. 게임 서버 지표에 `job`·`instance` 라벨이 없어 문서 질의의 `job=~"GameServer|LoginServer"` 로는 게임 서버가 빠집니다. `job=~"LoginServer|"` 로 읽었습니다.
  2. LoadGen HTTP 지표 라벨이 `api`(지연), `api`·`status`(상태), `api`·`result`(요청 수)입니다. 묶음 D, E 의 `task_name`·`label` 로는 비거나 뭉칩니다.
  3. 1분 회차에서는 새로 생긴 시계열의 `increase([W])` 가 크게 덜 셉니다. LoadGen 은 원시 누적 값, 서버 카운터는 `x - x offset 70s` 로 읽었습니다.
  4. 자빅스 네트워크 항목은 3분 간격이라 짧은 회차에서는 떼어 읽지 못합니다.

## 5. 못 읽은 것

- 운영체제 소켓 수: 자빅스에 항목이 없습니다. 게임 세션 10, Kestrel 활성 10, LoadGen active_users 10 이 대리 값입니다.
- 태스크 실패 건수·비율: `scenario_result_total` 에 `fail`·`timerover` 시계열이 생기지 않았습니다. 실패가 없어서 생기지 않은 것으로 보이지만 0 으로 적지 않고 비웁니다. 정본은 pglog.md 의 실패 유저 비율입니다.
- 틱 최대와 50ms 초과 틱 수: Prometheus 에 구간 값이 없습니다(누적 게이지는 쓰지 않음). 정본은 pglog.md(world.summary)입니다.
- 병렬 도수: world.summary 에서 옵니다.
- 장비 네트워크의 회차 1분 값: 3분 표본이라 섞인 값만 있습니다.
- 이전 회차와 견주지 않음(사용자 요청: 처음 테스트처럼).

## 6. 다시 확인하는 질의

데이터소스 uid `prometheus`. 전체 구간 END=`2026-12-10T05:11:10Z`, W=`60s`, `<W초>`=60. 안정 구간 SEND=`2026-12-10T05:11:10Z`, SW=`55s`, `<SW초>`=55. 모두 즉시 질의입니다.

라벨 확인

```promql
count by (__name__, job, instance) ({__name__=~"dotnet_process_cpu_count|dotnet_process_cpu_time_seconds_total|game_users|game_sessions|db_commands_total|kestrel_active_connections|http_server_request_duration_seconds_count|active_users|game_stage_duration_milliseconds_count"})
```

묶음 A (게임 vCPU 줄만 `job=""` 로 바꿈)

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

묶음 D, E, F 는 문서 본문 그대로 `[60s]` 로 불렀고, LoadGen 값이 덜 세여 아래 원시 값 질의로 다시 읽었습니다.

```promql
label_replace(sum by (label, task_name) (scenario_result_total{job="LoadGen"}), "m", "lg_result_raw", "", "")
or label_replace(histogram_quantile(0.5, sum by (le, api) (http_latency_milliseconds_bucket{job="LoadGen"})), "m", "http_p50", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, api) (http_latency_milliseconds_bucket{job="LoadGen"})), "m", "http_p95", "", "")
or label_replace(sum by (api) (http_latency_milliseconds_sum{job="LoadGen"}) / sum by (api) (http_latency_milliseconds_count{job="LoadGen"}), "m", "http_avg", "", "")
or label_replace(sum by (api) (http_latency_milliseconds_count{job="LoadGen"}), "m", "http_n", "", "")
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

서버 카운터 원시 차이

```promql
label_replace(sum by (app, op) (db_commands_total) - sum by (app, op) (db_commands_total offset 70s), "m", "db_cmds_delta70", "", "")
or label_replace(sum by (http_route, http_response_status_code) (http_server_request_duration_seconds_count{job="LoginServer"}) - sum by (http_route, http_response_status_code) (http_server_request_duration_seconds_count{job="LoginServer"} offset 60s), "m", "http_count_delta", "", "")
or label_replace((sum(db_worker_wait_milliseconds_sum) - sum(db_worker_wait_milliseconds_sum offset 60s)) / clamp_min(sum(db_worker_wait_milliseconds_count) - sum(db_worker_wait_milliseconds_count offset 60s), 1), "m", "db_worker_wait_avg", "", "")
or label_replace(sum by (packet) (game_packets_total) - (sum by (packet) (game_packets_total offset 70s) or sum by (packet) (game_packets_total) * 0), "m", "packets_delta70", "", "")
or label_replace(sum by (result) (game_path_requests_total) - sum by (result) (game_path_requests_total offset 70s), "m", "path_delta70", "", "")
or label_replace(sum(game_send_packets_total) - sum(game_send_packets_total offset 70s), "m", "send_packets_delta70", "", "")
```

```promql
label_replace(1000 * (sum by (http_route) (http_server_request_duration_seconds_sum{job="LoginServer"}) - sum by (http_route) (http_server_request_duration_seconds_sum{job="LoginServer"} offset 70s)) / clamp_min(sum by (http_route) (http_server_request_duration_seconds_count{job="LoginServer"}) - sum by (http_route) (http_server_request_duration_seconds_count{job="LoginServer"} offset 70s), 1), "m", "http_avg_ms_server", "", "")
or label_replace((sum by (app) (db_command_duration_milliseconds_sum) - sum by (app) (db_command_duration_milliseconds_sum offset 70s)) / clamp_min(sum by (app) (db_command_duration_milliseconds_count) - sum by (app) (db_command_duration_milliseconds_count offset 70s), 1), "m", "db_avg_delta", "", "")
```

안정 구간 정하기 (범위 질의)

```promql
sum(game_users)   # 05:09:10Z~05:13:10Z step 60, 그리고 05:09:50Z~05:11:40Z step 5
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
or label_replace(max_over_time(game_logic_queue[60s]), "m", "logic_queue_max", "", "")
or label_replace(max_over_time(game_send_queue_max[60s]), "m", "send_queue_max", "", "")
or label_replace(avg_over_time(game_send_wait_avg_milliseconds[60s]), "m", "send_wait_avg_ms", "", "")
or label_replace(max_over_time(game_send_wait_max_milliseconds[60s]), "m", "send_wait_max_ms", "", "")
or label_replace(sum(increase(game_send_dropped_total[60s])) or vector(0), "m", "send_dropped", "", "")
or label_replace(max_over_time(game_threadpool_pending[60s]), "m", "threadpool_pending_max", "", "")
or label_replace(avg_over_time(game_registry_objects{type=~"NPC|Player"}[60s]), "m", "objects_avg", "", "")
```

자빅스 (질의 11, `grafana_api_request` POST `/api/datasources/uid/ffzleqpzuyz28b/resources/zabbix-api`). 항목 id 는 `item.get` 으로 다시 확인해 문서 표와 같았습니다.

```json
{"method":"history.get","params":{"output":["itemid","clock","value"],"history":0,"itemids":["50781","50782","50762","50828","50877","50878","50973","50974","50954","51020","51069","51070","51140","51141"],"time_from":"1796879350","time_till":"1796879530","sortfield":"clock","sortorder":"ASC"}}
{"method":"history.get","params":{"output":["itemid","clock","value"],"history":3,"itemids":["50820","50823","50909","50912","51012","51015","51179","51182","51204","51207"],"time_from":"1796879200","time_till":"1796879700","sortfield":"clock","sortorder":"ASC"}}
```

회차 구간 epoch 은 1796879410(05:10:10Z)~1796879470(05:11:10Z)입니다. 구간 안 표본이 항목마다 하나뿐이라 앞뒤 1분(네트워크는 3분)씩 넓혀 덮는 표본을 함께 읽었습니다.
