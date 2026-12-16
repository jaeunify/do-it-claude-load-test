# 테스트 시작 알리기 (종료, 공지 포함)

**맡는 일**: 방금 시작한 부하 테스트를 LoadGenalyzer 에 알립니다. 프로젝트가 없으면 프로젝트부터 만들고, 테스트를 회차로 먼저 등록하면서 테스트 의도를 유추해 적은 뒤, announce 로 모든 화면에 시작을 알리고 사용자에게 말합니다. 끝나거나 중간에 멈춘 테스트의 종료 알림과 회차 종료 시각 고치기, 공지 띄우기도 이 문서가 합니다. "테스트 시작 알려 줘", "LoadGenalyzer 에 시작 알림", "방금 건 테스트 등록해 줘", "이거 중간에 멈췄어", "공지 띄워 줘" 같은 요청과 [hub/hub.md](../hub/hub.md) 가 회차를 건 직후, 끝난 직후, 중단한 직후에 씁니다. 끝난 테스트를 나중에 회차로 남기는 것은 [genalyzer/create-test.md](create-test.md), 결과를 적는 것은 [genalyzer/record.md](record.md) 의 몫입니다.

> 아래의 도구 이름은 LoadGenalyzer MCP 의 것입니다. 이 PC 에서는 `load_loadgenalyzer` 서버(또는 MCP Hub 의 `load/loadgenalyzer`)의 같은 이름 도구를 씁니다. 허브 값은 LoadGenHub MCP(`load_hub`, MCP Hub 의 `load/loadgenhub`)로 읽습니다.
>
> 뷰어 코드: `C:\Workspaces\load-test\loadgenalyzer` (`Mcp/LoadGenalyzerTools.cs` 의 `announce`, `Live/LiveMonitor.cs`). 2026-12-04 에 `announce` 와 `save_run` 의 구간 고치기를 더했습니다. 뷰어에 아직 배포되지 않았으면 `announce` 가 없다는 오류가 납니다. 그때는 알림을 건너뛰고 회차 등록만 하며 사용자에게 배포가 필요하다고 알립니다.

## 쓰는 도구

| 하고 싶은 것 | 도구 |
|---|---|
| 화면에 시작, 종료, 공지 알리기 | `announce(project, kind, message, at, ends_at, hub_task_no, name, run_id)`. kind 는 `start`, `end`, `notice` |
| 회차 미리 등록 | `save_run`(run_id 없이, `ended_at` 은 예정 종료 시각) |
| 회차 구간 고치기 | `save_run(run_id, ended_at)` (고치면 뷰어가 지표를 다시 뜹니다) |
| 끝난 뒤 지표 채우기 | `collect_run(project, run_id)` |
| 신호로 감지한 테스트 보기 | `get_live_tests(project)` |

순서는 **프로젝트 확인 → 회차 등록(의도 유추) → 시작 알림 → 사용자에게 말하기** 입니다. 시작을 알리기 전에 꼭 등록부터 합니다. 알림에 회차 번호(`run_id`)를 실어야 화면의 종료 카드가 그 회차로 이어집니다.

## 1. 테스트 값을 모읍니다

- 허브 번호(`taskNo`)를 받습니다. [hub/hub.md](../hub/hub.md) 가 부른 경우 그 번호를 그대로 씁니다. 사용자가 번호를 주지 않았으면 `get_last_task_no("Running")` 으로 찾습니다. 도는 테스트가 없으면 멈추고 알립니다.
- `get_task_detail(taskNo)` 로 `taskName`, `arguments`, `startedAt`, 길이([hub/hub.md](../hub/hub.md) 가 넘긴 `duration_seconds`), `results` 의 에이전트를 읽습니다.
- `startedAt` 이 아직 비었으면(허브가 5초 뒤 시작) 10초쯤 뒤 한 번 더 읽습니다. 그래도 비면 등록 시각에 5초를 더해 씁니다.
- 예정 종료 시각 = `startedAt` + 길이(초). 허브 시각은 UTC 로 오니 `+00:00` 을 붙입니다.

## 2. 프로젝트를 정합니다. 없으면 프로젝트부터 만듭니다

`list_projects` 를 부릅니다.

- 이 테스트의 프로젝트를 고릅니다. `hubUrl` 이 이 허브(`http://34.64.217.135:8080`)인 프로젝트, 이름이나 최근 회차가 이 게임인 프로젝트가 단서입니다. 이 저장소의 이전 회차(`LoadGenTestServer/Docs/perf/runs/*/run.md` 의 `loadgenalyzer:` 주소)가 어느 프로젝트에 들어갔는지도 봅니다.
- 하나로 정해지면 그 프로젝트를 씁니다. 후보가 여럿이면 목록을 보이고 묻습니다.
- **맞는 프로젝트가 없으면 회차를 등록하지 않고 [genalyzer/create-project.md](create-project.md) 를 먼저 따릅니다.** 그 문서는 만들기 전에 사용자 동의를 받습니다. 프로젝트가 생긴 뒤 3단계로 돌아옵니다. 기다리는 동안 테스트는 계속 돕니다. 테스트를 걸어 달라는 요청은 회차 등록과 알림의 동의일 뿐 프로젝트를 만드는 동의가 아닙니다. 프로젝트의 키, 이름, 지표와 장비(복사할 원본이 없으면 그 문서의 2-1), 지표를 누가 뜰지를 따로 보여 묻습니다.

## 3. 테스트 의도를 유추합니다

사용자가 의도를 말했으면 그 말을 씁니다. 말하지 않았으면 아래 단서로 **유추**해 한두 문장으로 씁니다.

- 이번 요청에서 사용자가 한 말(무엇을 고쳤는지, 무엇을 보고 싶다고 했는지)
- 조건: 서버 기준 유저 수(에이전트 수 × `user_count`), 길이, 시나리오(`scenario_path`), 램프업, 프로파일·메모리 덤프를 붙였는지
- 바로 앞 회차와 다른 점: `list_runs` 의 최근 회차와 그 조건, 이 저장소의 최근 `run.md`, 최근 커밋·배포(빌드가 바뀌었으면 "새 빌드 확인")
- 최우선 목표(로직 틱 50ms 안)와 이어지면 그 목표에 비춰 씁니다
- 쓴 의도는 `text-polish` 스킬로 다듬은 뒤 4단계에서 등록합니다

예: "**새 빌드**에서 유저 1,000명(500명 × 2대) 자동 사냥 10분을 돌려, #198 에서 50ms 를 넘던 틱이 줄었는지 봅니다."

- 글에는 세 가지 표기를 쓸 수 있습니다. 자세한 규칙은 [genalyzer/record.md](record.md) 의 "글 표기"에 있습니다.
  - `**강조**`: 굵은 글자가 됩니다.
  - `#회차번호`(LoadGenalyzer 저장 번호): 그 회차로 가는 링크가 됩니다.
  - `I-이슈번호`(`list_issues` 의 `no`): 그 이슈로 가는 상태 색 칩이 됩니다.
- 이 회차가 확인하려는 이슈가 있으면 "#198 의 틱 초과(I-3)가 줄었는지 봅니다"처럼 번호를 붙입니다.
- 단서가 거의 없으면 조건만 적은 의도("유저 N명, 시나리오 X, M분 부하")로 두고 지어내지 않습니다.

## 4. 회차를 등록합니다

`list_runs` 로 같은 허브 번호나 겹치는 구간의 회차가 이미 있는지 봅니다. 있으면 새로 만들지 않고, 의도가 비어 있을 때만 `save_run(run_id=...)` 로 의도를 채웁니다.

없으면 `save_run` 을 `run_id` 없이 부릅니다. 테스트를 건 요청이 등록과 알림까지의 동의이므로([hub/hub.md](../hub/hub.md) 처럼 보낼 내용을 보이고 바로 진행) 확인을 기다리지 않습니다. 부르기 전에 보낼 내용(프로젝트, 이름, 구간, 허브 번호, 시나리오, 의도)을 한 번 보입니다.

- `project`: 2단계의 프로젝트
- `name`: 허브 `taskName`. 번호와 `runTags` 에 든 조건은 붙이지 않습니다.
- `started_at`: 허브 `startedAt`, `ended_at`: 예정 종료 시각
- `hub_task_no`: 허브 번호(꼭). 에이전트마다 따로 건 테스트 여럿이면 `hub_task_nos`
- `scenario`: `scenario_path` 의 파일 이름
- `intent`: 3단계 의도
- `loadgen_build`: [hub/hub.md](../hub/hub.md) 0단계에서 정한 봇 버전. 꼭 넣습니다([genalyzer/create-test.md](create-test.md) 4단계).
- 이어서 `save_run(run_id=summary.id, conditions=...)` 로 조건을 적습니다. 값은 `arguments` 를 **그대로** 옮기고, 에이전트마다 다른 키만 `host` 를 붙입니다([genalyzer/create-test.md](create-test.md) 5단계와 같음).

`summary.seriesPoints` 는 이때 0 이거나 적어도 괜찮습니다. 끝나기 전이라 그렇습니다. 뷰어가 거절하면(같은 허브 번호가 이미 기록됨 등) 메시지를 보이고 멈춥니다.

## 5. 시작을 알립니다

`announce(project, kind="start", at=허브 startedAt, ends_at=예정 종료, hub_task_no=허브 번호, name=taskName, run_id=summary.id)` 를 부릅니다.

- 열린 모든 화면 오른쪽 위에 "테스트 시작" 카드가 뜨고 상단바에 진행 중 표시가 붙습니다. 시작 신호(`live_query`)가 없는 프로젝트도 됩니다.
- 신호로 이미 감지한 테스트가 있으면 뷰어가 새로 만들지 않고 번호와 이름만 붙입니다.

사용자에게 말할 것:

- 허브 번호와 LoadGenalyzer 회차 표시 번호(`summary.label`), 주소 `http://34.64.249.68:5001/runs/{summary.id}`
- 구간(KST, 종료는 예정)
- **유추한 의도** 그대로. "의도는 이렇게 유추해 적었습니다. 다르면 알려 주세요." 를 붙입니다.
- 화면에 시작을 알렸다는 것
- 프로젝트를 새로 만들었으면 그 사실과 사람이 채울 연결([genalyzer/create-project.md](create-project.md) 5단계)

## 6. 끝났을 때, 중간에 멈췄을 때

[hub/hub.md](../hub/hub.md) 8단계(끝남)나 중단 절차에서, 또는 사용자가 "이거 중간에 멈췄어" 라고 하면 이어서 합니다. 사용자의 그 말이 종료 기록의 동의입니다.

1. 종료 시각을 정합니다. 허브 `get_task_detail` 의 `completedAt` 이 정본입니다. 허브가 아직 `Running` 인데 사용자가 멈췄다고 하면(봇이 죽음 등) 사용자가 말한 시각이나 지금을 쓰고, 그 시각을 사용자에게 보입니다.
2. `announce(project, kind="end", at=종료 시각, message=까닭, run_id)` 로 알립니다. 예정대로 끝났으면 `message` 는 비우고, 중간에 멈췄으면 "중간에 멈춤: 로그인 DB 연결 거절" 처럼 까닭 한 줄을 씁니다. 허브 상태가 `Canceled`, `Failed`, `PartiallyFailed` 면 그 상태를 까닭에 넣습니다.
3. 실제 종료가 예정 종료와 1분 넘게 다르면 `save_run(project, run_id, ended_at=종료 시각)` 로 회차 구간을 고칩니다. 뷰어가 그 구간으로 지표를 다시 뜹니다.
4. 구간을 고치지 않았으면 따로 할 일이 없습니다. 뷰어가 테스트가 끝난 뒤 스스로 다시 떠서 뒤쪽 빈 값을 채웁니다(허브에 이은 회차는 구간 끝도 허브 종료 시각으로 맞춥니다).
5. 사용자에게 종료 시각(KST), 까닭, 구간을 고쳤는지, 회차 주소를 알립니다.

종료를 알리지 못해도 뷰어는 예정 종료에서 10분 뒤 알린 테스트를 예정 종료 시각으로 닫습니다. 그래도 회차 구간은 고쳐지지 않으니 3단계는 꼭 합니다.

## 7. 공지

사용자가 "공지 띄워 줘" 처럼 시키면 `announce(project, kind="notice", message=...)` 로 띄웁니다. 글은 사용자가 말한 것을 `text-polish` 스킬로 한두 문장으로 다듬되 뜻을 바꾸지 않고, 띄우기 전에 보입니다. 사용자가 시키지 않은 공지는 띄우지 않습니다.

## 하지 않는 것

- 판정, 결과, 보고서는 적지 않습니다. [genalyzer/record.md](record.md), [report/report.md](../report/report.md) 의 몫입니다.
- 사람이 적어 둔 의도를 덮지 않습니다.
- 회차 삭제는 사람이 화면에서 합니다.
