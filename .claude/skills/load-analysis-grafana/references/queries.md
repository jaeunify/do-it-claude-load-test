# Grafana 질의 모음

데이터소스 uid 는 `prometheus` 입니다. `END` 는 구간 끝(UTC RFC3339), `W` 는 구간 길이(`10m`, `4m13s` 처럼)입니다. 즉시 질의(`queryType: instant`)는 `endTime=END`, 범위 질의는 `startTime`, `endTime`, `stepSeconds` 를 줍니다. 여러 값을 한 번에 받을 때는 `label_replace(..., "m", "이름", "", "")` 으로 이름표를 붙여 `or` 로 잇습니다.

지표 이름의 출처는 코드입니다. 빈 결과가 나오면 코드가 바뀐 것부터 의심합니다.

> `LoadGenTestServer/GameServer/Core/GameMetrics.cs`, `LoadGenTestServer/ServerShare/Db/DbMetrics.cs`, `LoadGen/Source/Core/Telemetry/MetricCollector.cs`

## 0. 한 번에 부르는 묶음 (먼저 이것부터)

아래 1에서 10절의 질의를 하나씩 부르면 회차마다 30번 남짓입니다. `label_replace(식, "m", "이름", "", "")` 로 이름표를 붙여 `or` 로 이으면 **여덟 번**으로 끝납니다(2026-09-23 #31 에서 그렇게 했습니다). 즉시 질의는 `endTime=END`, `queryType=instant` 이고 본문의 `[W]` 와 `<W초>` 만 회차 값으로 바꿉니다. 묶음 G 는 안정 구간(`SEND`, `[SW]`, `<SW초>`)으로 한 번 더 부릅니다. 결과는 `m` 라벨로 가르고 `job`, `app`, `op`, `stage`, `task_name`, `label`, `http_route` 라벨이 그대로 붙어 옵니다.

**빈 결과가 나오면** 묶음 전체가 비니 그 묶음의 식을 1에서 10절의 낱개로 되돌려 어느 지표가 비었는지 찾습니다. 지표 이름이 바뀐 것이 보통입니다.

**A. 회차 조건과 소켓** (묶음 1, 2, 7, 8)

```promql
label_replace(count(count by (instance) (active_users{job="LoadGen"})), "m", "agents", "", "")
or label_replace(sum(max_over_time(active_users{job="LoadGen"}[W])), "m", "lg_users_max", "", "")
or label_replace(avg_over_time(game_users[W]), "m", "users_avg", "", "")
or label_replace(max_over_time(game_users[W]), "m", "users_max", "", "")
or label_replace(max by (job) (dotnet_process_cpu_count{job=~"GameServer|LoginServer"}), "m", "vcpu", "", "")
or label_replace(max_over_time(game_sessions[W]), "m", "sessions_max", "", "")
or label_replace(max(max_over_time(kestrel_active_connections{job="LoginServer"}[W])), "m", "kestrel_active_max", "", "")
or label_replace(max(max_over_time(kestrel_queued_connections{job="LoginServer"}[W])), "m", "kestrel_queued_max", "", "")
```

**B. CPU, 메모리, GC, 예외, 잠금, 스레드풀** (묶음 3, 4, 8)

```promql
label_replace(sum by (job) (increase(dotnet_process_cpu_time_seconds_total{job=~"GameServer|LoginServer"}[W])) / <W초>, "m", "cpu_cores", "", "")
or label_replace(max by (job) (max_over_time(dotnet_process_memory_working_set_bytes{job=~"GameServer|LoginServer"}[W])) / 1048576, "m", "ws_mb", "", "")
or label_replace(sum by (job) (increase(dotnet_gc_pause_time_seconds_total{job=~"GameServer|LoginServer"}[W])) * 1000, "m", "gc_pause_ms", "", "")
or label_replace(sum by (job) (increase(dotnet_gc_collections_total{job=~"GameServer|LoginServer"}[W])), "m", "gc_count", "", "")
or label_replace(sum by (job) (increase(dotnet_exceptions_total{job=~"GameServer|LoginServer"}[W])), "m", "exceptions", "", "")
or label_replace(sum by (job) (increase(dotnet_monitor_lock_contentions_total{job=~"GameServer|LoginServer"}[W])), "m", "lock_contentions", "", "")
or label_replace(max by (job) (max_over_time(dotnet_thread_pool_queue_length_total{job=~"GameServer|LoginServer"}[W])), "m", "tp_queue_max", "", "")
or label_replace(max by (job) (max_over_time(dotnet_thread_pool_thread_count_total{job=~"GameServer|LoginServer"}[W])), "m", "tp_threads_max", "", "")
```

**C. DB** (묶음 10)

```promql
label_replace(sum by (app, op) (increase(db_commands_total[W])), "m", "db_cmds", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, app) (increase(db_command_duration_milliseconds_bucket[W]))), "m", "db_p95", "", "")
or label_replace(sum by (app) (increase(db_command_duration_milliseconds_sum[W])) / clamp_min(sum by (app) (increase(db_command_duration_milliseconds_count[W])), 1), "m", "db_avg", "", "")
or label_replace(histogram_quantile(0.95, sum by (le) (increase(db_worker_wait_milliseconds_bucket[W]))), "m", "db_worker_wait_p95", "", "")
or label_replace(max(max_over_time(db_worker_queue[W])), "m", "db_worker_queue_max", "", "")
or label_replace(sum(increase(db_worker_rejected_total[W])) or vector(0), "m", "db_rejected", "", "")
or label_replace(sum(increase(db_command_errors_total[W])) or vector(0), "m", "db_errors", "", "")
```

**D. 로그인 HTTP, LoadGen 결과와 상태** (묶음 12)

```promql
label_replace(sum by (http_route, http_response_status_code) (increase(http_server_request_duration_seconds_count{job="LoginServer"}[W])), "m", "http_count", "", "")
or label_replace(1000 * histogram_quantile(0.95, sum by (le, http_route) (increase(http_server_request_duration_seconds_bucket{job="LoginServer"}[W]))), "m", "http_p95_ms", "", "")
or label_replace(sum by (label, task_name) (increase(scenario_result_total{job="LoadGen"}[W])), "m", "lg_result", "", "")
or label_replace(sum by (label) (increase(http_status_total{job="LoadGen"}[W])), "m", "lg_http_status", "", "")
```

**E. LoadGen HTTP 왕복과 TCP 핑** (8.1)

```promql
label_replace(histogram_quantile(0.5, sum by (le, task_name) (increase(http_latency_milliseconds_bucket{job="LoadGen"}[W]))), "m", "http_p50", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, task_name) (increase(http_latency_milliseconds_bucket{job="LoadGen"}[W]))), "m", "http_p95", "", "")
or label_replace(sum by (task_name) (increase(http_latency_milliseconds_sum{job="LoadGen"}[W])) / clamp_min(sum by (task_name) (increase(http_latency_milliseconds_count{job="LoadGen"}[W])), 1), "m", "http_avg", "", "")
or label_replace(sum by (task_name) (increase(http_latency_milliseconds_count{job="LoadGen"}[W])), "m", "http_n", "", "")
or label_replace(histogram_quantile(0.5, sum by (le) (increase(ping_rtt_milliseconds_bucket{job="LoadGen"}[W]))), "m", "ping_p50", "", "")
or label_replace(histogram_quantile(0.95, sum by (le) (increase(ping_rtt_milliseconds_bucket{job="LoadGen"}[W]))), "m", "ping_p95", "", "")
or label_replace(sum(increase(ping_rtt_milliseconds_sum{job="LoadGen"}[W])) / clamp_min(sum(increase(ping_rtt_milliseconds_count{job="LoadGen"}[W])), 1), "m", "ping_avg", "", "")
or label_replace(sum(increase(ping_rtt_milliseconds_count{job="LoadGen"}[W])), "m", "ping_n", "", "")
```

핑 줄 넷이 비면 옛 LoadGen 빌드이니 "미측정(옛 빌드)" 입니다. 다른 줄은 그대로 살아 있습니다.

**F. LoadGen 태스크 시간** (8.1)

```promql
label_replace(sum by (task_name) (increase(task_elapsed_milliseconds_sum{job="LoadGen"}[W])) / clamp_min(sum by (task_name) (increase(task_elapsed_milliseconds_count{job="LoadGen"}[W])), 1), "m", "task_avg", "", "")
or label_replace(histogram_quantile(0.5, sum by (le, task_name) (increase(task_elapsed_milliseconds_bucket{job="LoadGen"}[W]))), "m", "task_p50", "", "")
or label_replace(histogram_quantile(0.95, sum by (le, task_name) (increase(task_elapsed_milliseconds_bucket{job="LoadGen"}[W]))), "m", "task_p95", "", "")
or label_replace(sum by (task_name) (increase(task_elapsed_milliseconds_count{job="LoadGen"}[W])), "m", "task_n", "", "")
```

**G. 단계, 틱, CPU, 유저 (안정 구간으로 부릅니다. `END`, `[W]`, `<W초>` 를 안정 구간 값으로)** (묶음 3, 5, 6)

```promql
label_replace(sum by (stage) (increase(game_stage_duration_milliseconds_sum[W])) / clamp_min(sum by (stage) (increase(game_stage_duration_milliseconds_count[W])), 1), "m", "stage_avg", "", "")
or label_replace(sum(increase(game_stage_duration_milliseconds_sum[W])) / clamp_min(sum(increase(game_stage_duration_milliseconds_count{stage="2_think"}[W])), 1), "m", "tick_avg", "", "")
or label_replace(sum by (job) (increase(dotnet_process_cpu_time_seconds_total{job=~"GameServer|LoginServer"}[W])) / <W초>, "m", "cpu_cores_steady", "", "")
or label_replace(avg_over_time(game_users[W]), "m", "users_avg_steady", "", "")
```

**H. 5분 단위 틱 (범위 질의. 길이 20분 이상인 회차)** (묶음 5)

```promql
sum(rate(game_stage_duration_milliseconds_sum[5m])) / clamp_min(sum(rate(game_stage_duration_milliseconds_count{stage="2_think"}[5m])), 0.001)
```

`startTime` 은 안정 구간 시작 + 5분, `endTime` 은 안정 구간 끝, `stepSeconds` 300 입니다. 값이 한 방향으로 오르면 로그 스킬의 질의 12 와 나란히 놓고 "추세 의심" 으로 적습니다.

### MCP 가 안 붙을 때

Prometheus HTTP API 에 같은 본문을 직접 보냅니다. `query` 는 URL 인코딩합니다.

```bash
curl -s -G "http://34.64.249.68:9090/api/v1/query" --data-urlencode "query=<묶음 본문>" --data-urlencode "time=2026-09-23T09:12:52Z"
curl -s -G "http://34.64.249.68:9090/api/v1/query_range" --data-urlencode "query=<H 본문>" --data-urlencode "start=2026-09-23T08:48:14Z" --data-urlencode "end=2026-09-23T09:12:49Z" --data-urlencode "step=300"
```

## 라벨

| 라벨 | 값 |
|---|---|
| `job` | `GameServer`, `LoginServer`, `LoadGen`, `LoadGenHubAgent`, `LoadGenHubController` |
| `instance` (서버) | `load-skybarley-game-g01`, `load-skybarley-login-g01` (2026-09-23 배포부터 고정) |
| `instance` (LoadGen) | 에이전트 프로세스마다 GUID. 고정되지 않습니다 |
| `app` (DB 지표) | `GameServer`, `LoginServer` |
| `op` (DB 지표) | `select`, `insert`, `update`, `delete`, `batch`. 2026-09-28 빌드부터 명령 안의 쓰기 문장을 전부 봅니다. 한 종류면 그 이름, INSERT 와 UPDATE 가 섞인 SaveChanges 는 `batch` 입니다. 그 전 빌드는 첫 문장만 봐서 전리품 INSERT 가 `update` 로 세어졌습니다(#32) |
| `stage` | `1_spawn`, `2_think`, `3_act`, `4_receive`, `5_move`, `7_commit`, `8_enter`, `8_attack`, `8_sync` (6단계는 아직 없습니다) |
| `type` (`game_registry_objects`) | `NPC`, `Player`, `User`, `FieldCell`, `Zone` |
| `label` (LoadGen) | `scenario_result_total` 은 `succ`, `fail`, `timerover`. `http_status_total` 은 상태 코드. `active_users` 는 `running` |
| `task_name` (LoadGen) | 시나리오 단계 이름. `SignIn`, `ConnectGame`, `SelectCharacter`, `EnterField`, `MoveNear`, `MoveFar`, `ApproachNpc`, `LeaveField`, `SignOut` |

## 1. 회차 조건과 에이전트 (묶음 1, 12)

```promql
count(count by (instance) (active_users{job="LoadGen"}))          # 에이전트 수
sum(max_over_time(active_users{job="LoadGen"}[W]))                # LoadGen 이 본 동시 유저 최대 (에이전트 합)
avg_over_time(game_users[W])                                      # 서버가 본 유저 평균
max_over_time(game_users[W])                                      # 서버가 본 유저 최대
```

범위 질의로 유저 흐름을 봅니다. 안정 구간을 정하는 데 씁니다.

```promql
sum(game_users)        # startTime=구간 시작-1m, endTime=구간 끝+2m, stepSeconds=60
```

## 2. 서버 스펙 (묶음 2)

```promql
max by (job) (dotnet_process_cpu_count{job=~"GameServer|LoginServer"})   # vCPU 수
```

병렬 도수는 Prometheus 에 없습니다. `world.summary` 의 `parallelDegree`(로그 스킬)에서 옵니다. 장비 메모리와 디스크는 장비 시트입니다.

## 3. CPU 와 메모리 (묶음 3, 4)

```promql
sum by (job) (increase(dotnet_process_cpu_time_seconds_total{job=~"GameServer|LoginServer"}[W])) / <W초>   # 사용 코어 수
max by (job) (max_over_time(dotnet_process_memory_working_set_bytes{job=~"GameServer|LoginServer"}[W])) / 1048576   # 작업 집합 최대 MB
sum by (job) (increase(dotnet_gc_pause_time_seconds_total{job=~"GameServer|LoginServer"}[W])) * 1000       # GC 멈춤 합 ms
sum by (job) (increase(dotnet_gc_collections_total{job=~"GameServer|LoginServer"}[W]))                     # GC 횟수 (세대 라벨이 없어 합)
sum by (job) (increase(dotnet_exceptions_total{job=~"GameServer|LoginServer"}[W]))                         # 예외 수
sum by (job) (increase(dotnet_monitor_lock_contentions_total{job=~"GameServer|LoginServer"}[W]))           # 잠금 경합 수
max by (job) (max_over_time(dotnet_thread_pool_queue_length_total{job=~"GameServer|LoginServer"}[W]))      # 스레드풀 대기 최대
max by (job) (max_over_time(dotnet_thread_pool_thread_count_total{job=~"GameServer|LoginServer"}[W]))      # 스레드풀 스레드 최대
```

`<W초>` 는 구간 길이를 초로 쓴 숫자입니다(10분이면 600).

## 4. 틱과 단계 (묶음 5, 6)

**틱 게이지 셋은 쓰지 않습니다.** 단계 히스토그램으로 잽니다. 틱 평균은 단계 합을 틱 수(2단계의 count)로 나눈 것입니다.

```promql
sum by (stage) (increase(game_stage_duration_milliseconds_sum[W])) / clamp_min(sum by (stage) (increase(game_stage_duration_milliseconds_count[W])), 1)   # 단계별 평균 ms
sum(increase(game_stage_duration_milliseconds_sum[W])) / clamp_min(sum(increase(game_stage_duration_milliseconds_count{stage="2_think"}[W])), 1)          # 틱 평균 ms
```

범위 질의로 틱 흐름을 봅니다.

```promql
sum(rate(game_stage_duration_milliseconds_sum[1m])) / clamp_min(sum(rate(game_stage_duration_milliseconds_count{stage="2_think"}[1m])), 0.001)   # stepSeconds=60
```

단계 p95(`histogram_quantile(0.95, sum by (le, stage) (increase(game_stage_duration_milliseconds_bucket[W])))`)는 버킷이 5ms 라 5ms 아래에서 전부 4.75ms 로 나옵니다. 적지 않습니다. 틱 최대와 예산 초과 수는 `world.summary`(로그 스킬)에서 옵니다.

## 5. 객체와 소켓 (묶음 7, 8)

```promql
avg_over_time(game_registry_objects{type=~"NPC|Player"}[W])   # 몬스터, 플레이어 평균
max_over_time(game_sessions[W])                                # TCP 세션 최대
max(max_over_time(kestrel_active_connections{job="LoginServer"}[W]))   # 로그인 서버 활성 연결 최대
max(max_over_time(kestrel_queued_connections{job="LoginServer"}[W]))   # 대기 연결 최대 (0 이어야 합니다)
```

동기화 패킷·객체 수와 셀 넘김(묶음 9)은 Prometheus 에 없고 `world.summary` 에서 옵니다.

## 6. DB (묶음 10)

```promql
sum by (app, op) (increase(db_commands_total[W]))                                                             # 명령 수
histogram_quantile(0.95, sum by (le, app) (increase(db_command_duration_milliseconds_bucket[W])))             # 명령 p95 ms
sum by (app) (increase(db_command_duration_milliseconds_sum[W])) / clamp_min(sum by (app) (increase(db_command_duration_milliseconds_count[W])), 1)   # 명령 평균 ms
histogram_quantile(0.95, sum by (le) (increase(db_worker_wait_milliseconds_bucket[W])))                       # 게임 서버 DB 워커 큐 대기 p95 ms
max(max_over_time(db_worker_queue[W]))                                                                        # 워커 큐 길이 최대
sum(increase(db_worker_rejected_total[W])) or vector(0)                                                       # 큐 가득 거부
sum(increase(db_command_errors_total[W])) or vector(0)                                                        # 명령 실패
```

느린 문장(묶음 11)은 MySQL 스킬의 몫입니다.

## 7. 로그인 서버 HTTP (묶음 12)

```promql
sum by (http_route, http_response_status_code) (increase(http_server_request_duration_seconds_count{job="LoginServer"}[W]))   # 경로·상태별 요청 수
1000 * histogram_quantile(0.95, sum by (le, http_route) (increase(http_server_request_duration_seconds_bucket{job="LoginServer"}[W])))   # 경로별 p95 ms
```

## 8. LoadGen 결과 (묶음 12)

```promql
sum by (label, task_name) (increase(scenario_result_total{job="LoadGen"}[W]))        # 태스크별 성공·실패·시간초과
histogram_quantile(0.95, sum by (le, task_name) (increase(task_elapsed_milliseconds_bucket{job="LoadGen"}[W])))   # 태스크 시간 p95 ms (10000 은 제한 시간 상한)
sum by (label) (increase(http_status_total{job="LoadGen"}[W]))                       # LoadGen 이 받은 HTTP 상태
```

실패율은 `fail` 의 합을 `SignIn` 성공 수(회차에 들어온 유저 수)로 나눕니다. `fail` 과 `timerover` 는 같은 실패를 두 번 세는 것이니 더하지 않습니다. 이 값은 건수 비율이라 순환 시나리오에서는 한 유저가 여러 번 세여 부풉니다. 실패 유저 수와 20% 판정의 정본은 로그 스킬의 실패 유저 비율(`scenario.end`)입니다(2026-10-15 사용자 결정).

## 8.1 LoadGen 응답 시간 (항상 냅니다)

LoadGen 이 클라이언트 쪽에서 잰 왕복 시간입니다. 보고서 3.2 표의 출처이고 회차마다 반드시 채웁니다.

```promql
# HTTP API 별 왕복 (task_name 이 api 경로)
histogram_quantile(0.5,  sum by (le, task_name) (increase(http_latency_milliseconds_bucket{job="LoadGen"}[W])))
histogram_quantile(0.95, sum by (le, task_name) (increase(http_latency_milliseconds_bucket{job="LoadGen"}[W])))
sum by (task_name) (increase(http_latency_milliseconds_sum{job="LoadGen"}[W])) / clamp_min(sum by (task_name) (increase(http_latency_milliseconds_count{job="LoadGen"}[W])), 1)
sum by (task_name) (increase(http_latency_milliseconds_count{job="LoadGen"}[W]))

# TCP 핑 왕복 (2026-09-23 저녁 LoadGen 빌드부터. 시계열이 없으면 "미측정(옛 빌드)")
histogram_quantile(0.5,  sum by (le) (increase(ping_rtt_milliseconds_bucket{job="LoadGen"}[W])))
histogram_quantile(0.95, sum by (le) (increase(ping_rtt_milliseconds_bucket{job="LoadGen"}[W])))
sum(increase(ping_rtt_milliseconds_sum{job="LoadGen"}[W])) / clamp_min(sum(increase(ping_rtt_milliseconds_count{job="LoadGen"}[W])), 1)

# 태스크별 소요. 버킷 상한이 10,000 이라 p50·p95 가 10,000 이면 상한입니다. 평균(sum/count)은 정확합니다
sum by (task_name) (increase(task_elapsed_milliseconds_sum{job="LoadGen"}[W])) / clamp_min(sum by (task_name) (increase(task_elapsed_milliseconds_count{job="LoadGen"}[W])), 1)
histogram_quantile(0.5,  sum by (le, task_name) (increase(task_elapsed_milliseconds_bucket{job="LoadGen"}[W])))
sum by (task_name) (increase(task_elapsed_milliseconds_count{job="LoadGen"}[W]))
```

HTTP 는 서버 쪽 `http_server_request_duration_seconds` p95(7절)와 나란히 둡니다. 둘의 차이가 네트워크와 Kestrel 대기입니다. MoveNear·MoveFar 는 이동 셋을 기다리는 태스크라 평균이 50초 안팎이고 그것이 정상입니다.

## 9. 패킷과 길찾기와 전투 (내려갈 때)

```promql
topk(8, sum by (packet) (increase(game_packets_total[W])))                          # 패킷 종류별 수
sum by (result) (increase(game_path_requests_total[W]))                              # 길찾기 결과별 수
sum by (result) (increase(game_path_duration_milliseconds_sum[W])) / clamp_min(sum by (result) (increase(game_path_duration_milliseconds_count[W])), 1)   # 길찾기 평균 ms
sum by (type) (increase(game_attack_hits_total[W])) or vector(0)                     # 명중 수
sum by (type) (increase(game_deaths_total[W])) or vector(0)                          # 사망 수
```

## 11. 장비 자원 (자빅스, 2026-09-28 부터)

부하 Grafana 의 자빅스 데이터소스(uid `ffzleqpzuyz28b`, 이름 `alexanderzobnin-zabbix-datasource-1`)가 다섯 장비의 OS 지표를 줍니다. uid `zabbix` 는 계정 오류라 쓰지 않습니다. 대시보드는 「자빅스 · 장비 자원」(uid `servers-zabbix`)입니다. 회차 값은 `grafana_api_request` 로 자빅스 API 에 직접 묻습니다. 시각은 UTC epoch 초이고 `body` 는 문자열입니다.

| 호스트 | hostid | CPU 사용률 | 메모리 사용률 | 수신 bps | 송신 bps | 부하 평균 1분 | 디스크 쓰기 대기 |
|---|---|---|---|---|---|---|---|
| load-skybarley-game-g01 | 10683 | 50781 | 50782 | 50820 | 50823 | 50762 | 50828 |
| load-skybarley-login-g01 | 10684 | 50877 | 50878 | 50909 | 50912 | 50858 | 50917 |
| load-skybarley-gamedb-g01 | 10685 | 50973 | 50974 | 51012 | 51015 | 50954 | 51020 |
| load-gen-agent-g01 | 10686 | 51069 | 51070 | 51179 | 51182 | 51050 | 51187 |
| load-gen-agent-g02 | 10687 | 51140 | 51141 | 51204 | 51207 | 51121 | 51212 |

항목 id 가 바뀌었으면(템플릿 재적용) 셋째 본문으로 다시 뽑습니다. 자빅스 표본은 1분이라 10분 회차에 10개입니다.

```json
// 퍼센트·부하·대기 시간 (실수형, history 0)
{ "method": "POST", "endpoint": "/api/datasources/uid/ffzleqpzuyz28b/resources/zabbix-api", "body": "{\"method\":\"history.get\",\"params\":{\"output\":\"extend\",\"history\":0,\"itemids\":[\"50781\",\"50782\",\"50762\",\"50828\",\"50877\",\"50878\",\"50973\",\"50974\",\"50954\",\"51020\",\"51069\",\"51070\",\"51140\",\"51141\"],\"time_from\":\"<START>\",\"time_till\":\"<END>\",\"sortfield\":\"clock\",\"sortorder\":\"ASC\"}}" }

// 네트워크 bps (정수형, history 3. 0 으로 물으면 빈 결과가 옵니다)
{ "method": "POST", "endpoint": "/api/datasources/uid/ffzleqpzuyz28b/resources/zabbix-api", "body": "{\"method\":\"history.get\",\"params\":{\"output\":\"extend\",\"history\":3,\"itemids\":[\"50820\",\"50823\",\"50909\",\"50912\",\"51012\",\"51015\",\"51179\",\"51182\",\"51204\",\"51207\"],\"time_from\":\"<START>\",\"time_till\":\"<END>\",\"sortfield\":\"clock\",\"sortorder\":\"ASC\"}}" }

// 항목 id 다시 뽑기
{ "method": "POST", "endpoint": "/api/datasources/uid/ffzleqpzuyz28b/resources/zabbix-api", "body": "{\"method\":\"item.get\",\"params\":{\"output\":[\"itemid\",\"hostid\",\"key_\",\"name\"],\"hostids\":[\"10683\",\"10684\",\"10685\",\"10686\",\"10687\"],\"filter\":{\"key_\":[\"system.cpu.util\",\"vm.memory.util\",\"net.if.in[\\\"eth0\\\"]\",\"net.if.out[\\\"eth0\\\"]\",\"system.cpu.load[all,avg1]\",\"vfs.dev.write.await[sda]\"]}}}" }
```

결과의 `value` 를 `itemid` 로 묶어 평균과 최대를 냅니다. 결과 파일 머리에는 호스트마다 `host_cpu_<game|login|db|agent1|agent2>_pct`(평균), `host_mem_*_pct`(최대), `host_net_out_*_mbps` 와 `host_net_in_*_mbps`(평균), DB 는 `host_disk_wait_db_ms`(최대)를 둡니다. 2026-09-28 #33(유저 200명 전투) 값은 게임 CPU 8.0%(최대 11.6), DB 2.2%, 에이전트 8.6%·7.3%, 게임 송신 1.9Mbps, 에이전트 수신 0.9Mbps, DB 쓰기 대기 최대 5.0ms, 게임 장비 쓰기 대기 최대 33ms 였습니다.

**운영체제 소켓 수는 자빅스에 항목이 없습니다.** `net.tcp.socket.count[,,,,established]` 를 인프라팀에 요청하기 전까지는 게임 세션(`game_sessions`), 로그인 Kestrel 연결, 에이전트 `active_users` 가 대리 값이고 대시보드의 「소켓」 줄이 그것입니다.

MCP 가 안 붙으면 같은 본문을 `http://34.64.249.68:5010/mcp` 에 JSON-RPC `tools/call`(`grafana_api_request`)로 보냅니다. Grafana 3000 은 익명 조회가 막혀 있어 직접 부르지 못합니다.

## 12. 서버 안의 줄 넷 (2026-09-29 빌드부터)

로직 스레드, 전송 스레드, DB 워커, 스레드풀 앞에 선 수와 전송 큐의 대기 시간입니다. 대시보드는 GameServer 의 「큐 — 서버 안에서 줄을 서는 곳 넷」 절입니다. 전송 큐 대기는 `world.summary` 의 `sendWorker` 와 같은 값이라 로그 스킬(질의 7.2)이 정본이고 여기는 대조입니다.

```promql
label_replace(max_over_time(game_logic_queue[W]), "m", "logic_queue_max", "", "")
or label_replace(max_over_time(game_send_queue_max[W]), "m", "send_queue_max", "", "")
or label_replace(avg_over_time(game_send_wait_avg_milliseconds[W]), "m", "send_wait_avg_ms", "", "")
or label_replace(max_over_time(game_send_wait_max_milliseconds[W]), "m", "send_wait_max_ms", "", "")
or label_replace(sum(increase(game_send_packets_total[W])), "m", "send_packets", "", "")
or label_replace(sum(increase(game_send_dropped_total[W])) or vector(0), "m", "send_dropped", "", "")
or label_replace(max_over_time(game_threadpool_pending[W]), "m", "threadpool_pending_max", "", "")
```

결과 머리에는 `send_queue_max`, `send_wait_avg_ms`, `send_wait_max_ms`, `logic_queue_max` 를 둡니다. 전송 스레드가 꺼진 빌드(`send.dedicatedThread` false)에서는 전송 줄 값이 전부 0 이고 스레드풀 대기(묶음 B)를 봅니다.

## 10. 시각을 나란히 볼 때 (범위 질의, stepSeconds=30 또는 60)

```promql
max(dotnet_thread_pool_queue_length_total{job="GameServer"})
histogram_quantile(0.95, sum by (le) (rate(db_worker_wait_milliseconds_bucket[2m])))
sum(rate(scenario_result_total{job="LoadGen", label="fail"}[1m]))
sum(rate(dotnet_process_cpu_time_seconds_total{job="GameServer"}[1m]))
```

실패가 몰린 시각과 서버 지표가 튄 시각이 겹치는지 봅니다. 겹치면 "같은 시각" 이라고만 적고 원인은 로그 스킬로 넘깁니다.
