# 하늘보리 부하 테스트 환경 파일

LoadGen 설계도(Confluence 617547196)가 "결과물을 두는 곳"으로 정한 환경 파일입니다. 다음 세션은 이 파일과 `plan.md` 만 읽고 이어 갑니다. 비밀 값은 적지 않습니다.

## 역할별 도구

| 역할 | 쓰는 것 |
|---|---|
| 대상 서버 | 게임 load-skybarley-game-g01(10.178.15.210:32451, TCP), 로그인 load-skybarley-login-g01(10.178.15.201:5092, HTTP), DB load-skybarley-gamedb-g01(10.178.15.211:10315, std_game) |
| 봇 | `skybarley/bot-src`(C# .NET 10), 배포본은 SVN `skybarley/bot`(r99~) |
| 구동기 | LoadGenHub(mcphub-load 의 load 허브), 에이전트 load-gen-agent-g01(10.178.15.202), g02(10.178.15.199). 2 vCPU, 3.6GB, dotnet 없음 |
| 지표 | Prometheus `http://10.178.15.198:9090`(OTLP 수신), Grafana 데이터소스 `prometheus` |
| 로그 | Vector `http://10.178.15.198:8686`(경로 `/server`, `/loadgen`) → PostgreSQL std_log 의 server_log, loadgen_log |
| 장비 측정 | Zabbix(Grafana 데이터소스), `host-remote.sh` |
| 회차 기록 | LoadGenalyzer mcphub-load 프로젝트 `skybarley`, 이 저장소 `skybarley/runs/` |

## 기준값

| 항목 | 값 | 출처 |
|---|---|---|
| 기준 시간 | 로직 틱 50ms | 스킬 최우선 목표 |
| 목표 동시 접속자 | 1,000명 | 사용자, 2026-12-10 |
| 봇 실패율 합격선 | 20% | 관측 계약 4장 |

## 부하 봇

- **길**: 새로 만들기(설계도 2.1 0.4, 12장). 사용자가 2026-12-10 카드에서 "부하 봇 없음", "컨플루언스 지침대로 새로", "C# .NET 새 코드"를 고름.
- **12장 기본값 그대로**(사용자 동의 2026-12-10): 갱신 200ms, 장비당 초당 10명 램프업, 끝난 자리는 새 유저로 채움, 재접속 없음, 단계마다 시간 초과, 계정은 접두어+장비 끝 세 글자+번호(`sbg01_12`).
- **첫 행동**: 무작위 이동(사용자 고름). 시나리오 `scenario_move.json`: Login → GameLogin → Character → FieldEnter → Move(반복), 핑 10초.
- **스레드 규칙(2.5)**: 유저 워커 CPU×2 개에 유저 번호로 고정, 워커 큐는 잠금 없는 큐와 워커 전용 예약 힙, 받기는 IO 에서 자르기·풀기·역직렬화까지만 하고 워커로 넘김, 응답 콜백도 워커에서, 응답은 종류별 대기열로 보낸 순서대로 짝짓고 단계가 끝나면 지움, 연결마다 송신 대기열 하나, 램프업과 집계는 `ProcessTimer` 워커 하나.
- **10장 결함 중 옮기지 않은 것**: 단계 예외로 유저가 멈춤, `duration_min` 뒤 걷기 멈춤, IO 스레드 콜백, 같은 종류 응답 덮어쓰기, 송신 객체 재사용, 유저마다 HttpClient, `timeoutMs` 0, 모르는 단계 이름을 경고만 하고 진행.
- **남은 것**: 계정이 회차를 넘어 이어짐(설계도와 같음). 허브가 SIGTERM 없이 끝내 `app.stop` 이 남지 않음(#217 C9).

## 게임 프로토콜 (설계도 7.2 의 답)

| 질문 | 하늘보리 | 근거(서버 코드) |
|---|---|---|
| 로그인 | `POST /api/Login {userName}` → `{result, userId, sessionKey}`. 처음 보는 이름이면 계정을 만듦, 비밀번호 없음. JSON 은 camelCase, 열거형은 숫자 | `LoginServer/Controllers/LoginController.cs:28-46` |
| 게임 서버 주소 | `POST /api/World/list` → `{worldIds}`, `POST /api/World/select {userId, sessionKey, worldId}` → `{serverHost, serverPort}`. 사설 IP 에서 오면 InternalHost | `WorldController.cs:33-73`, `GameServerRegistry.cs:51-87` |
| 토큰 | GUID 문자열, 5분, 한 번만 씀 | `TokenRepository.cs:17,22-42` |
| 패킷 정의 | `ServerShare/_proto/packet.proto`(protobuf-net 3.4.21). 봇은 사본을 `bot-src/proto` 에 둠 | `ServerShare.csproj` |
| 헤더 | 5바이트 LE: 전체 크기 ushort(헤더 포함), 번호 ushort, 종류 byte. 최대 32,768 | `ServerShare/Models/PacketHeader.cs` |
| 압축 | 서버→봇만. 1 = raw Deflate(512바이트 이상), 2 = zstd magicless + 사전 `sync-zstd-v1.dict`(동기화). 봇은 종류 0 으로 보냄 | `PacketProcessor.cs`, `GameServer/Core/SyncCompression.cs` |
| 번호 짝 | 클래스 이름 CS→Cs, SC→Sc 로 `PacketProtocol` 에서 찾음 | `PacketRegistry.cs:38-75` |
| TCP 로그인 | `CSLoginRequest{user_id, session_key=UTF-8 바이트}` → `SCLoginResponse{error_code}` | `PacketHandler.cs:288-347` |
| 캐릭터 | 목록 → 없으면 생성(이름 2~16자, 월드 안 유일) → 선택 | `PacketHandler_Character.cs` |
| 입장 | `CSFieldEnterRequest`(존·위치 무시) → `SCFieldEnterResponse.player` 가 내 객체. 응답은 다음 틱에 옴 | `PacketHandler_Field.cs`, `Field.cs:286-295` |
| 이동 | `CSMoveRequest{target}`, 서버가 길을 찾아 옮김. 맵 0~1000, 플레이어 초당 3. 걸을 수 없는 목적지는 153 | `PacketHandler_Field.cs:178-200`, `ServerConst.cs` |
| 서버가 먼저 보내는 것 | 13 입장 알림, 16 퇴장 알림, 30 동기화, 42 공격, 70 처치 보상, 71 타겟 놓침 | `FieldNotifier.cs`, `SyncSender.cs` |
| 연결 유지 | 핑 `CSPingRequest{sequence}`. 서버에 유휴 끊기와 로그인 10초 제한은 사실상 없음(`UserManager.Update` 를 부르지 않음) | `UserManager.cs:209-242` |
| 같은 이름 재로그인 | 옛 세션을 끊고 새 세션이 이김 | `UserManager.cs:95-134` |

## 관측 계약 짝 표 (2026-12-10 확인)

봇은 계약의 "우리 이름"을 그대로 씁니다. 다른 점만 적습니다.

| 항목 | 팀 이름 | 비고 |
|---|---|---|
| 지표 라벨 | `job=LoadGen`, `instance=<장비 이름>` | OTLP service.name / service.instance.id |
| 동시 유저 | `active_users{label="running"}` | |
| 행동의 성공 | `game.move {result, elapsedMs, startDist, endDist}`, 지표 `game_moves_total{result}` | 계약의 `game.kill` 자리 |
| 입장 | `game.field_enter {objectId, x, y, nearby}` | 계약 밖 추가 |
| HTTP | `http_requests_total{api,result}`, `http_status_total{api,status}`, `http_latency_milliseconds` | |
| 빠진 것 | `loadgen_host_cpu_seconds_total`(권장) | Zabbix 장비 CPU 로 대신 |

## 서버 지표의 라벨

게임 서버 지표(`game_*`, `db_*`)에는 `job`, `instance` 라벨이 없습니다. 로그인 서버 지표에는 `job="LoginServer"` 가 있습니다(2026-12-10 #217 에서 확인). LoadGenalyzer 의 서버 지표 질의는 라벨로 거르지 않습니다.
