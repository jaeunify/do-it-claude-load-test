---
name: load-analysis-host
description: 게임 서버 장비에 ssh 로 붙어 회차 내내 vmstat(1초), pidstat(스레드별 10초), /proc/interrupts 와 /proc/softirqs(10초), perf stat(스레드별 sched_yield, futex, 문맥 교환)을 기록하고, PC 로 가져와 host-analyze.js 로 분석해 회차 폴더에 host/report.json, report.md 를 남긴다. "장비 측정 붙여줘", "문맥 교환 왜 많아", "인터럽트 어디서 나와", "로직 스레드가 CPU 기다리는지 봐줘", "CPU 다 쓰는지 봐줘" 같은 요청에 쓴다. 회차를 거는 것은 load-hub-start, 보고서에 합치는 것은 load-test-report, 메서드 단위 프로파일은 load-analysis-profile 의 몫이다.
---

# 장비 측정 (vmstat, pidstat, perf stat, 인터럽트)

> **사용자에게 물을 때는 질문 카드(`AskUserQuestion`)로 묻습니다.** 글로 번호 붙인 질문을 늘어놓지 않습니다. 카드 한 번에 4개까지, 질문마다 첫 선택지는 권하는 답("(권장)"과 근거), 직접 입력은 카드가 붙이는 "기타" 빈칸으로 받고, 질문은 그것만 읽어도 알게 씁니다. 자세한 규칙은 `load-test-start` 의 "사용자에게 묻는 법 (카드)"입니다(사용자 결정 2026-12-08).

> **최우선 목표: 로직 스레드의 틱은 언제나 50ms 안입니다** (CLAUDE.md, 2026-10-07). 이 스킬의 모든 판정과 제안은 이 목표 다음입니다. 50ms 를 넘은 틱이 하나라도 있으면 그 회차는 목표 미달이고, 전송 지연은 우선순위가 낮습니다.

게임 장비 한 대의 CPU 가 어디에 쓰이고, 스레드가 무엇을 기다리고, 문맥 교환과 인터럽트가 어디서 나오는지를 운영체제 쪽에서 잽니다. dotnet-trace 가 "어느 메서드" 를 본다면 이것은 "어느 스레드가 CPU 를 얼마나 쓰고 얼마나 기다리나" 를 봅니다. 런타임을 세우지 않아 부담이 작으므로 회차마다 붙입니다(사용자 결정 2026-10-07). 수집, 가져오기, 분석은 `host-remote.sh` 하나가 하고 분석기는 `host-analyze.js` 입니다.

> 스크립트: `LoadGenTestServer/Docs/perf/tools/host-remote.sh`(사용법은 머리 주석), `host-analyze.js`
> 근거 회차: #71(첫 vmstat, pidstat), #72(perf stat, 인터럽트 추가) / 설계: `Docs/design/2026-09-30-cpu-bottlenecks-vcpu2.md` 의 #71, #72 절

## 지켜야 할 것 셋

1. **접속은 정해진 계정만 씁니다.** 기본은 `myung62@34.64.40.76`(공개키, 비밀번호 없는 sudo)입니다. 접속이 안 되면 다른 계정을 추측하지 않고 사용자에게 묻습니다.
2. **장비 CPU 를 먼저 적습니다.** 게임 장비(e2-medium)는 재시작 때 물리 CPU 가 바뀝니다(2026-10-07 EPYC 에서 Broadwell). `host-remote.sh` 가 meta 에 CPU 모델을 남기고, 보고서는 CPU 가 다른 회차끼리 판정하지 않습니다.
3. **원인 확정은 하지 않습니다.** 어느 스레드 묶음이 CPU 를 쓰고 기다리고 양보하는지까지 적습니다. 코드를 고치는 제안은 최우선 목표(틱 최대)에 주는 영향과 함께 적고 사용자에게 묻습니다.

## 절차

### 1. 회차와 같이 기록하기

`load-hub-start` 가 회차를 건 직후에 부릅니다.

```bash
bash LoadGenTestServer/Docs/perf/tools/host-remote.sh start <taskNo>
```

- 기본은 640초 기록에 perf stat 150초 뒤 430초입니다. 10분 회차의 3,000명 구간(램프업 150초 뒤)을 덮습니다. 길이가 다르면 `start <이름> <초> <perf지연:perf초>` 로 줍니다.
- `run.md` 의 `host_session` 에 `ssh:<taskNo>` 라고 적습니다.
- 장비에서 `nohup setsid` 로 돌아 ssh 가 끊겨도 끝까지 갑니다. 결과는 장비의 `/var/lib/host-remote` 에 남습니다.

### 2. 가져와 분석하기

회차가 끝나고 `export-series.js` 로 `series.json` 을 만든 뒤 부릅니다. 시계열이 있어야 "과부하 전" 과 "과부하 뒤" 를 나눕니다.

```bash
bash LoadGenTestServer/Docs/perf/tools/host-remote.sh fetch <taskNo> LoadGenTestServer/Docs/perf/runs/<회차>/host
```

`series.json` 이 나중에 생겼으면 `node LoadGenTestServer/Docs/perf/tools/host-analyze.js <회차 폴더>/host` 만 다시 돌립니다. `mkreport.js` 가 `host/report.json` 을 읽어 참조 절에 장비 측정 표를 넣습니다.

### 3. 읽기

`host/report.md` 를 위에서부터 읽어 사용자에게 알립니다. 순서는 다음과 같습니다.

1. **CPU 를 다 쓰나.** 장비 CPU 사용자, 커널, 유휴입니다. 유휴가 10% 넘는데 실행 대기열이 3 이상인 초가 많으면, CPU 가 남는 순간과 몰리는 순간이 번갈아 오는 것입니다(틱 끝에 일이 몰림).
2. **로직 스레드가 CPU 를 기다리나.** 로직 묶음의 CPU 와 CPU 차례 대기를 더하면 틱 시간 비율과 같습니다(초당 처리 횟수 × 틱 평균). 대기가 크면 다른 스레드가 CPU 를 가져간 것입니다. 이것이 최우선 목표를 직접 흔드는 숫자입니다.
3. **누가 가져갔나.** 스레드 묶음 표의 CPU 와 빼앗김, perf 표의 sched_yield 입니다. 빼앗김이 일의 양과 상관없이 크면 양보 스핀입니다(#72 의 스레드풀 일꾼 초당 4만 9천 번).
4. **인터럽트.** 네트워크 받기가 대부분이고 소켓 쓰기 수를 따라가면 보낸 데이터에 대한 클라이언트 응답(ACK)입니다. 타이머와 코어 사이 깨우기는 대개 작습니다.
5. **과부하 순간.** 10초 시간축에서 처리 시간이 뛰는 줄 앞뒤로 어느 묶음의 CPU 가 늘고 로직 대기가 얼마나 늘었는지 봅니다.

## 함정

- **pidstat 의 스레드 이름은 15자로 잘립니다.** 로직 스레드와 메시지 워커는 둘 다 `ProcessQueue(Me` 라, 분석기는 그중 CPU 를 가장 많이 쓴 스레드를 로직으로 봅니다.
- **`world.summary` 의 `threadPoolWork.sends` 는 스레드풀 작업 수가 아닙니다.** 보낸 패킷 수입니다. 전송이 스레드풀을 쓰는지는 `sendWorker.asyncWrites`(비동기로 넘어간 소켓 보내기)로 봅니다. #71, #72 는 0 이었습니다.
- **비자발 문맥 교환에는 양보가 섞입니다.** `sched_yield` 는 다른 스레드가 기다리고 있으면 교환 한 번으로 셉니다. 진짜로 빼앗긴 것인지 스스로 양보한 것인지는 perf 표의 sched_yield 로 가릅니다.
- **perf stat 은 시작 때 있던 스레드만 스레드별로 셉니다.** 그 뒤에 생긴 스레드풀 일꾼은 부모 쪽에 합쳐집니다. 그래서 램프업이 끝난 150초 뒤에 시작합니다.
- **vmstat 의 `sy` 에는 softirq(네트워크 받기 처리)가 섞여 있습니다.** 따로 보려면 인터럽트 표의 NET_RX 를 봅니다.
- 장비에 perf 가 없으면 perf stat 만 건너뜁니다. 설치는 내려받는 일이라 사용자에게 묻습니다.
