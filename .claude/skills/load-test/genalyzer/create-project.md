# 프로젝트 생성

**맡는 일**: LoadGenalyzer에 새 프로젝트를 만듭니다. "프로젝트 만들어 줘", "새 게임 부하 테스트 준비", "하늘보리 8차 프로젝트 추가" 같은 요청에 씁니다. 키와 이름을 정하고, 다른 프로젝트의 수집 지표를 복사하고, 사람이 채울 연결을 알려 주는 순서입니다.

> 아래의 도구 이름은 LoadGenalyzer MCP의 것입니다. 이 PC에서는 `load_loadgenalyzer` 서버(또는 MCP Hub의 `load/loadgenalyzer`)의 같은 이름 도구를 씁니다.

프로젝트는 회차, 수집 지표, 색 기준, 연결(Prometheus, Grafana, LoadGenHub)을 따로 갖는 단위입니다. 만드는 도구는 `save_project` 하나이고, 이 문서는 무엇을 어떤 순서로 묻고 넣는지를 적습니다. 인자 하나하나의 뜻은 `save_project` 설명에 있습니다.

## 1. 지금 있는 프로젝트를 봅니다

`list_projects`를 부릅니다. 같은 게임의 앞 차수가 있으면 그 프로젝트가 복사할 원본 후보입니다. 같은 키가 이미 있으면 만들기가 아니라 고치기가 되므로 사용자에게 알리고 멈춥니다.

## 2. 사용자에게 정할 것을 묻습니다

말하지 않은 것만 묻습니다.

- 키(`project`): 주소에 들어가는 이름입니다. 영어 소문자, 숫자, `-`로 40자까지이고 **만든 뒤에는 바꾸지 못합니다.** 앞 차수가 `skybarley-7`이면 `skybarley-8`처럼 같은 꼴을 권합니다.
- 이름(`name`): 화면에 적는 이름입니다(예: 하늘보리: 8차).
- 복사할 프로젝트(`copy_from`): 묶음, 장비, 지표, 홈 표, 색 기준을 가져옵니다. 회차, 메모, 연결은 복사하지 않습니다. 장비 구성이 비슷한 프로젝트가 있으면 복사를 권합니다. **복사할 프로젝트가 없으면(처음 보는 게임) "2-1. 복사할 원본이 없을 때"를 따릅니다.** 다른 게임의 프로젝트를 원본으로 고르지 않습니다. 장비와 지표 이름이 달라 빈 지표만 생깁니다.
- Prometheus 주소(`prometheus_url`): 복사한 프로젝트와 같은 Prometheus를 쓰면 `list_projects`의 그 주소를 그대로 옮깁니다. 비우면 Prometheus 지표를 뜨지 않습니다.
- 지표를 누가 뜨나(`prometheus_mode`, `grafana_mode`): `server`(뷰어 서버가 뜸)와 `pc`(사용자 PC 의 AI 가 떠서 `collect_run` 의 `series` 로 넣음) 중 하나입니다. 뷰어 서버가 그 Prometheus 에 닿는지 모르면 추측하지 않고 묻습니다. `pc` 로 하면 회차가 끝날 때마다 PC 에서 떠 넣어야 한다는 것([finish.md](../finish.md) 2단계에서 할 일)도 같이 말합니다.

색(`color`)은 묻지 않고 다른 프로젝트가 쓰지 않는 것을 고릅니다.

## 2-1. 복사할 원본이 없을 때: 지표와 장비를 새로 제안합니다

지표가 없는 프로젝트는 회차를 만들어도 `seriesPoints` 가 0 이고 홈 표, 판정 제안이 비어 쓸모가 없습니다(2026-12-07 하늘보리 #203). 그래서 프로젝트와 함께 지표와 장비를 만듭니다.

1. **지표 후보를 코드와 저장소에서 찾습니다.** 지어내지 않습니다.
   - 서버가 내는 지표: 서버 코드의 지표 정의(예: `GameMetrics.cs` 의 `game_tick_*`, `game_users`, `game_sessions`)와 지표를 보내는 설정(OTLP 주소, `job` 이름).
   - 봇이 내는 지표: 관측 계약(Confluence 2.6)의 이름(`active_users`, `scenario_result_total`, `task_elapsed_milliseconds_bucket`, `ping_rtt_milliseconds_bucket`, `http_requests_total`), `job=LoadGen`.
   - 실제로 있는지: Grafana MCP `list_prometheus_metric_names`, `list_prometheus_label_values`(job, instance)로 그 Prometheus 에 그 이름과 라벨이 있는지 봅니다. 없는 것은 후보에서 뺍니다.
2. **장비 묶음을 제안합니다.** 게임 서버, 로그인 서버, DB, 봇 에이전트처럼 묶음을 나누고, 장비마다 Prometheus 라벨(`label_name`, `label_value`)과 Grafana(자빅스) 호스트(`list_grafana(label_value=...)`)를 붙입니다.
3. **기본 지표 묶음을 제안합니다.** 최우선 목표에 쓰는 것부터 넣습니다.
   - 서버: 틱 최대/백분위(최우선 목표 50ms, `home_band` 예: warn 40, danger 50, in_verdict), 동시 유저(`home_label` 에 "동접"), 세션, 처리 패킷, CPU·MEM(장비에 Grafana 호스트가 있으면 뷰어가 더함).
   - 봇: 동시 유저(VU), 단계 실패 수, 핑 왕복 p95, 봇 예약 지연(`timer_schedule_jitter_ms`).
   - 질의마다 `preview_metric` 으로 선이 나오는지 봅니다. 최근 1시간에 테스트가 없어 값이 없으면 "값 없음(최근 테스트 없음)"으로 적고 빼지 않습니다.
4. 이 묶음, 장비, 지표를 3단계 표에 함께 넣어 보입니다. 동의를 받으면 `save_project` 뒤 `save_host`, `save_metric` 순으로 부르고 `get_metric_config` 로 확인합니다.
5. 사용자가 "지표는 나중에" 라고 하면 프로젝트만 만들고, 지표가 비어 회차에 값이 뜨지 않는다는 것을 결과에 적습니다.

## 3. 쓸 내용을 보여 주고 동의를 받습니다

`save_project`에 넣을 값을 표로 보여 주고 "이대로 만들까요?"라고 묻습니다. 동의를 받은 뒤에 부릅니다. 원본이 없으면 2-1 의 장비와 지표도 같은 표에 넣어 한 번에 묻습니다. 테스트를 걸어 달라는 말은 프로젝트를 만드는 동의가 아닙니다. 테스트를 거는 도중에 이 문서를 부른 경우에도 이 질문은 따로 합니다(테스트는 그동안 계속 돕니다).

만들 때는 `grafana_url`, `zabbix_datasource_uid`, `hub_url`을 넣지 않습니다. Grafana 토큰과 허브 API 키는 사람만 넣을 수 있고, 주소는 키가 저장된 뒤에야 고칠 수 있습니다. 뷰어 서버에서 Grafana가 닿지 않아 PC에서 뜨는 프로젝트(`grafana_mode`가 `pc`)만 예외입니다. 연결은 만든 뒤 5단계에서 채웁니다. 이 질문 창에 "연결은 만든 뒤 넣을 값을 알려 드리고 확인까지 합니다"를 한 줄 적습니다.

## 4. 만든 뒤에 확인합니다

- `get_metric_config`로 묶음, 장비, 지표가 복사됐는지 봅니다. 장비 이름이 앞 차수와 다르면 `save_host`로 고칠 것을 사용자에게 알립니다.
- 뷰어가 Prometheus에 닿는 프로젝트면 테스트 시작 신호(`live_query`)를 둘지 묻습니다. 넣기 전에 `preview_metric`으로 그 질의가 선 하나를 내는지 봅니다.

## 5. 연결(허브, Grafana)을 채웁니다

"사람이 채우세요"로 넘기고 끝내지 않습니다(사용자 지적 2026-12-09, 하늘보리 `skybarley` 를 만든 뒤 연결을 사람에게만 맡김). Claude 가 값을 찾고, 넣을 수 있는 것은 넣고, 사람이 넣어야 하는 것은 정확히 무엇을 어디에 넣을지 질문 창으로 물은 뒤 넣었는지 확인까지 합니다.

1. **값을 찾습니다.**
   - LoadGenHub 주소: [hub/hub.md](../hub/hub.md) 의 허브 주소(`http://34.64.217.135:8080`)입니다. 이 묶음이 이미 아는 값이니 묻지 않습니다.
   - Grafana 주소와 자빅스 데이터소스 uid: Grafana MCP `grafana_api_request` 로 `/api/frontend/settings` 를 읽어 `appUrl` 과 자빅스 데이터소스(`type` 에 zabbix)의 uid 를 찾습니다. `appUrl` 이 `localhost` 처럼 밖에서 열 수 없는 주소면 Grafana 주소는 사용자에게 묻습니다(2026-12-09 부하 환경 Grafana 가 `http://localhost:3000/` 을 돌려줌). 자빅스 uid 가 여럿이면 후보로 보입니다.
2. **도구로 넣을 수 있는지 봅니다.** `save_project` 는 주소만 따로 받지 않습니다. 허브 주소를 키 없이 넣으면 "LoadGenHub 주소가 있으면 API 키도 적습니다"로 거절합니다(2026-12-09 확인). 토큰과 키는 도구가 받지 않고, Claude 도 대화로 받지 않습니다. 그래서 `grafana_mode` 가 `pc` 인 프로젝트의 Grafana 주소와 uid 말고는 사람이 프로젝트 탭에서 키와 함께 넣어야 합니다.
3. **설정 화면을 브라우저에 띄우고 비밀이 아닌 칸은 미리 채웁니다(사용자 결정 2026-12-09: "입력하기 편하게 띄워 줘").** 내장 브라우저(없으면 Playwright 나 Chrome)로 `http://34.64.249.68:5001/{project}/settings?tab=project` 를 엽니다. Grafana 주소, 자빅스 uid, 허브 주소 칸은 Claude 가 채웁니다. 토큰과 API 키 칸은 비워 두고 저장도 누르지 않습니다. 브라우저 칸이 가려져 있으면(`tabs_context` 가 hidden) 데스크톱 앱에서 Ctrl+Shift+B(Mac 은 Cmd+Shift+B)로 띄워 달라고 합니다. 부하 환경 Grafana 는 `http://34.64.249.68:3000`, 자빅스 uid 는 화면이 권하는 `ffzleqpzuyz28b` 입니다(2026-12-09 사용자 답과 화면 확인).
   그다음 질문 창으로 묻습니다. 질문 글에 넣을 값을 그대로 적습니다. 예: "LoadGenalyzer(`http://34.64.249.68:5001`) 설정 > 프로젝트 탭 > 하늘보리에 허브 주소 `http://34.64.217.135:8080` 과 허브 API 키, Grafana 주소와 토큰, 자빅스 uid `<uid>` 를 넣어 주시겠어요? 넣으면 제가 확인합니다." 선택지는 "지금 넣음(권장)", "나중에 넣음" 입니다. Grafana 주소를 모르면 같은 질문 창에 "Grafana 주소" 질문을 따로 둡니다.
4. **넣었다고 하면 확인합니다.** `list_projects` 의 `hubUrl`, `hasHubApiKey`, `grafanaUrl`, `hasGrafanaToken` 을 봅니다. Grafana 가 붙었으면 `list_grafana(project)` 로 자빅스 호스트 목록을 받아, 장비마다 `list_grafana(label_value=...)` 로 호스트를 찾고 `save_host` 의 `grafana_host` 로 붙입니다. 이것도 2단계의 동의 표에 들어 있던 장비이므로 따로 묻지 않습니다. 묶음 안 장비가 모두 호스트를 가지면 뷰어가 CPU, 메모리 지표를 더합니다.
5. **나중에 넣는다고 하면** `run.md` 비고에 "LoadGenalyzer 연결(허브, Grafana) 비어 있음, 사람이 넣기로 함"을 적고, [finish.md](../finish.md) 6단계 알림에 한 줄 다시 적습니다.

끝에 프로젝트 주소 `/{project}` 를 알립니다.

> 개선 요청(열림, 2026-12-09): `save_project` 가 허브 주소만 먼저 받거나, Grafana 의 `pc` 모드처럼 PC 환경 변수의 키를 쓰게 하면 Claude 가 사람 손 없이 연결을 끝낼 수 있습니다. 뷰어 코드는 `C:\Workspaces\load-test\loadgenalyzer` 입니다.

## 하지 않는 것

- 토큰과 키를 받아 적지 않습니다. 사용자가 대화에 붙여도 넣을 도구가 없으니 프로젝트 탭을 안내합니다.
- 프로젝트 삭제는 사람이 화면에서 합니다.
