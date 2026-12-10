---
task_no: 217
status: Completed
window_kst: ["2026-12-10 14:10:10", "2026-12-10 14:11:10"]
window_utc: ["2026-12-10T05:10:10Z", "2026-12-10T05:11:10Z"]
steady_utc: ["2026-12-10T05:10:15Z", "2026-12-10T05:11:10Z"]
duration_min: 1
agents: [1, 2]
program: ./scripts/skybarley/bot/skybarley-bot
arguments: --user_count=5 --duration_min=1 --scenario_path=scenario_move.json --user_prefix=sb
user_count: 5
user_count_total: 10
scenario_path: scenario_move.json
scenario_note: "Login(HTTP), GameLogin(TCP), Character, FieldEnter, Move(무작위 이동 반복) 차례, 핑 10초"
rampup: "장비당 10명/1초"
server_build: 1.0.0+90af071
server_started_kst: "2026-12-10 08:30:38"
loadgen_build: skybarley-bot+b230f87.20261210T050255Z.b230f87a62e8a0e44fa84501d4a5bd58c0a461e3
mysql_capture: true
profile_session: null
host_session: ssh:217
gcdump_session: null
redo_fsyncs_start: 45404
row_lock_waits_start: 5
row_lock_time_start: 18
mysql_snapshot_tag: run-217
host_cpu: "Intel(R) Xeon(R) CPU @ 2.80GHz"
host_machine_type: n2-custom-2-4096
host_boot_kst: "2026-12-10 08:30:18"
host_bench_ms: 1015
host_info_kst: "2026-12-10 14:09:56"
started_by: start.md
report:
  md: skybarley/2026-12-10-load-run-1410-report.md
  loadgenalyzer: http://34.64.249.68:5001/runs/252
  pagedrive: https://pagedrive.com2us.com/file/d/12fedf44-caf0-4cd4-b029-d41a58cbeca0
  pagedrive_id: 12fedf44-caf0-4cd4-b029-d41a58cbeca0
conformance: caution   # C8 미달, C9 미달(권장). conformance.md
---

# 회차 2026-12-10 14:10 (허브 #217)

## 조건

| 항목 | 값 |
|---|---|
| 이름 | 하늘보리 새 봇 적합성 시험 |
| 메모 | 새로 만든 하늘보리 봇(SVN r99)의 관측 계약 적합성 시험 |
| 유저 수 | 에이전트당 5명, 서버 기준 10명 |
| 길이 | 1분 |
| 에이전트 | 1(load-gen-agent-g01), 2(load-gen-agent-g02) |
| 시작 방식 | 지금 시작 |

## 구간

| | KST | UTC |
|---|---|---|
| 시작 | 2026-12-10 14:10:10 | 2026-12-10T05:10:10Z |
| 종료 | 2026-12-10 14:11:10 | 2026-12-10T05:11:10Z |

허브 상태 Completed. 두 에이전트 모두 "모든 프로세스 종료"로 끝났습니다.

## 비고

- 처음 테스트하는 사람처럼 진행했습니다. 허브 이력, LoadGenalyzer 이전 회차, 이전 run.md, 메모리는 읽지 않았습니다(사용자 요청, 2026-12-10).
- 조건(서버 기준 10명, 1분, scenario_move.json)은 사용자가 카드에서 고름(2026-12-10).
- 봇은 이번에 새로 만든 하늘보리 봇(`skybarley/bot-src`, SVN r99 `skybarley/bot`)입니다. 회차 전에 g01 에서 1명 40초로 한 바퀴를 확인했습니다(허브 명령 #268, 이동 3번 모두 도착).
- 에이전트 SVN 갱신 때 `scripts/skybarley` 트리 충돌이 있어 풀었습니다. 버전 관리 밖 `scripts/skybarley/bot/logs`(12-10 02:00 생성)는 지우지 않고 두었습니다(허브 명령 #267).
- run.md 는 사용자가 정한 진행 기록 위치(이 저장소 `skybarley/`)에 둡니다.
