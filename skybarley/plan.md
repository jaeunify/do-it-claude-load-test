# 하늘보리(skybarley) 부하 테스트 계획과 진행 기록

테스트 절차는 Confluence "백엔드기술팀 서비스 안정성 테스트"(ID 613483784)를 따릅니다. 이 파일은 계획서와 진행 기록입니다. 실행마다의 기록은 회차별 `run.md` 에 둡니다.

## 시작 전 확인 (start.md 0단계, 2026-12-10)

이번 테스트는 처음 하는 사람처럼 진행합니다. 허브 이력, LoadGenalyzer 이전 회차, 이전 기록, 메모리는 읽지 않았습니다(사용자 요청, 2026-12-10).

| 항목 | 값 | 출처 |
|---|---|---|
| 게임 | 하늘보리, MMO RPG | 사용자, 2026-12-10 |
| 게임 키 | skybarley | 서버 `Publish/skybarley` 폴더 이름, 사용자 승인(SVN 경로 카드) |
| 서버 코드 | `C:\Workspaces\load-test\loadgen\LoadGenTestServer` (GameServer, LoginServer, Host) | 사용자, 2026-12-10 |
| 클라이언트 코드 | `C:\Workspaces\load-test\loadgen\LoadGenTestClient` (Unity) | 사용자, 2026-12-10 |
| 게임 서버 | load-skybarley-game-g01, 사설 10.178.15.210:32451, 공인 34.64.40.76 | `Host/appsettings.login.load.json`, 사용자 확인 2026-12-10 |
| 로그인 서버 | 10.178.15.201:5092 | IP 는 사용자 2026-12-10, 포트는 `Host/appsettings.login.load.json` |
| DB | 10.178.15.211:10315 | `Host/appsettings.db.load.json` (확인 전) |
| 지표 수집 | OTLP `10.178.15.198:9090` | `Host/appsettings.game.load.json` (확인 전) |
| LoadGenHub | mcphub-load 의 load 허브 | 사용자, 2026-12-10 |
| 에이전트 | load-gen-agent-g01(ID 1, 10.178.15.202), load-gen-agent-g02(ID 2, 10.178.15.199). 둘 다 2 vCPU, 메모리 3.6GB, dotnet 없음 | `get_agents`, 사용자 승인 2026-12-10. 사양과 IP 는 허브 명령 #264 |
| 서버 포트 도달 | 두 에이전트에서 게임 10.178.15.210:32451, 로그인 10.178.15.201:5092 모두 열림 | 허브 명령 #264, 2026-12-10 13:48 KST |
| SVN 작업 사본 | `C:\Workspaces\load-test\do-it-claude-load-test\svn` (`http://34.64.217.135:8080/svn`) | `svn info`, 사용자 승인 2026-12-10 |
| 봇 SVN 경로 | `skybarley/bot` → 허브 실행 파일 `./scripts/skybarley/bot/{실행파일}` | 사용자, 2026-12-10 |
| 부하 봇 | 없음. LoadGen 설계도로 새로 만듦 | 사용자, 2026-12-10 |
| LoadGenalyzer | mcphub-load (뷰어 주소 모름) | 사용자, 2026-12-10 |
| LoadGenalyzer 프로젝트 | 새로 만듦: 하늘보리(skybarley) | 사용자, 2026-12-10 |
| 진행 기록 | 이 파일 | 사용자, 2026-12-10 |

## 단계 진행

| 단계 | 상태 | 결과값 | 근거 | 날짜 | 빌드 |
|---|---|---|---|---|---|
| 01. 테스트 계획 세우기 | 진행 중 | | | 2026-12-10 | |
