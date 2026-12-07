---
name: load-test-start
description: 부하 테스트 하나를 시작합니다. 테스트 절차는 Confluence 서비스 안정성 테스트(CHQDA 613483784)를 따릅니다. LoadGenHub 에 테스트를 걸고(load-hub-start), 곧바로 LoadGenalyzer 에 회차를 등록하고 의도를 유추해 적고 모든 화면에 시작을 알립니다(load-genalyzer-alert-start-test). 끝날 때까지 기다렸다가 load-test-record 로 넘깁니다. "테스트 시작해줘", "부하 걸어줘", "유저 200명으로 5분 돌려줘", "새 빌드로 테스트 한 번 돌려 줘" 같은 요청에 씁니다. 허브만 다루는 일(도는 테스트 조회, 허브 중단)은 load-hub-start, 끝난 뒤 기록은 load-test-record 의 몫입니다.
---

# 테스트 시작

테스트 하나를 시작하는 입구입니다. 실제 일은 두 스킬이 하고, 이 스킬은 순서와 넘겨줄 값을 정합니다.

| 단계 | 하는 스킬 | 하는 것 |
|---|---|---|
| 1 | `load-hub-start` "절차: 회차 걸기" 1~4단계 | 겹치는 테스트 확인, 유저 수·길이·시나리오 확인, MySQL 통계 자르기, 장비 정보, `add_task`, 프로파일·장비 측정 예약 |
| 2 | `load-genalyzer-alert-start-test` 1~5단계 | 프로젝트 확인(없으면 생성), 의도 유추, 회차 미리 등록, `announce` 시작 알림 |
| 3 | `load-hub-start` 5~7단계 | `run.md` 쓰기, 끝날 시각까지 기다리기 |
| 4 | `load-test-record` | 끝난 뒤 종료 알림, 구간 확정, 분석과 기록 |

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다.** 의도를 유추할 때 이 목표에 비춰 씁니다.

## 테스트 절차의 정본

테스트 절차는 Confluence ["백엔드기술팀 서비스 안정성 테스트"](https://com2us.atlassian.net/wiki/spaces/CHQDA/pages/613483784)(ID 613483784)를 따릅니다. 이 스킬의 순서와 그 문서가 어긋나면 그 문서가 먼저이고, 어긋난 점을 사용자에게 알립니다. 시작 전에 Confluence MCP(`confluence_get_page`)로 읽습니다.

- 무엇을 어떤 순서로 테스트하고 언제 안정적이라고 하는지: "테스트 프로세스"(ID 613024949)의 "AI 에이전트 안내" 절
- 지금 문제가 있는지 점검: "문제 여부 점검"(ID 630456745)
- 생긴 문제의 원인 찾기: "테스트 노하우"(ID 614236670) 0.1
- 그 공간은 읽기 전용입니다. 진행 기록과 결과는 이 저장소와 LoadGenalyzer 에 남기고 Confluence 에는 쓰지 않습니다.
이번 테스트가 프로세스의 몇 단계에 해당하는지 보고, 그 단계의 목적을 3단계에서 유추하는 의도에 반영합니다.

## 1. 허브에 겁니다

`load-hub-start` 의 "지켜야 할 것 셋"과 "절차: 회차 걸기" 1~4단계를 그대로 따릅니다. 4-1 단계(LoadGenalyzer 알림)는 여기서 하지 않고 아래 2단계에서 합니다.

- 유저 수, 길이, 시나리오가 다 있어야 겁니다. 하나라도 없으면 없는 것만 모아 한 번 묻고 기다립니다.
- 셋이 다 있으면 보낼 내용을 보이고 바로 겁니다. 이 요청이 허브 등록, LoadGenalyzer 회차 등록, 시작 알림까지의 동의입니다.
- 허브가 거절하거나 `Running`, `Reserved` 테스트가 있으면 여기서 멈춥니다. LoadGenalyzer 에는 아무것도 쓰지 않습니다.

여기서 얻는 값: 허브 번호(`taskNo`), `startedAt`(비었으면 등록 시각 + 5초), `duration_seconds`, `arguments`, 에이전트 목록.

## 2. LoadGenalyzer 에 등록하고 알립니다

`load-genalyzer-alert-start-test` 1~5단계를 1단계의 값으로 따릅니다. 허브를 다시 읽지 않고 넘겨받은 값을 씁니다.

- 프로젝트가 없으면 `load-genalyzer-create-project` 로 먼저 만듭니다. 이때는 동의를 받아야 하니 테스트가 도는 동안 묻습니다.
- 의도는 이번 요청에서 사용자가 한 말과 조건, 직전 회차와 다른 점으로 유추합니다. 사용자에게 꼭 "의도는 이렇게 유추해 적었습니다. 다르면 알려 주세요."라고 말합니다.
- 회차는 예정 종료 시각까지의 구간으로 등록하고, `announce` 의 `start` 에 `run_id` 를 실어 보냅니다.
- LoadGenalyzer MCP 에 닿지 못하거나 `announce` 가 없으면 테스트는 그대로 두고 `run.md` 비고에 "LoadGenalyzer 알림 못 함"을 적습니다. 회차 등록만 되고 알림이 실패했으면 그것만 적습니다.

`run.md` 머리의 `report:` 아래 `loadgenalyzer: http://34.64.249.68:5001/runs/<저장 번호>` 를 적습니다. 3단계의 `run.md` 를 쓸 때 같이 넣습니다.

## 3. 기다립니다

`load-hub-start` 5~7단계를 따릅니다. 예약 테스트(`scheduled_at`)면 2단계를 시작 시각에 깨어난 뒤에 하고, 사용자에게 태스크 번호를 알리고 끝냅니다.

사용자에게 한 번에 알릴 것:

- 허브 번호, LoadGenalyzer 회차 표시 번호와 주소
- 조건(서버 기준 유저 수, 길이, 시나리오), 구간(KST, 종료는 예정)
- 유추한 의도
- 깨어날 시각(KST)

## 4. 끝나면 기록으로 넘깁니다

깨어나 허브 상태가 `Running` 이 아니면 `load-test-record` 를 부릅니다. `load-hub-start` 8~9단계(MySQL 통계 닫기, `run.md` 구간 채우기)는 `load-test-record` 1단계가 함께 합니다.

## 도중에 사용자가 말하면

- "중단해 줘": `load-hub-start` "절차: 중단"을 따르고, 이어서 `load-test-record` 로 넘깁니다(중간에 멈춤으로 기록).
- "이거 중간에 멈췄어"(허브는 아직 `Running`): 바로 `load-test-record` 로 넘깁니다.
- 의도가 다르다고 하면 `save_run(run_id, intent=...)` 로 사용자 말대로 고칩니다.
