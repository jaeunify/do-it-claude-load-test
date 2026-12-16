# 부하 회차 시작·중단

**맡는 일**: LoadGenHub 에 부하 테스트 회차를 걸고, 끝나기를 기다려 분석 구간을 확정하거나, 실행 중인 회차를 중단한다. 테스트를 시작하는 요청("테스트 시작해줘", "부하 걸어줘")의 입구는 [start.md](../start.md) 이고 이 문서는 그 허브 단계다. "허브에 걸어만 줘", "테스트 중단해줘", "지금 돌고 있는 테스트 있어?" 같은 허브만 다루는 요청에 직접 쓴다. 분석은 하지 않는다. 분석은 [report/report.md](../report/report.md) 와 [analysis/](../analysis/) 의 몫이다.

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다** (CLAUDE.md, 2026-10-07). 이 문서의 모든 판정과 제안은 이 목표 다음입니다. 50ms 를 넘은 틱이 하나라도 있으면 그 회차는 목표 미달이고, 전송 지연은 우선순위가 낮습니다.

허브(LoadGenHub, `http://34.64.217.135:8080`)의 등록과 조회는 `load_hub` MCP 로 합니다. 2026-10-21 에 허브 REST 에 테스트 등록(`AddLoadTask`)이 생겨 MCP 의 `add_task` 로 감쌌습니다. 중지 API 는 아직 없어서 중지만 `LoadGen/Deploy/hub-task.js stop` 이 Playwright 로 화면의 중지 버튼을 누릅니다. 이 문서는 이 도구들을 정해진 순서로 부르고 회차 파일을 남기는 절차입니다.

> 설계: `LoadGenTestServer/Docs/design/2026-09-23-post-test-analysis-skill-set.md` 1.5, 2.5, 5.3

## 지켜야 할 것 넷

0. **LoadGenHub 의 봇은 언제나 SVN 으로 배포합니다(사용자 결정 2026-12-07).** 에이전트는 SVN 에서 받은 봇(`scripts` 폴더)을 띄우고, `update_agent_scripts` 가 그 폴더를 SVN 최신으로 맞춥니다. 게임이 달라도, 봇을 새로 만들었어도 같습니다. GitHub clone, `execute_command` 로 파일 밀어 넣기, `scripts` 밖에 두기처럼 다른 배포 방식을 새로 만들지 않습니다. 이번 봇이 SVN 에 없으면 아래 세 가지를 사용자에게 묻고, 답을 받기 전에는 배포하지 않습니다. 올리는 도구를 볼 수 없거나 쓸 수 없으면 다른 길을 찾지 말고 그 사실을 알리고 멈춥니다. 올린 뒤에는 `update_agent_scripts` 로 승인된 에이전트를 최신으로 맞춥니다. 이 규칙은 LoadGenHub 로 거는 테스트에만 해당합니다. 허브 없이 하는 테스트는 사용자가 정한 방식을 따릅니다.
   - **SVN 에 올리는 방법은 하나로 정해 두고 그대로 묻습니다.** Claude 는 이 PC 의 `svn` 명령으로, 사용자가 받아 둔 **SVN 작업 사본**에 봇 빌드를 넣고 `svn commit` 합니다. 인증은 그 작업 사본에 캐시된 값을 씁니다. Claude 는 비밀번호를 받거나 입력하지 않습니다. 그래서 SVN 주소만으로는 올릴 수 없고, 사람이 아래를 해 둬야 합니다.
     1. 이 저장소 안에 SVN 저장소의 **뿌리**(에이전트 `scripts` 가 받는 곳과 같은 주소)를 받아 둡니다. 예: `svn checkout http://<SVN 주소>:8080/svn <이 저장소>\svn`. 이때 svn 이 묻는 계정을 한 번 넣고 "저장"을 골라 인증을 캐시합니다.
     2. 그 작업 사본 안에서 봇을 둘 하위 경로를 정합니다(예: `<게임 키>/bot`). 에이전트에는 `scripts/<그 경로>` 로 내려가고, 허브 `program` 은 `./scripts/<그 경로>/<실행 파일>` 이 됩니다.
     3. 작업 사본 경로와 하위 경로를 알려 줍니다.
   - 묻는 질문 창에는 이 세 가지를 그대로 적습니다. "SVN 경로를 알려 주세요"처럼 주소만 달라는 질문으로 줄이지 않습니다(사용자 결정 2026-12-08). 권하는 답 예: "이 저장소 `svn` 폴더에 SVN 뿌리를 받아 두고, 봇은 `<게임 키>/bot` 에 둠(권장)".
   - 올린 뒤 작업 사본이 깨졌거나(`svn info` 실패) 인증이 캐시되지 않았으면 다른 길(URL 에 직접 커밋, 비밀번호 입력)을 찾지 않고 사용자에게 1번을 다시 해 달라고 합니다.
   - **이번 회차의 봇 버전을 여기서 정합니다.** `update_agent_scripts` 로 에이전트를 맞춘 뒤 `svn info --show-item last-changed-revision <봇 경로>` 로 리비전을 얻어 봇 버전(예: `r112`)으로 씁니다. 4-1 의 LoadGenalyzer 등록과 5단계 `run.md` 의 `loadgen_build` 가 모두 이 값을 씁니다.
1. **조건 셋(유저 수, 길이, 시나리오)은 묻지 않고 Claude 가 정해 겁니다**. 요청에 빠진 값은 아래 차례로 채우고, `add_task` 에 넘길 값("보낼 내용")과 각 값을 어디서 가져왔는지 한 줄씩 보인 뒤 바로 겁니다. 확인을 기다리지 않습니다.
   1. 이번 요청에서 사용자가 한 말
   2. 이번 단계의 기준: 테스트 계획(`run.md`, Confluence 01 계획)이나 설계도에 정한 값입니다. 예: 새 봇 적합성 시험은 설계도 0.5 의 10명 1분, 02 스모크는 계획의 스모크 조건
   3. **같은 게임**의 마지막 완료 회차의 값
   - 셋 다에서 찾지 못한 값만 묻습니다(그 게임의 첫 회차이고 계획도 없을 때).
   - 다른 게임의 허브 태스크 값은 이어받지 않습니다. 같은 게임인지는 [start.md](../start.md) 0단계로 확인한 봇과 시나리오로 봅니다.
2. **겹치지 않게 합니다.** 허브는 실행 중인 에이전트에도 겹쳐 겁니다. 그래서 `add_task` 가 `Running`, `Reserved` 테스트를 보고 거절합니다. 거절되면 그대로 멈추고 사용자에게 보입니다. `allow_overlap=true` 는 사용자가 그 회차를 알고 있다고 말했을 때만 씁니다.
3. **시각은 허브에서 읽습니다.** 사용자가 말한 시각을 옮겨 적지 않습니다. `get_task_detail` 의 `startedAt`, `completedAt` 이 구간의 정본입니다. 이 값은 UTC 이고 KST 는 9시간을 더해 적습니다.

## 도구

| 하고 싶은 것 | 도구 |
|---|---|
| 도는 회차가 있나 | `get_last_task_no("Running")`, `get_last_task_no("Reserved")`. `taskNo` 가 0 이 아니면 그 번호를 `get_task_detail` 로 봅니다 |
| 연결된 에이전트 | `get_agents` 에서 `isConnected` 가 true 인 것 |
| 틀로 삼을 마지막 완료 회차 | `get_last_task_no("Completed")` 뒤 `get_task_detail` 의 `program`, `arguments` |
| 걸기 | `add_task(task_name, program, arguments, agent_ids, duration_seconds, task_memo, scheduled_at)` |
| 회차 하나 보기 | `get_task_detail(taskNo)` (상태, 시각, 에이전트별 결과) |
| 끝나기 기다리기 | 종료 예정 시각까지 백그라운드 `sleep` 으로 세션이 다시 깨어나게 하고, 깨어나면 `get_task_detail` 로 상태와 시각을 읽습니다 (절차 7단계) |
| 중단 | `node LoadGen/Deploy/hub-task.js stop <taskNo>` (중지 API 가 없어 화면으로 합니다) |
| 시나리오 목록 (질문에 붙일 것) | `LoadGen/Source` 에서 `node -e "for(const f of require('fs').readdirSync('.').filter(f=>/^scenario.*\.json$/.test(f))){const j=JSON.parse(require('fs').readFileSync(f,'utf8'));console.log(f+': '+j.tasks.map(t=>t.taskName+(t.timeoutMs?'('+t.timeoutMs/1000+'s)':'')).join(', '))}"` |

`hub-task.js stop` 은 저장소 뿌리에서 돌립니다. 마지막 줄이 JSON 한 줄이고 그 줄만 읽습니다. 브라우저를 띄우므로 10초쯤 걸립니다.

`add_task` 의 값은 이렇게 채웁니다.

- `program`, `arguments`: 마지막 완료 회차의 값을 틀로 씁니다(지금은 `./scripts/LoadGen`, `--environment=load ...`). 인자 문자열에서 `--user_count=`, `--scenario_path=` 를 요청 값으로 바꾸고, 없으면 덧붙입니다. LoadGen 이 받는 이름은 `user_count`, `scenario_path`, `rampup_step`, `rampup_interval`, `duration_min`, `world_id`, `user_prefix` 입니다.
- `agent_ids`: [start.md](../start.md) 0단계에서 사용자가 이 대화 안에서 쓰라고 승인한 에이전트만 넣습니다. 승인이 없으면 연결된 에이전트를 이름과 IP 와 함께 보이고 묻습니다. 허브에 연결돼 있다는 것만으로 이번 테스트의 장비라고 보지 않습니다. 허브는 연결되지 않은 ID 를 말없이 빼므로 등록 뒤 `get_task_detail` 의 `results` 로 대상을 확인합니다.
- `duration_seconds`: 분에 60을 곱합니다. 60~2592000 만 받습니다.
- `scheduled_at`: 예약이면 `2026-10-21T22:00:00+09:00` 처럼 시간대를 붙입니다. 날짜도 줄 수 있습니다. 지금 걸면 비웁니다. 허브가 5초 뒤 시작합니다.
- `agent_start_interval_seconds`: 에이전트를 시차를 두고 띄울 때만 줍니다. 기본은 동시 시작입니다.

> `LoadGenObsidian/knowledge/infra/LoadGenHub.md` 파라미터 표, 허브 API 문서 `http://34.64.217.135:8080/scalar/`

## 절차: 회차 걸기

1. `get_last_task_no` 로 `Running`, `Reserved` 회차가 없는지 봅니다. 있으면 사용자에게 보이고 멈춥니다.
2. 시나리오와 실행 명령은 이번 게임의 봇에서 확인한 값만 씁니다. 모르면 [start.md](../start.md) 0단계부터 합니다. 요청에서 **유저 수, 길이, 시나리오** 셋을 읽습니다. 빠진 값은 묻지 않고 위 "지켜야 할 것" 1번의 차례로 채웁니다. 유저 수는 서버 기준이면 연결된 에이전트 수로 나눕니다. 시나리오는 위 명령으로 뽑은 파일 목록과 태스크 순서에서 고릅니다. "지난번과 같게" 는 같은 게임의 마지막 완료 회차 값 그대로입니다. 셋이 정해지면 위 규칙으로 `add_task` 의 값을 만들어 "보낼 내용" 으로 사용자에게 보입니다. 이름, 프로그램, 인자, 에이전트, 길이, 예약 시각입니다. 이때 확인을 기다리지 않습니다. 보낼 내용의 유저 수에 서버 기준 합을 같이 적습니다.
3. MySQL 통계를 자릅니다. `load_mysql` MCP 로 `CALL loadgen_tools.capture_start()` 를 부르고 `run.md` 의 `mysql_capture` 를 `started` 로 적습니다. 같은 호출에서 누적 카운터 셋(`Innodb_os_log_fsyncs`, `Innodb_row_lock_waits`, `Innodb_row_lock_time`)을 읽어 `redo_fsyncs_start`, `row_lock_waits_start`, `row_lock_time_start` 에 적습니다. MySQL 문서가 회차 증분을 여기서 뺍니다. 태스크 번호를 얻은 직후(4단계 뒤) `CALL loadgen_tools.snapshot_digest('run-<taskNo>')` 를 부릅니다. 스냅샷이 있어야 MySQL 문서가 회차 증분을 봅니다. MCP 가 안 붙으면 건너뛰고 `mysql_capture` 를 `false` 로, 비고에 "MySQL 통계 자르지 못함" 이라고 적습니다. 같은 때(회차를 걸기 전) `LoadGenTestServer/Docs/perf/tools/host-info.sh yaml` 을 돌려 나온 다섯 줄(`host_cpu`, `host_machine_type`, `host_boot_kst`, `host_bench_ms`, `host_info_kst`)을 `run.md` 머리에 그대로 넣습니다. 게임 장비의 CPU, 재시작 시각, 고정 CPU 측정(약 3초, nice 19)이고 보고서 문서가 비교 짝을 고를 때 씁니다(2026-10-15, #91 과 #93 을 장비 탓인지 가리지 못한 뒤). 회차가 돌기 시작한 뒤에는 부르지 않습니다. 장비에 붙지 못하면 다섯 줄이 `null` 로 나오고, 비고에 "장비 정보 못 잼" 이라고 적습니다.
4. `add_task` 를 부르고 응답의 `taskNo` 를 얻습니다. 허브가 거절하면(`InvalidDuration`, `InvalidScheduledAt`, `NoTargetAgent` 등) 메시지를 사용자에게 보입니다. 바로 `get_task_detail` 로 상태와 `results` 의 에이전트가 보낼 내용과 같은지 봅니다. 사용자가 프로파일을 요청한 회차면 건 직후 [analysis/profile.md](../analysis/profile.md) 의 "회차와 같이 받기" 를 따릅니다. `trace-remote.sh plan <taskNo>` 로 ssh dotnet-trace 수집을 예약하고 `run.md` 의 `profile_session` 에 `ssh:<taskNo>-1,<taskNo>-2` 라고 적습니다. 같은 회차에 `gcdump-remote.sh plan <taskNo>` 로 메모리 덤프 세 번(200, 400, 580초)도 예약하고 `gcdump_session` 에 `ssh:<taskNo>-g1,<taskNo>-g2,<taskNo>-g3` 라고 적습니다(사용자 결정 2026-10-07). 수집이 서버를 느리게 하므로 수집 없는 회차와 숫자를 견줄 회차에는 받지 않습니다. 장비 측정은 프로파일과 상관없이 회차마다 붙입니다(사용자 결정 2026-10-07). 건 직후 [analysis/host.md](../analysis/host.md) 대로 `host-remote.sh start <taskNo>` 를 부르고 `run.md` 의 `host_session` 에 `ssh:<taskNo>` 라고 적습니다.
4-1. **LoadGenalyzer 에 테스트 시작을 알립니다.** 건 직후 [genalyzer/alert.md](../genalyzer/alert.md) 를 이 태스크 번호로 따릅니다. 알리기 전에 테스트를 회차로 먼저 등록하고(예정 종료 시각으로), 등록할 때 이 테스트의 의도를 유추해 적은 뒤, LoadGenalyzer MCP `announce` 의 `start` 로 모든 화면에 시작을 알리고 그 의도를 사용자에게 말합니다. LoadGenalyzer 에 이 테스트의 프로젝트가 없으면 [genalyzer/create-project.md](../genalyzer/create-project.md) 로 프로젝트부터 만듭니다. 회차 주소는 5단계에서 `run.md` 머리의 `report:` 아래 `loadgenalyzer:` 에 적습니다([report/report.md](../report/report.md) 가 같은 자리를 씁니다). MCP 에 닿지 못하면 테스트는 그대로 두고 비고에 "LoadGenalyzer 알림 못 함" 이라고 적습니다. 예약 회차(`scheduled_at`)는 시작 시각이 되어 세션이 깨어난 뒤 알립니다.
5. `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/run.md` 를 `references/run-template.md` 틀로 씁니다. 폴더 이름의 시각은 KST 시작 시각입니다. 아직 끝나지 않았으니 종료 시각은 비워 둡니다. `loadgen_build` 에는 0단계에서 정한 봇 버전을 적습니다.
6. 예약 회차(`scheduled_at`)면 여기서 끝냅니다. 태스크 번호를 사용자에게 알리고, 끝난 뒤 [report/report.md](../report/report.md) 에 그 번호를 주면 된다고 말합니다.
7. 지금 시작한 회차면 종료를 기다립니다. 상태를 되풀이해 묻지 않고, 끝날 시각에 세션이 다시 깨어나게 합니다.
   - 종료 예정 시각은 `get_task_detail` 의 `startedAt` 에 `duration_seconds` 를 더한 값입니다. 아직 `startedAt` 이 비었으면 등록 시각에 5초를 더해 셉니다.
   - Bash 를 `run_in_background` 로 `sleep <종료까지 남은 초 + 60>` 만 돌리고 이번 차례를 끝냅니다. 사용자에게 태스크 번호와 깨어날 시각(KST)을 알립니다. 60초는 허브가 에이전트를 끝내고 상태를 바꾸는 여유입니다.
   - sleep 이 끝나 세션이 깨어나면 `get_task_detail` 을 부릅니다. 상태가 아직 `Running` 이면 `sleep 60` 을 한 번 더 걸고, 세 번 넘게 그러면 사용자에게 알립니다.
   - 백그라운드 sleep 은 세션이 닫히면 같이 사라집니다. 사용자가 세션을 닫겠다고 하면 6 처럼 끝냅니다.
8. 끝나면 `capture_stop` 을 부르고 `mysql_capture` 를 `true` 로 바꿉니다. 이 값이 `started` 로 남아 있으면 통계를 닫지 않은 것이니 다음 세션이 이어 갈 때 여기부터 합니다. `get_task_detail` 의 `startedAt`, `completedAt` 으로 `run.md` 의 구간을 채웁니다. 상태가 `Completed` 가 아니면(`Failed`, `Canceled`, `PartiallyFailed`) 상태를 그대로 적고, `results` 의 에이전트별 `errorMessage` 에 실패 사유가 있는지 봅니다. 4-1 에서 등록한 LoadGenalyzer 회차는 [genalyzer/alert.md](../genalyzer/alert.md) 6단계대로 `announce` 의 `end` 로 종료를 알리고, 실제 종료가 예정과 다르면 `save_run` 의 `ended_at` 으로 구간을 고치고, 아니면 `collect_run` 으로 지표를 다시 뜹니다.
9. 사용자에게 태스크 번호, 구간(KST 와 UTC), 상태를 알립니다. 분석은 [report/report.md](../report/report.md) 가 합니다. [start.md](../start.md) 로 건 회차면 여기서 멈추지 않고 [finish.md](../finish.md) 로 넘깁니다(회차가 작거나 짧아도 같습니다). 사용자가 보고서를 요청한 회차면 이어서 [report/report.md](../report/report.md) 를 열어 따르고, 그 문서의 9-1단계와 10단계대로 LoadGenalyzer 에 기록하고 HTML 보고서를 PageDrive 에 올려 두 주소를 알립니다(PageDrive 는 2026-10-06, LoadGenalyzer 는 2026-10-14 사용자 결정, 둘 다 묻지 않고 항상).

## 절차: 중단

1. `get_last_task_no` 로 실행 중·예약 회차를 찾아 사용자에게 보입니다. 번호를 사용자가 준 경우에도 `get_task_detail` 로 이름과 상태를 한 번 보입니다.
2. 사용자가 확인하면 `node LoadGen/Deploy/hub-task.js stop <taskNo>` 를 돌립니다. 중지 API 가 없어 이것만 화면으로 합니다. 뒤에 `get_task_detail` 로 예약이면 `ReservedCanceled`, 실행 중이면 `Canceled` 로 바뀐 것을 확인합니다.
3. 그 회차의 `run.md` 가 있으면 상태를 "중단" 으로 고치고 종료 시각을 채웁니다. 분석 문서가 잘린 구간임을 알아야 합니다.
4. LoadGenalyzer 에 등록한 회차가 있으면 [genalyzer/alert.md](../genalyzer/alert.md) 6단계대로 `announce` 의 `end` 로 "중간에 멈춤" 과 까닭을 알리고 `save_run` 의 `ended_at` 을 허브 `completedAt` 으로 고칩니다. 사용자가 허브에서 직접 멈췄거나 "이거 중간에 멈췄어" 라고만 말한 경우도 같습니다.

## 지금 도는 회차가 있는지만 물었을 때

`get_last_task_no("Running")`, `get_last_task_no("Reserved")` 와 그 번호의 `get_task_detail` 을 표로 보입니다. 아무것도 걸지 않습니다.

## 함정

- **서버를 새로 띄운 직후에 걸지 않습니다. 회차 전에 로그인을 예열합니다 (2026-09-29 #45).** 부하 DB 의 `max_connections` 가 100 이고 `loadgen` 계정은 올릴 권한이 없습니다. 서버가 뜬 지 1분 만에 1,500명을 걸자 로그인 서버의 첫 요청들이 EF 예열로 느려 동시 요청이 쌓였고 로그인 DB 풀이 92개까지 커져(`maxPoolSize` 100) 게임 서버가 토큰 확인 연결을 못 열었습니다(오류 1040). 유저 1,500명 전원이 거절돼 회차가 무효가 됐습니다. 서버를 새로 띄웠으면 작은 회차(예: 100명 2분)를 먼저 돌리거나 5분 넘게 두고 겁니다. 회차 시작 뒤 30초 안에 `SHOW GLOBAL STATUS LIKE 'Threads_connected'` 가 80 을 넘으면 바로 중단합니다. 2026-10-07 부터 서버가 포트를 열기 전에 스스로 예열합니다(로그 `login_warmup`, `query_warmup`). 이 빌드가 올라간 뒤에는 기동 직후 예열 회차가 필요 없고, 기동 로그에 두 예열 줄이 있는지만 봅니다. 다만 서버가 10분 넘게 쉬면 GCP 방화벽이 풀 연결을 끊는 일(#72, 오류 번호 0)은 아직 막지 못했습니다. TCP 유지 신호(`db.keepaliveSeconds`)는 MySql.Data 가 Windows 에서만 걸 수 있어 Linux 에서 켜면 연결이 아예 안 됩니다(2026-10-07 배포에서 서버가 기동하지 못함). 오래 쉰 서버에는 작은 회차를 먼저 돌립니다.

- **시나리오는 요청에 있어야 합니다.** 인자에서 `--scenario_path=` 를 바꾸지 않으면 마지막 태스크의 값을 그대로 쓰게 되고, 그것이 어제의 다른 시나리오일 수 있습니다. 2026-09-28 부터는 시나리오가 빠진 요청은 묻습니다. `LoadGen/Source` 에 시나리오 파일이 넷 있습니다(`scenario.json` 로그인부터 사냥 접근까지, `scenario_attack.json` 사냥과 배회, `scenario_auto.json` 자동 사냥, `scenario_login.json` 로그인만). 에이전트 SVN 에 올라간 파일만 쓸 수 있습니다.
- **`user_count` 는 에이전트마다 적용됩니다.** 에이전트 2대에 100 을 주면 서버에는 200명이 붙습니다 (2026-09-23 #27 에서 확인). 사용자가 "유저 N명" 이라 하면 서버 기준인지 에이전트 기준인지 미리 보기에서 함께 보이고, 서버 기준이면 연결된 에이전트 수로 나눠 줍니다.
- LoadGen 에 `--duration_min=` 을 같이 줘도 LoadGen 은 스스로 끝나지 않았고 허브의 길이 만료가 끝냈습니다. 그래도 상태는 완료입니다. 회차 길이는 `duration_seconds` 하나로 정하면 됩니다.
- `load_hub` MCP 의 시각은 모두 UTC 입니다. `run.md` 의 KST 는 여기에 9시간을 더한 값입니다.
- `hub-task.js stop` 은 화면 표의 첫 페이지(최근 10개)만 읽습니다. 오래된 태스크 번호를 주면 "첫 페이지에 없습니다" 가 납니다. 그 회차는 `get_task_detail` 로 봅니다.
- `hub-task.js` 는 화면 글자에 묶여 있습니다. "테스트 중지", "테스트 예약 취소", 상태 칩의 "실행 중"·"완료"·"중단" 이 바뀌면 스크립트가 멈춥니다. 그때는 `--headed` 로 창을 띄워 무엇이 바뀌었는지 보고 `hub-task.js` 의 그 글자만 고칩니다.
- 지금까지의 회차는 전부 길이 3600초로 걸고 손으로 중단했습니다. 길이를 정확히 주면 에이전트가 시간에 맞춰 끊어 주므로 중단할 필요가 없습니다.
- 에이전트가 LoadGen 을 `./scripts/LoadGen` 으로 띄우므로 에이전트의 SVN 이 옛 빌드면 옛 LoadGen 이 돕니다. 빌드 확인은 분석 문서가 `app.start` 로 합니다. 새 빌드를 올려야 하면 `LoadGen/LoadGenToSvnBuild.bat` 이 먼저입니다.
