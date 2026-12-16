# 테스트 마무리

**맡는 일**: 끝났거나 중간에 멈춘 부하 테스트 하나를 마무리합니다([start.md](start.md) 의 짝). 테스트 절차와 판정 기준은 Confluence 서비스 안정성 테스트(CHQDA 613483784)를 따릅니다. LoadGenalyzer 에 종료를 알리고 회차 구간을 실제 종료로 맞춘 뒤, 분석과 보고서([report/report.md](report/report.md))를 돌려 LoadGenalyzer 회차에 결과, 판정 권고, 이슈를 남깁니다([genalyzer/record.md](genalyzer/record.md)). [start.md](start.md) 가 테스트가 끝나 깨어났을 때, 그리고 "테스트 끝났어 기록해 줘", "이거 중간에 멈췄어", "209번 결과 기록해 줘", "이번 테스트 정리해 줘" 같은 요청에 씁니다. 테스트를 거는 것은 [start.md](start.md), 분석이 틀려 거두는 것은 [report-delete.md](report-delete.md) 의 몫입니다.

테스트 하나를 끝맺는 입구이고, [start.md](start.md) 의 짝입니다. 실제 일은 세 문서가 하고, 이 문서는 순서와 넘겨줄 값을 정합니다.

| 단계 | 하는 문서 | 하는 것 |
|---|---|---|
| 1 | [hub/hub.md](hub/hub.md) 8단계 | MySQL 통계 닫기, `run.md` 구간과 상태 채우기 |
| 2 | [genalyzer/alert.md](genalyzer/alert.md) 6단계 | `announce` 종료 알림, 필요하면 회차 `ended_at` 고치기 |
| 3 | [report/report.md](report/report.md) | 분석 문서 돌리기, 판정 한 줄, 보고서, LoadGenalyzer 의도·결론·메모, PageDrive |
| 4 | [genalyzer/record.md](genalyzer/record.md) 4, 6단계 | 결과 한두 문장, 판정, 이슈 관찰 |

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다.** 판정과 결과는 이 목표 다음입니다.

## 테스트 절차의 정본

테스트 절차는 Confluence ["백엔드기술팀 서비스 안정성 테스트"](https://com2us.atlassian.net/wiki/spaces/CHQDA/pages/613483784)(ID 613483784)를 따릅니다. 이 문서의 순서와 그 문서가 어긋나면 그 문서가 먼저이고, 어긋난 점을 사용자에게 알립니다. 시작 전에 Confluence MCP(`confluence_get_page`)로 읽습니다.

- 무엇을 어떤 순서로 테스트하고 언제 안정적이라고 하는지: "테스트 프로세스"(ID 613024949)의 "AI 에이전트 안내" 절
- 지금 문제가 있는지 점검: "문제 여부 점검"(ID 630456745)
- 생긴 문제의 원인 찾기: "테스트 노하우"(ID 614236670) 0.1
- 그 공간은 읽기 전용입니다. 진행 기록과 결과는 이 저장소와 LoadGenalyzer 에 남기고 Confluence 에는 쓰지 않습니다.
판정은 "테스트 프로세스"의 안정성 판정 기준에 비춰 씁니다. 문제가 보이면 "문제 여부 점검"과 "테스트 노하우"로 비슷한 사례가 있는지 보고 근거로 쓴 절 번호와 주소를 붙입니다.

## 0. 테스트를 정합니다

- 허브 번호를 받습니다. [start.md](start.md) 가 넘긴 번호, 사용자가 말한 번호, 그것도 없으면 `get_last_task_no("Running")`, 없으면 `get_last_task_no("Completed")` 와 그 `get_task_detail` 을 보이고 이 테스트가 맞는지 묻습니다.
- `LoadGenTestServer/Docs/perf/runs/*/run.md` 에서 그 번호의 `run.md` 를 찾습니다. LoadGenalyzer 회차는 `run.md` 의 `loadgenalyzer:` 주소나 `list_runs` 의 허브 번호로 찾습니다.
- LoadGenalyzer 회차가 없으면(시작 때 등록하지 못한 테스트) 3단계의 [report/report.md](report/report.md) 9-1 이 만듭니다. 2단계의 구간 고치기는 건너뛰고 종료 알림만 합니다.

## 1. 허브 쪽을 닫습니다

`get_task_detail` 로 상태와 `startedAt`, `completedAt` 을 읽습니다.

- 상태가 `Running` 인데 사용자가 "중간에 멈췄어" 라고 했으면, 허브에서 멈출지 묻습니다(봇이 아직 붙어 있을 수 있습니다). 멈추라고 하면 [hub/hub.md](hub/hub.md) "절차: 중단"을 따르고 다시 읽습니다. 그냥 두라고 하면 사용자가 말한 시각이나 지금을 종료로 씁니다.
- [hub/hub.md](hub/hub.md) 8단계대로 `capture_stop` 을 부르고 `run.md` 의 구간과 상태를 채웁니다. 상태가 `Completed` 가 아니면 그대로 적고 에이전트별 `errorMessage` 를 봅니다.

## 2. LoadGenalyzer 쪽을 닫습니다

[genalyzer/alert.md](genalyzer/alert.md) 6단계를 따릅니다.

- `announce(kind="end", at=completedAt, run_id)`. 중간에 멈췄거나 상태가 `Completed` 가 아니면 `message` 에 "중간에 멈춤: <까닭>" 을 씁니다. 까닭을 모르면 허브 상태와 `errorMessage` 를 그대로 씁니다.
- 실제 종료가 예정과 1분 넘게 다르면 `save_run(run_id, ended_at=completedAt)` 로 구간을 고칩니다(지표를 다시 뜹니다). 고치지 않아도 뷰어가 끝난 뒤 스스로 다시 떠서 뒤쪽 빈 지표를 채우니 `collect_run` 은 부르지 않습니다.
- 프로젝트의 `prometheusMode`(또는 `grafanaMode`)가 `pc` 면 뷰어가 지표를 뜨지 않습니다. `get_metric_config` 의 지표마다 PC 에서 그 Prometheus 의 `query_range`(Grafana 면 자빅스 API)로 회차 구간을 떠서 `collect_run(series=..., provenance="copy")` 로 넣습니다. 넣은 뒤 `get_run` 의 지표 점이 0 이 아닌지 봅니다. 프로젝트에 지표가 하나도 없으면 그 사실을 결과에 적고 사용자에게 알립니다([genalyzer/create-project.md](genalyzer/create-project.md) 2-1 로 만들 것을 권함).
- 사용자의 "멈췄어"나 테스트 시작 요청이 이 종료 기록의 동의입니다. 따로 묻지 않습니다.

## 3. 분석하고 보고서를 씁니다

[report/report.md](report/report.md) 를 이 회차로 부릅니다. 그 문서가 분석 문서를 차례로 돌리고, 판정 한 줄과 보고서를 쓰고, LoadGenalyzer 회차에 의도(비어 있을 때만), 결론, 메모를 적고, PageDrive 에 올립니다. 이 문서는 그 결과를 다시 쓰지 않습니다.

- 중간에 멈춘 테스트는 구간이 잘린 것임을 `run.md` 상태로 알고 판정합니다. 1분도 안 돈 테스트처럼 분석할 것이 없으면 사용자에게 알리고 3단계를 건너뛰되, 4단계(결과 한 줄과 판정)는 꼭 적습니다.
- 유저 수가 적거나 짧은 회차(봇 적합성 시험, 스모크)도 줄이지 않습니다. 분석 문서가 돌 만한 구간(1분 이상)이면 3단계를 그대로 합니다. 회차의 목적에 딸린 검사(적합성 시험 C0~C11 등)는 이 단계에서 같이 돌려 결과를 보고서와 4단계에 넣습니다(사용자 결정 2026-12-07).
- 사용자가 "기록만 해 줘", "분석은 나중에" 라고 했으면 3단계를 건너뛰고 4단계의 결과 한 줄만 적습니다.

## 4. 결과, 판정, 이슈를 남깁니다

[genalyzer/record.md](genalyzer/record.md) 4, 6단계를 따릅니다. [report/report.md](report/report.md) 가 이미 쓴 것(결론, 메모)은 다시 쓰지 않습니다.

- 순서는 **이슈를 먼저 적고 `result` 를 나중에** 씁니다. `result` 에 이슈 번호를 붙이려면 이슈가 있어야 하기 때문입니다.
- `result`: 의도에 답하는 한두 문장입니다. 보고서의 판정 한 줄과 핵심 숫자에서 옮깁니다. 중간에 멈췄으면 그 사실을 첫 문장에 씁니다. 이슈를 말할 때는 "처치 로그 중복(I-1, 69줄 중 30줄)"처럼 아래 이슈에서 받은 번호를 붙입니다([genalyzer/record.md](genalyzer/record.md) 의 "글 표기").
- `verdict`: 묻지 않고 [genalyzer/record.md](genalyzer/record.md) 4단계의 규칙대로 Claude 가 정해 적습니다.
- 이슈: 보고서 문제 표의 줄마다 `list_issues` 에서 같은 이슈를 찾아 이 회차의 관찰(`seen`)을 적고, 없으면 새로 만듭니다. 앞 회차에 나왔던 이슈가 이번에 안 나왔으면 `gone` 으로 적습니다. 고친 뒤 같은 조건에서 사라진 것이면 `gone` 이 아니라 `resolved` 입니다. 새 이슈의 제목과 본문은 [genalyzer/record.md](genalyzer/record.md) 6단계의 모양("~해야 하는데 ~했습니다", 기댓값·실측값·원인·확인 한 줄씩)으로 씁니다. 새 이슈에는 종류(`kind`: `server`, `db`, `bot`, `scenario`, `hub`, `infra`, `metrics`, `other`)를 꼭 주고, 고칠 곳으로 고릅니다(같은 6단계의 "종류"). 이어 하는 이슈가 `other` 인데 종류가 분명하면 관찰을 적을 때 같이 고칩니다. 이슈 글에는 [genalyzer/record.md](genalyzer/record.md) 6-0 대로 근거 블록을 끼웁니다. 새 이슈 본문과 관찰 댓글에는 계기가 된 오류 로그(`log` 블록)나 문제 구간의 지표 인용(`<lg-quote>`), 원인 댓글에는 원인 코드 블록, 조치 댓글에는 고친 diff 블록, 확인 댓글에는 전후를 견준 지표 인용(`view="overlay"`)이나 기대와 실측 블록(`vs`)입니다. 기댓값과 실측값이 숫자로 갈리는 이슈는 본문에 기대와 실측 블록을 끼웁니다. 수집 지표 밖의 화면은 `save_issue_image` 에 `inline=true` 로 올리고 `<lg-image>` 로 끼웁니다.
- 이슈의 단계: 이번 차례에 Claude 가 원인을 찾았거나 고쳤거나 고친 것을 확인했으면 [genalyzer/record.md](genalyzer/record.md) 6-1 대로 이슈의 단계(원인 파악, 이슈 조치, 해결 확인)를 직접 옮기고 단계 글을 남깁니다. 관찰만 적고 "이슈 등록"에 두지 않습니다(사용자 결정 2026-12-09).
- 결과, 판정, 이슈는 질문 창으로 묻지 않고 바로 적은 뒤 6단계 알림에 모아 말합니다.

## 5. 마쳤는지 점검합니다

알리기 전에 아래가 모두 되어 있는지 확인합니다. 하나라도 비면 지금 채우고, 채울 수 없으면 까닭을 알림에 적습니다(사용자 결정 2026-12-09). 하늘보리 #206~#210 은 분석을 하위 에이전트에 맡기면서 보고서 올리기를 건너뛰어, 다섯 회차 모두 PageDrive 와 LoadGenalyzer 에 보고서가 없었습니다.

| 점검 | 확인하는 법 |
|---|---|
| 보고서 파일 | 회차 폴더에 `report.md`, `report.html` 이 있습니다 |
| LoadGenalyzer 보고서 | `get_run` 의 `reports` 에 Claude 가 올린 이 회차 보고서가 있고, `result` 가 비어 있지 않습니다 |
| PageDrive | `run.md` 머리 `report:` 아래에 `pagedrive:` 주소가 있습니다 |
| 판정과 이슈 | `get_run` 의 판정이 비어 있지 않고, 문제 표의 줄마다 이슈 관찰이 있습니다 |
| 이슈 글의 근거 블록 | 이번에 쓴 이슈 본문에 로그나 지표 인용, 원인 댓글에 코드 블록, 조치 댓글에 diff 블록, 확인 댓글에 겹친 인용이 있습니다(근거가 없어 못 넣은 것은 그 까닭을 알림에 적습니다) |

- 분석은 하위 에이전트에 맡겨도 됩니다. 다만 하위 에이전트는 보고서 파일을 쓰지 못할 수 있으니(2026-12-09 확인) 보고서 본문은 답으로 돌려받아 이 세션에서 저장합니다. `report.md` 저장, `render-report.js`, LoadGenalyzer 보고서 올리기, PageDrive 올리기는 이 세션이 직접 합니다.
- "작은 회차라서", "폴더 제한 때문에"처럼 스스로 판단해 건너뛰지 않습니다. 건너뛰어야 할 까닭이 있으면 사용자에게 묻습니다.

## 6. 알립니다

- 허브 번호, LoadGenalyzer 회차 표시 번호와 주소, 구간(KST), 상태(끝남, 중간에 멈춤)
- 판정 한 줄, 결과 문장, 적은 판정과 그 근거, 이슈 몇 건(새로 만든 것, 관찰을 더한 것), 단계를 옮긴 이슈, 담당자를 정해야 하는 이슈
- PageDrive 주소([report/report.md](report/report.md) 가 올렸으면)
- 구간을 고쳤으면 그 사실
- 차례 끝의 다음 단계 상자는 [questions/run.md](questions/run.md) 의 "다음 단계 상자" 순서로 고릅니다. Claude 가 맡을 수 있는 미결 이슈가 있으면 다음 테스트 단계보다, 그 이슈들을 모두 원인 찾고 고친 뒤 회차를 한 번 다시 돌릴지를 먼저 묻습니다.
