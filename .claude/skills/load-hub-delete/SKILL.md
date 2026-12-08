---
name: load-hub-delete
description: Claude 가 쓴 부하 회차 분석이 틀렸을 때 그 분석을 거둔다. 로컬 보고서(md, HTML)를 지우고, LoadGenalyzer 회차의 결론 블록과 Claude 가 단 메모를 지운다. PageDrive 는 건드리지 않는다. "76번 분석 지워줘", "이 보고서 틀렸어 삭제해", "분석 결과 거둬줘", "LoadGenalyzer 결론 지워줘" 같은 요청에 쓴다. 분석을 고쳐 다시 쓰는 것은 load-hub-report 의 몫이다.
---

# 회차 분석 삭제

> **사용자에게 물을 때는 질문 카드(`AskUserQuestion`)로 묻습니다.** 글로 번호 붙인 질문을 늘어놓지 않습니다. 카드 한 번에 4개까지, 질문마다 첫 선택지는 권하는 답("(권장)"과 근거), 직접 입력은 카드가 붙이는 "기타" 빈칸으로 받고, 질문은 그것만 읽어도 알게 씁니다. 자세한 규칙은 `load-test-start` 의 "사용자에게 묻는 법 (카드)"입니다(사용자 결정 2026-12-08).

분석이 틀렸을 때 Claude 가 남긴 흔적을 한 번에 거두는 절차입니다. 지우는 것은 Claude 가 쓴 분석뿐입니다. 회차 자체, 사람이 쓴 의도와 메모, 판정, 원본 데이터(시계열, 프로파일, 덤프)는 남깁니다.

| 자리 | 지우는 것 | 남기는 것 |
|---|---|---|
| 로컬 | 보고서 md, HTML (Docs/perf 와 회차 폴더 두 곳) | run.md, 결과 파일, series.json, profile, memory |
| LoadGenalyzer | 결론 블록 전체, 작성자가 Claude 인 메모 | 회차, 의도, 판정, 사람이 단 메모 |
| PageDrive | 없음 | 올린 파일 전부 |

PageDrive 는 삭제(휴지통) API 를 찾지 못해 건드리지 않습니다(사용자 결정 2026-10-07). 기록에 주소가 있으면 사용자에게 보여 주기만 합니다.

## 지켜야 할 것 셋

1. **지우기 전에 목록을 보여 주고 한 번 동의를 받습니다.** LoadGenalyzer 삭제는 되돌릴 수 없습니다. 로컬 파일은 git 에 있으면 되살릴 수 있지만 커밋 전 것은 사라집니다.
2. **Claude 가 쓴 것만 지웁니다.** 메모는 `author` 가 `Claude` 인 것만 지웁니다. `delete_memo` 도구도 다른 작성자의 메모는 거절합니다. Claude 메모에 사람이 코멘트를 달았으면 그 메모는 지우지 않고 사용자에게 묻습니다. 메모를 지우면 코멘트도 같이 사라지기 때문입니다.
3. **커밋하지 않습니다.** 지운 파일은 작업 트리에만 반영하고, 사용자가 커밋을 요청하면 그때 합니다.

## 입력

| 받은 것 | 대상을 찾는 법 |
|---|---|
| 허브 태스크 번호 | `LoadGenTestServer/Docs/perf/runs/*/run.md` 에서 `task_no` 가 그 번호인 폴더 |
| 회차 폴더 또는 run.md | 그대로 씁니다 |
| LoadGenalyzer 회차 번호 | 사용자가 말한 번호는 표시 번호(label)입니다. `list_runs` 의 label 로 저장 번호(id)를 찾고, 구간이 겹치는 run.md 를 찾습니다 |

## 절차

1. **대상을 모읍니다.** 아래 다섯을 찾아 목록으로 만듭니다.
   - 로컬 보고서: run.md 머리의 `report:` 경로(md)와 같은 이름의 `.html`, 회차 폴더의 `report.md`, `report.html`. 없는 파일은 "없음" 으로 적습니다.
   - LoadGenalyzer 회차: run.md 의 `loadgenalyzer:` 주소의 번호. 없으면 `list_runs` 에서 label 이 허브 번호와 같거나 구간이 겹치는 회차입니다. 못 찾으면 이 자리는 건너뛰고 그렇게 적습니다.
   - 결론 블록: `get_run` 의 `conclusion` 블록 수와 블록마다 첫 줄(text 는 앞 40자, group 은 tag 와 line).
   - Claude 메모: `get_run` 의 `memos` 에서 `author` 가 `Claude` 인 메모의 번호, 자리(anchor 의 metric), 본문 앞 40자, 코멘트 수.
   - PageDrive 주소: `LoadGenTestServer/Docs/perf/pagedrive-uploads.tsv` 에서 파일 이름이 보고서 html 과 같은 줄. 지우지 않고 보여 주기만 합니다.
2. **목록을 보여 주고 동의를 받습니다.** 위 표의 모양으로 "지울 것" 과 "남는 것" 을 나눠 보입니다. 사람이 코멘트를 단 Claude 메모가 있으면 그 메모를 지울지 따로 묻습니다. 동의가 없으면 아무것도 지우지 않고 끝냅니다.
3. **LoadGenalyzer 를 먼저 지웁니다.** 로컬보다 먼저 하는 이유는 되돌릴 수 없는 쪽이 실패하면 로컬을 그대로 두고 멈추기 위해서입니다.
   1. 결론 블록이 있으면 `save_run` 에 `run_id` 와 `conclusion: []` 을 주어 모두 지웁니다. 결론의 일부만 틀린 경우는 이 스킬이 아니라 수정이고, 그때는 `get_run` 의 `conclusion` 에서 틀린 블록만 빼고 `save_run` 의 `conclusion` 으로 다시 씁니다.
   2. Claude 메모마다 `delete_memo` 를 부릅니다.
   3. `get_run` 을 다시 읽어 결론이 비었고 Claude 메모가 남지 않았는지 확인합니다.
4. **로컬 보고서를 지웁니다.** git 이 추적하는 파일은 `git rm -q <파일>`, 추적하지 않는 파일은 `rm` 으로 지웁니다. run.md 와 결과 파일은 남깁니다.
5. **run.md 를 고칩니다.** 머리의 `report:` 줄과 그 아래 `loadgenalyzer:`, `pagedrive:` 줄을 지우고 `report_deleted: <YYYY-MM-DD> <지운 이유 한 줄>` 을 더합니다. PageDrive 에 올린 주소가 있었으면 `pagedrive_left: <주소>` 로 남깁니다. 다음 보고서 스킬이 이 회차를 비교 기준으로 쓰지 않게 하려는 표시입니다.
6. **다른 문서에 남은 자리를 찾습니다.** `grep -rn "<보고서 파일 이름>" LoadGenTestServer/Docs` 로 보고서를 가리키는 곳(결정 현황판 `decisions.md`, 설계 문서)을 찾아 목록만 보여 줍니다. 고칠지는 사용자에게 묻습니다.
7. **알립니다.** 지운 것, 남긴 것, PageDrive 에 남은 주소(사용자가 직접 휴지통으로 옮길 것), 다른 문서에 남은 자리를 짧게 알립니다. 커밋이 필요하면 요청해 달라고 덧붙입니다.

## 함정

- `delete_memo` 는 2026-10-07 에 LoadGenalyzer MCP 에 더했습니다. metric 장비의 `loadgenalyzer-mcp` 컨테이너를 다시 빌드하기 전에는 도구가 보이지 않습니다. 그때는 메모를 지우지 못한다고 알리고 메모 번호와 주소를 보여 사용자가 화면에서 지우게 합니다.
- LoadGenalyzer 의 회차 번호는 둘입니다. 도구의 `run_id` 는 저장 번호(id)이고 화면의 번호는 표시 번호(label)입니다. 사용자에게는 "회차 76(id 70)" 처럼 둘 다 말합니다.
- 회차 삭제와 판정 변경은 사람 몫이라 MCP 에 도구가 없습니다. 회차까지 없애야 하면 사용자가 뷰어 화면에서 지웁니다.
- PageDrive 는 같은 이름으로 다시 올리면 파일이 하나 더 생깁니다. 분석을 고쳐 다시 올릴 때는 load-hub-report 10단계의 `--again` 규칙을 따르고, 옛 주소는 사용자가 지우게 알립니다.
