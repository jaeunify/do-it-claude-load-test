---
name: load-analysis-profile
description: 게임 서버 장비에 ssh 로 붙어 dotnet-trace 로 CPU 프로파일을 받고, PC 로 가져와 ProfileAgent analyze 로 분석해 회차 폴더에 profile/report.json, report.md 를 남긴 뒤 병목 스레드와 메서드를 읽어 준다. "프로파일 받아줘", "dotnet-trace 걸어줘", "지금 서버 CPU 어디에 쓰는지 봐줘", "회차에 프로파일 붙여줘", "62번 프로파일 가져와서 분석해줘" 같은 요청에 쓴다. dotnet-gcdump 로 힙 덤프를 받아 많이 쓰는 메모리와 누수를 판정하는 것(memory/report.json)도 이 스킬이 한다("메모리 덤프 받아줘", "누수 있는지 봐줘"). 회차를 거는 것은 load-hub-start, 보고서에 합치는 것은 load-test-report 의 몫이다.
---

# 원격 dotnet-trace 프로파일과 dotnet-gcdump 메모리 덤프

> **사용자에게 물을 때는 질문 카드(`AskUserQuestion`)로 묻습니다.** 글로 번호 붙인 질문을 늘어놓지 않습니다. 카드 한 번에 4개까지, 질문마다 첫 선택지는 권하는 답("(권장)"과 근거), 직접 입력은 카드가 붙이는 "기타" 빈칸으로 받고, 질문은 그것만 읽어도 알게 씁니다. 자세한 규칙은 `load-test-start` 의 "사용자에게 묻는 법 (카드)"입니다(사용자 결정 2026-12-08).

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다** (CLAUDE.md, 2026-10-07). 이 스킬의 모든 판정과 제안은 이 목표 다음입니다. 50ms 를 넘은 틱이 하나라도 있으면 그 회차는 목표 미달이고, 전송 지연은 우선순위가 낮습니다.

게임 장비에 ssh 로 붙어 dotnet-trace 로 수집하고, 끝나면 PC 로 가져와 분석합니다. 수집, 가져오기, 분석은 `trace-remote.sh` 하나가 하고 분석기는 `Tools/ProfileAgent`(분석 전용)입니다. 자동 보고서의 프로파일은 이 경로가 기본입니다(사용자 결정 2026-10-06). 이 스킬의 값은 명령이 아니라 **수집 시각을 고르는 법과 보고서를 읽는 법**에 있습니다.

> 스크립트: `LoadGenTestServer/Docs/perf/tools/trace-remote.sh`(사용법은 머리 주석) / 분석기: `Tools/ProfileAgent/README.md`
> 설계: `LoadGenTestServer/Docs/design/2026-10-02-auto-profile-pipeline.md` 7장 확정 / 메모리: `2026-10-07-gcdump-memory-analysis.md`, 스크립트 `gcdump-remote.sh`, 분석기 `gcdump-analyze.js`, 규칙 `gcdump-rules.json`

## 지켜야 할 것 넷

1. **수집은 서버를 느리게 합니다.** dotnet-trace 의 샘플러가 런타임 전체를 자주 멈춥니다. #62 에서는 초당 557번, 구간의 15% 동안 멈췄고 과부하가 3분 앞당겨졌습니다. 그래서 테스트 내내 받지 않고 60초씩 두 번 받습니다. 수집한 회차의 서버 숫자(서버 처리 시간, 과부하 발생 시각)는 수집 없는 회차와 판정하지 않습니다.
2. **접속은 정해진 계정만 씁니다.** 기본은 `myung62@34.64.40.76` 이고 이 PC 의 공개키와 비밀번호 없는 sudo 로 붙습니다. 접속이 안 되면 다른 계정 이름을 추측해 시도하지 않고 사용자에게 묻습니다. 개인 키 파일은 읽지도 옮기지도 않습니다.
3. **설치는 사용자가 정합니다.** 장비에 dotnet-trace 가 없으면 `/opt/dotnet-tools/dotnet-trace` 에 `dotnet tool install` 로 넣어야 하는데, 외부에서 내려받는 일이라 사용자에게 먼저 묻습니다.
4. **원인 확정은 하지 않습니다.** 어느 스레드가 CPU 를 쓰고 어느 메서드 아래로 시간이 가는지까지 적습니다. 고칠 자리는 제안으로만 둡니다.

## 입력

| 받은 것 | 하는 일 |
|---|---|
| 지금 막 건 회차의 태스크 번호 | 회차와 같이 받기(아래 1) |
| 끝난 회차의 폴더나 `run.md` | `profile_session` 이 `ssh:<이름>` 이면 가져와 분석하기(아래 2) |
| "지금 서버 봐줘" 처럼 회차 없이 | 즉석 수집(아래 3) |

회차 폴더는 `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/` 이고 결과는 그 아래 `profile/` 에 둡니다.

## 절차

### 0. 준비 확인

1. 분석기 실행 파일 `Tools/ProfileAgent/bin/Release/net10.0/win-x64/ProfileAgent.exe` 가 있는지 봅니다. 없으면 `Tools/ProfileAgent` 에서 `dotnet build -c Release -r win-x64` 를 돌립니다.
2. `ssh -o BatchMode=yes myung62@34.64.40.76 "pgrep -x skybarley; ls /opt/dotnet-tools/dotnet-trace"` 로 접속, 서버 프로세스, dotnet-trace 를 한 번에 봅니다. 서버 프로세스가 없으면 멈추고 알립니다. 장비는 매일 08:30 KST 에 재시작되므로 그 시각을 걸치는 수집은 잡지 않습니다.

### 1. 회차와 같이 받기

`load-hub-start` 가 `add_task` 로 회차를 건 직후에 부릅니다.

```bash
bash LoadGenTestServer/Docs/perf/tools/trace-remote.sh plan <taskNo>
```

- 기본은 `240:60,500:60` 입니다. 10분 회차에서 4분 지점(과부하 전)과 8분 20초 지점(과부하 후)에 60초씩 받습니다.
- 길이가 다른 회차는 길이의 40% 와 80% 쯤으로 셋째 인자를 줍니다. 예를 들어 20분이면 `480:60,960:60` 입니다. 이전 회차의 과부하 발생 시각을 알면 그 앞과 뒤로 잡습니다.
- 수집 이름은 `<taskNo>-1`, `<taskNo>-2` 입니다. `run.md` 의 `profile_session` 에 `ssh:<taskNo>-1,<taskNo>-2` 라고 적습니다.
- 장비에서 `nohup setsid` 로 뒤에 돌기 때문에 ssh 가 끊기거나 PC 세션이 끝나도 수집은 끝까지 갑니다.
- 프로파일을 받는 회차에는 메모리 덤프도 같이 예약합니다(사용자 결정 2026-10-07). `bash LoadGenTestServer/Docs/perf/tools/gcdump-remote.sh plan <taskNo>` 로 200초, 400초, 580초에 덤프 세 번을 걸고 `run.md` 의 `gcdump_session` 에 `ssh:<taskNo>-g1,<taskNo>-g2,<taskNo>-g3` 라고 적습니다. 덤프 시점은 위 수집 구간과 겹치지 않습니다. 길이가 다른 회차는 길이의 33%, 67%, 97% 쯤으로 셋째 인자를 주되 수집 구간을 피합니다.

### 2. 가져와 분석하기

회차가 끝난 뒤(또는 마지막 수집이 끝날 시각 뒤) 부릅니다.

```bash
bash LoadGenTestServer/Docs/perf/tools/trace-remote.sh fetch <taskNo>-1,<taskNo>-2 LoadGenTestServer/Docs/perf/runs/<회차>/profile
```

- 수집이 아직 돌면 끝날 때까지 15초마다 기다립니다. 오래 남았으면 Bash 를 뒤에서 돌리고(run_in_background) 끝난 알림을 받습니다.
- 원본(`.nettrace`), /proc 통계(`.procstat.json`), 수집 시각(`.meta`)을 받고 분석해 `profile/report.json`, `report.md` 를 씁니다. 수집이 둘이면 수집 사이 비교가 붙습니다.
- 2,000명 기준으로 630초 수집이 원본 171MB, 분석 1분, 작업 집합 1GB 였습니다(#62). 60초 수집은 그 10분의 1쯤입니다. 원본은 `.gitignore` 에 걸려 커밋되지 않습니다.
- 회차 보고서는 `mkreport.js` 가 `profile/report.json` 을 읽어 참조 절에 표를 넣습니다. 보고서를 다시 만들려면 `load-test-report` 를 부릅니다.

### 3. 즉석 수집

회차와 상관없이 지금 서버를 보고 싶을 때입니다.

```bash
bash LoadGenTestServer/Docs/perf/tools/trace-remote.sh start <이름> 60
```

이름은 영문, 숫자, `_`, `-` 만 씁니다. 끝나면 2 와 같이 `fetch <이름> <폴더>` 로 받습니다. 회차 폴더가 없으면 scratchpad 에 받고 사용자에게 경로를 알립니다. 지금 수집을 끝내려면 `stop <이름>`, 상태는 `status <이름>` 입니다.

### 4. 메모리 덤프 가져와 분석하기

회차가 끝난 뒤 받습니다. 덤프는 회차 폴더의 `memory/` 에 둡니다.

```bash
bash LoadGenTestServer/Docs/perf/tools/gcdump-remote.sh fetch <taskNo>-g1,<taskNo>-g2,<taskNo>-g3 LoadGenTestServer/Docs/perf/runs/<회차>/memory
```

- 받은 뒤 `gcdump-analyze.js` 가 바로 돌지만, 그때는 `series.json` 이 아직 없어 기대 개수 검증을 하지 못합니다. 보고서 스킬이 `export-series.js` 를 돌린 뒤 `node LoadGenTestServer/Docs/perf/tools/gcdump-analyze.js <회차 폴더>/memory` 를 한 번 더 돌립니다.
- 분석기는 PC 의 `dotnet-gcdump report` 로 덤프를 타입별 크기와 개수로 풀고(`<이름>.heapstat.txt` 에 남김), `memory/report.json`, `report.md` 를 씁니다. `mkreport.js` 가 참조 절에 메모리 표를, `render-report.js` 가 "메모리" 절(힙 구성 막대, 판정 카드, 기대 개수 검증, 덤프 표)을 넣습니다.
- 판정은 넷입니다. **누수 확인**은 게임 객체 개수가 그 시점의 유저, 몬스터, 셀 수를 넘은 것입니다. **누수 의심**은 인구가 같은 덤프 사이에 문턱(1MB 와 20%, 또는 개수 1,000 과 20%)을 넘게 계속 늘었는데 인구 증가나 전송 대기열 적체로 설명되지 않는 것입니다. 설명된 것은 "유저 증가로 설명됨", "대기열 적체로 설명됨", "포화로 가는 증가", "기대 개수 안" 으로 남습니다. "포화로 가는 증가" 는 개수가 그대로이고 마지막 덤프 사이의 증가 속도가 첫 덤프 사이의 절반 아래로 준 것입니다(#69 의 웨이포인트 배열). 개수가 그대로인데 속도가 줄지 않으면 컬렉션 하나가 끝없이 자라는 모양이라 누수 의심으로 남습니다. 문턱과 기대 개수 규칙은 `gcdump-rules.json` 에 있습니다.
- 10분 회차의 덤프 세 번으로는 의심까지만 판정합니다. 의심이 나오면 같은 인구로 더 긴 회차(30분 이상)에서 같은 타입이 계속 느는지 보자고 제안합니다. 붙잡고 있는 경로(루트)는 `.gcdump` 를 Visual Studio 나 PerfView 로 열어 사람이 봅니다.

### 5. 읽기

`profile/report.md` 를 위에서부터 읽어 사용자에게 한 문단으로 알립니다. 순서는 다음과 같습니다.

1. **런타임 정지.** GC 표의 "그 밖의 정지" 비율이 수집 부담입니다. 10% 를 넘으면 이 구간의 서버 숫자는 수집 탓이 크다고 적습니다.
2. **어느 스레드가 CPU 를 쓰나.** 역할별 CPU 와 스레드별 CPU 표에서 "실제 CPU"(/proc) 열을 먼저 봅니다. "샘플 CPU" 는 막힌 스레드도 CPU 로 찍으므로 실제 CPU 보다 클 수 있습니다. "실행 대기" 가 크면 CPU 가 모자라 차례를 기다린 것입니다. 2 vCPU 장비에서는 이것이 흔한 병목입니다.
3. **그 스레드의 시간이 어디로 가나.** "앱 코드 포함 시간 상위" 와 그 아래 "분해" 에서 고정 분해(`Zone.Update`, `SendWorker.Loop`, `SyncWorker`)를 봅니다. 자기 시간 상위의 `Monitor.Enter_Slowpath` 는 잠금 경합, `SocketPal` 은 send 시스템 호출입니다.
4. **수집 사이 비교.** 과부하 전과 후에 가장 늘어난 메서드가 과부하의 병목 후보입니다.
5. **예외.** 종류와 첫·마지막 시각을 봅니다. 테스트가 끝난 뒤 닫힌 연결로 보낸 전송 예외는 소음입니다.

이전 회차의 `profile/report.json` 과 견주려면 `ProfileAgent.exe analyze <원본들> --out <폴더> --baseline <이전 report.json>` 을 직접 돌립니다.

## 함정

- **지연은 회차 시작이 아니라 명령을 부른 때부터 셉니다 (2026-10-12 #83).** 회차를 건 뒤에 장비 측정, gc 트레이스를 차례로 걸면 CPU 트레이스 예약이 회차 시작보다 1분 가까이 늦어집니다. 10분 회차에 540초를 주면 회차가 끝난 뒤를 찍습니다. #83 의 CPU 프로파일은 실제 CPU 0.15코어라 쓸 수 없었습니다. 회차를 건 직후 CPU 트레이스를 가장 먼저 걸고, 끝나기 60초 전보다 늦지 않게 지연을 잡습니다. 보고서의 /proc 실제 CPU 가 부하 회차답지 않게 작으면 이 경우입니다.

- **dotnet-trace 10 은 `cpu-sampling` 프로필을 받지 않습니다**(리눅스 collect-linux 전용으로 바뀜). 기본 `dotnet-common,dotnet-sampled-thread-time` 을 씁니다. 설명은 약 100Hz 지만 런타임 10.0.12 에서는 1ms 간격과 같은 수가 찍혔습니다.
- 리눅스에서는 네이티브 함수 이름이 `?` 입니다. 분석기가 이를 건너뛰고 첫 관리 프레임을 자기 프레임으로 봅니다. 그래서 커널 안 시간(TCP, netfilter)은 위의 관리 메서드에 묶여 보입니다.
- 종료자 스레드(`GC.RunFinalizers`)나 소켓 스레드(`SocketAsyncEngine.EventLoop`)가 CPU 를 다 쓰는 것처럼 보이면 대기 판별 규칙(`AnalyzeOptions.WaitFrames`)이 빠진 것입니다. 보고서의 경고 줄("샘플 CPU 가 커널 회계보다 훨씬 큽니다")이 이 경우를 알려 줍니다.
- 스레드 역할은 `Tools/ProfileAgent/appsettings.json` 의 `Analyze.RoleRules` 순서가 우선순위입니다. 로직이 전송보다 앞이어야 합니다(로직도 `SendWorker.Enqueue` 를 부름).
- 같은 이름으로 다시 걸면 "이미 돕니다" 로 거절합니다. 이름이 다르면 막지 않으므로 수집 시각이 겹치지 않게 잡습니다. 2 vCPU 장비라 둘이 같이 돌면 부담이 두 배입니다.
- 장비의 결과는 `/var/lib/trace-remote` 에 남습니다. 지우지 않으면 쌓이니 디스크가 걱정되면 사용자에게 알리고 지웁니다.
- **덤프는 서버를 세웁니다.** 덤프마다 전체 GC 를 하고 힙을 훑습니다. 유저 없는 Load 서버(힙 96MB)에서 한 번에 1.4~1.6초 걸렸고 2세대 GC 멈춤이 20~30ms 였습니다. 로컬 1,000명(힙 130MB)에서는 2~3.4초였고 그 구간의 처리 시간 최대가 640ms 까지 튀었습니다. 그래서 프로파일 수집 구간과 겹치지 않게 잡고, 덤프한 회차의 숫자는 덤프 없는 회차와 판정하지 않습니다.
- **`dotnet-gcdump report` 의 첫 열은 객체 하나의 평균 크기입니다.** 합계로 읽으면 안 됩니다. 분석기가 개수를 곱해 합칩니다. 큰 배열은 크기 구간마다 줄이 갈라져 나와 타입 이름으로 다시 묶습니다.
- **램프업 중 덤프는 인구 비교에서 뺍니다.** 분석기가 마지막 덤프와 객체 수가 5% 안인 덤프끼리만 견줍니다. 기대 개수는 덤프를 담은 10초 구간의 앞뒤 요약 중 큰 값으로 잡습니다. 앞 요약만 보면 덤프하는 몇 초 사이에 들어온 유저 때문에 거짓 양성이 납니다(2026-10-07 로컬 검증).
- 2,000명(힙 145MB)에서 덤프 하나는 3.6~3.8초였고 그 10초 구간의 처리 시간 평균이 20ms, 최대가 354ms 였습니다(#69).
- 장비의 덤프는 `/var/lib/gcdump-remote` 에 남습니다. 하나에 수십 MB 라 쌓이면 지웁니다. PC 의 `.gcdump` 는 `.gitignore` 에 걸립니다.
- dotTrace 는 이 스킬의 대상이 아닙니다. 스냅숏을 dotTrace 로만 열 수 있어 보고서에 숫자로 넣을 수 없고, 병목 하나를 화면으로 깊이 볼 때 사람이 따로 받습니다.
