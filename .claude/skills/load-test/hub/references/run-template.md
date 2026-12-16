# run.md 틀

파일 위치는 `LoadGenTestServer/Docs/perf/runs/<YYYY-MM-DD-HHMM>/run.md` 이고 폴더 이름의 시각은 KST 시작 시각입니다. 머리의 YAML 은 분석 문서 넷이 읽는 부분이라 키 이름을 바꾸지 않습니다. 모르는 값은 비우지 말고 `null` 로 둡니다.

```markdown
---
task_no: 27
status: Completed            # Reserved | Running | Completed | Failed | Canceled | PartiallyFailed
window_kst: ["2026-09-23 14:00:05", "2026-09-23 14:05:05"]
window_utc: ["2026-09-23T05:00:05Z", "2026-09-23T05:05:05Z"]
steady_utc: null              # 분석 문서가 유저가 목표의 90% 를 넘은 첫 줄부터 끝 직전까지로 채웁니다
duration_min: 5
agents: [1, 2]
program: ./scripts/LoadGen
arguments: --environment=load --user_count=200 --duration_min=5
user_count: 200
user_count_total: 400        # 서버 기준 유저 수(user_count × 에이전트 수). collect.js, mkresult.js, mkreport.js, 비교 규칙이 꼭 읽습니다
scenario_path: scenario.json # 요청에서 받은 값. 2026-09-28 부터 필수라 null 이 아닙니다. 분석 문서가 config.loaded 로 맞는지 확인합니다
scenario_note: null          # 그 시나리오의 태스크 순서 한 줄. 보고서 1장에 그대로 실립니다
rampup: null                 # 같습니다
server_builds: []            # 서버(host, mode)마다 구간 앞 마지막 기동의 빌드와 시각. 분석 문서가 서버 app.start 로 채웁니다. 기동 시각으로 같은 프로세스에서 이어 돈 회차인지 보고서 문서가 가립니다
                             # 예: [{host: g01, mode: Game, build: 90af071, started_kst: "2026-12-15 08:30:40"}, {host: g01, mode: Login, build: bd17bf7, started_kst: "2026-12-15 08:30:41"}]
loadgen_build: null          # 배포한 봇 버전. 회차를 걸 때 적습니다
mysql_capture: started       # started: capture_start 만 부름 | true: capture_stop 까지 부름 | false: MCP 가 안 붙어 못 자름
profile_session: null        # 프로파일을 받은 회차면 ssh:<taskNo>-1,<taskNo>-2 (trace-remote.sh plan). 없으면 null. 보고서 문서가 trace-remote.sh fetch 로 받아 옵니다
host_session: null           # 장비 측정을 받은 회차면 ssh:<taskNo> (host-remote.sh start). 보고서 문서가 host-remote.sh fetch 로 받아 옵니다
gcdump_session: null         # 메모리 덤프를 받은 회차면 ssh:<taskNo>-g1,<taskNo>-g2,<taskNo>-g3 (gcdump-remote.sh plan). 없으면 null. 보고서 문서가 gcdump-remote.sh fetch 로 받아 옵니다
redo_fsyncs_start: null      # capture_start 때 읽은 누적 카운터 셋. MySQL 문서가 회차 증분을 뺍니다
row_lock_waits_start: null
row_lock_time_start: null
mysql_snapshot_tag: run-27   # snapshot_digest 에 준 이름표. 없으면 null 이고 MySQL 통계는 누적입니다
host_cpu: "Intel(R) Xeon(R) CPU @ 2.80GHz"   # 아래 다섯 줄은 회차를 걸기 전 host-info.sh yaml 이 낸 그대로. 못 재면 null
host_machine_type: n2-custom-2-4096          # GCP 장비 종류. 다르면 비교 짝이 아닙니다
host_boot_kst: "2026-10-15 08:30:19"         # 장비가 마지막으로 켜진 시각. 이전 회차와 다르면 재시작을 건넌 것입니다
host_bench_ms: 1002                          # 고정 CPU 측정(sha256 256MB 세 번 중 가장 짧은 ms). 3% 넘게 다르면 장비 속도가 다릅니다
host_info_kst: "2026-10-15 13:48:16"         # 잰 시각
started_by: [hub/hub.md](../hub.md)
---

# 회차 2026-09-23 14:00 (허브 #27)

## 조건

| 항목 | 값 |
|---|---|
| 이름 | 스킬 검증 |
| 메모 | |
| 유저 수 | 200 |
| 길이 | 5분 |
| 에이전트 | 1, 2 |
| 시작 방식 | 지금 시작 (또는 예약 시각) |

## 구간

| | KST | UTC |
|---|---|---|
| 시작 | 2026-09-23 14:00:05 | 2026-09-23T05:00:05Z |
| 종료 | 2026-09-23 14:05:05 | 2026-09-23T05:05:05Z |

허브 태스크의 `startedAt`, `completedAt` 을 그대로 옮긴 값입니다. 상태가 완료가 아니면 아래에 상태와 허브의 `errorMessage` 를 적습니다.

## 비고

MySQL 통계를 자르지 못했거나, 중단했거나, 에이전트 하나가 실패했으면 여기에 적습니다. 없으면 "없음".
```
