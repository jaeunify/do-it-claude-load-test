---
task_no: 218
status: Completed
window_kst: ["2026-12-10 14:26:24", "2026-12-10 14:27:24"]
window_utc: ["2026-12-10T05:26:24Z", "2026-12-10T05:27:24Z"]
steady_utc: ["2026-12-10T05:26:29Z", "2026-12-10T05:27:24Z"]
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
loadgen_build: skybarley-bot+8ef245e.20261210T052527Z.8ef245e0081967b4b2c7e3424eee398fab98a6cc
mysql_capture: true
profile_session: null
host_session: ssh:218
gcdump_session: null
redo_fsyncs_start: 45624
row_lock_waits_start: 5
row_lock_time_start: 18
mysql_snapshot_tag: run-218
host_cpu: "Intel(R) Xeon(R) CPU @ 2.80GHz"
host_machine_type: n2-custom-2-4096
host_boot_kst: "2026-12-10 08:30:18"
host_bench_ms: 1022
host_info_kst: "2026-12-10 14:26:14"
started_by: start.md
prev_run: 2026-12-10-1410
report:
  md: skybarley/2026-12-10-load-run-1426-report.md
  loadgenalyzer: http://34.64.249.68:5001/runs/253
  pagedrive: https://pagedrive.com2us.com/file/d/496a97d3-6d7d-4188-a2a8-49556e98d448
  pagedrive_id: 496a97d3-6d7d-4188-a2a8-49556e98d448
conformance: pass   # C0~C8, C10, C11 통과. conformance.md
---

# 회차 2026-12-10 14:26 (허브 #218)

## 조건

| 항목 | 값 |
|---|---|
| 이름 | 하늘보리 봇 적합성 시험 다시(첫 핑 고침) |
| 메모 | 봇 SVN r100(TCP 로그인 직후 첫 핑), #217 과 같은 조건 |
| 유저 수 | 에이전트당 5명, 서버 기준 10명 |
| 길이 | 1분 |
| 에이전트 | 1(load-gen-agent-g01), 2(load-gen-agent-g02) |
| 시작 방식 | 지금 시작 |

## 구간

| | KST | UTC |
|---|---|---|
| 시작 | 2026-12-10 14:26:24 | 2026-12-10T05:26:24Z |
| 종료 | 2026-12-10 14:27:24 | 2026-12-10T05:27:24Z |

## 비고

- 사용자가 #217 의 C8 을 고쳐 다시 돌려 달라고 함(2026-12-10). 이번 세션에서 실행한 회차(#217)는 읽고 견줘도 된다고 함.
- 바꾼 것은 봇 하나(r99 에서 r100, 첫 핑 시점)입니다. 서버 빌드와 조건은 #217 과 같습니다.
