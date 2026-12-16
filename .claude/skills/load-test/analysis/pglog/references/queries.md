# 로그 DB 질의 모음

`load_postgres` MCP 의 `execute_sql` 로 던집니다. `:FROM`, `:TO` 는 `run.md` 의 `window_utc` 두 값(`'2026-09-23T04:20:37Z'` 꼴)입니다. 안정 구간은 `:SFROM`, `:STO` 입니다. 표시는 `at time zone 'Asia/Seoul'` 로 KST 를 붙입니다.

두 표의 이벤트 이름은 코드가 정본입니다. 빈 결과가 나오면 이름이 바뀌었는지부터 봅니다.

> 서버: `LoadGenTestServer/ServerShare/Logging/ServerEvt.cs` (`world.summary` 는 `GameServer/Game/World/WorldSummary.cs`)
> LoadGen: `LoadGen/Source/Core/Logging/LogEvt.cs`

## 1. 빌드와 조건

```sql
-- 서버(host, mode)마다 구간 앞의 마지막 기동. run.md 의 server_builds 로 옮깁니다. 한 장비에 로그인과 게임 서버가 같이 떠 mode 로 나눕니다
select distinct on (host, mode) host, coalesce(data->>'mode', app) mode, data->>'buildVersion' build, data->>'builtAt' built_at,
       to_char(ts at time zone 'Asia/Seoul','YYYY-MM-DD HH24:MI:SS') started_kst
from (select host, app, data, ts from server_log where evt='app.start' and ts < :TO and ts > :TO::timestamptz - interval '60 days') s
order by host, mode, ts desc;

-- 구간 안에서 서버가 다시 떴나 (있으면 프로세스가 죽었던 것입니다. 덤프 분석으로)
select count(*) restarts from server_log where app='Host' and evt='app.start' and ts between :FROM and :TO;

-- LoadGen 최종 적용 조건 (source = 'args' 가 허브가 덧씌운 뒤의 값). 봇 버전은 run.md 의 loadgen_build 를 씁니다
select host, data->>'user_count' users, data->>'scenario_path' scenario, data->>'rampup_step' step, data->>'rampup_interval' interval_ms, data->>'duration_min' duration, data->>'runner_loop' loop
from loadgen_log where evt='config.loaded' and data->>'source'='args' and ts between :FROM and :TO;
```

## 2. 서버 로그의 Error, Fatal, Warning

```sql
select app, level, evt, count(*) n, to_char(min(ts) at time zone 'Asia/Seoul','HH24:MI:SS') first_kst, max((data->>'occurrences')::int) last_occurrences
from server_log where ts between :FROM and :TO and level not in ('Information','Debug') and evt is not null
group by 1,2,3 order by level, n desc;

-- 있으면 내용까지 (예외 전문 포함)
select to_char(ts at time zone 'Asia/Seoul','HH24:MI:SS') kst, app, level, evt, src_method, user_id, data, left(exception, 400) exc
from server_log where ts between :FROM and :TO and level in ('Error','Fatal') order by ts limit 50;
```

## 3. LoadGen Error 를 묶어 세기

```sql
select level, evt, task_name, coalesce(data->>'reason', data->>'packetId', '') cause, count(*) n, count(distinct user_id) users,
       to_char(min(ts) at time zone 'Asia/Seoul','HH24:MI:SS') first_kst, to_char(max(ts) at time zone 'Asia/Seoul','HH24:MI:SS') last_kst
from loadgen_log where ts between :FROM and :TO and level in ('Error','Warning')
group by 1,2,3,4 order by level, n desc;
```

## 4. 분류 규칙 1 을 위한 표: 그 뒤 구간 안에서 시나리오를 끝낸 유저 수

```sql
with err as (
  select evt, task_name, coalesce(data->>'reason', data->>'packetId', '') cause, user_id, min(ts) first_ts
  from loadgen_log where ts between :FROM and :TO and level='Error' and user_id is not null group by 1,2,3,4),
cont as (
  select e.*,
    exists (select 1 from loadgen_log l where l.user_id=e.user_id and l.evt='scenario.end'
            and l.data->>'outcome'='EndScenario' and l.ts > e.first_ts and l.ts <= :TO) continued,
    exists (select 1 from loadgen_log l where l.user_id=e.user_id and l.evt='scenario.end'
            and l.data->>'outcome'='Failed' and l.ts >= e.first_ts and l.ts <= :TO) failed_after
  from err e)
select evt, task_name, cause, count(*) n, count(distinct user_id) users,
       sum(case when continued then 1 else 0 end) continued_users, sum(case when failed_after then 1 else 0 end) failed_users
from cont group by 1,2,3 order by n desc;
```

`n = users` 이고 `failed_users = 0` 이면 규칙 1(소음)입니다. `continued_users` 가 `users` 보다 조금 작은 것은 구간 끝에 아직 진행 중이던 유저이니 괜찮습니다. `failed_users = users` 이면 그 오류에서 멈춘 것(규칙 2 또는 3)입니다.

## 5. 실패율

```sql
select count(distinct user_id) filter (where evt='game.character_select') entered,
       count(*) filter (where evt='scenario.end' and data->>'outcome'='EndScenario') completed,
       count(*) filter (where evt='scenario.end' and data->>'outcome'='Failed') failed
from loadgen_log where ts between :FROM and :TO;

-- 실패를 마지막 태스크별로
select data->>'lastTask' last_task, count(*) n, to_char(min(ts) at time zone 'Asia/Seoul','HH24:MI:SS') first_kst
from loadgen_log where ts between :FROM and :TO and evt='scenario.end' and data->>'outcome'='Failed' group by 1 order by n desc;
```

## 6. `world.summary` 구간 값 (안정 구간)

```sql
with w as (select ts, data d from server_log where app='GameServer' and evt='world.summary' and ts between :SFROM and :STO)
select count(*) rows, sum((d->>'tickCount')::int) ticks,
  round(avg((d->>'tickAvgMs')::numeric),3) tick_avg_ms, max((d->>'tickMaxMs')::numeric) tick_max_ms,
  sum((d->>'tickOverBudget')::int) over_budget, round(avg((d->>'users')::numeric)) users_avg, max((d->>'users')::int) users_max,
  max((d->>'npcs')::int) npcs, max((d->>'objects')::int) objects_max, max((d->>'parallelDegree')::int) degree,
  round(avg((d->>'cpuCores')::numeric),3) cpu_cores, max((d->>'workingSetMB')::numeric) ws_mb, max((d->>'gcHeapMB')::numeric) heap_mb,
  sum((d->>'gcPauseMs')::numeric) gc_pause_ms, sum((d->>'gcGen0')::int) gen0, sum((d->>'gcGen1')::int) gen1, sum((d->>'gcGen2')::int) gen2,
  sum((d->>'syncPackets')::int) sync_packets, sum((d->>'syncObjects')::bigint) sync_objects, sum((d->>'crossedCells')::int) crossed_cells,
  sum((d->>'syncSerializeCpuMs')::numeric) serialize_cpu_ms, sum((d->>'syncBuildCpuMs')::numeric) build_cpu_ms,
  sum((d->>'pathFound')::int) path_found, sum((d->>'pathFailed')::int) path_failed, round(avg((d->>'pathAvgMs')::numeric),3) path_avg_ms,
  max((d->>'threadPoolPending')::int) tp_pending_max, max((d->>'threadPoolThreads')::int) tp_threads_max
from w;
```

안정 구간은 11절 질의로 한 방에 냅니다. 유저 흐름을 줄마다 보고 싶을 때만 아래를 씁니다.

```sql
select to_char(ts at time zone 'Asia/Seoul','HH24:MI:SS') kst, (data->>'users')::int users, (data->>'tickAvgMs')::numeric tick_avg
from server_log where app='GameServer' and evt='world.summary' and ts between :FROM and :TO order by ts;
```

## 7. 단계별 평균과 최대 (안정 구간)

```sql
with w as (select data d from server_log where app='GameServer' and evt='world.summary' and ts between :SFROM and :STO)
select k stage, round(avg(v::numeric),3) avg_ms, (select max((d->'stageMaxMs'->>k)::numeric) from w) max_ms
from w, jsonb_each_text(d->'stageAvgMs') as e(k, v) group by k order by avg_ms desc;
```

## 7.1 스레드풀 대기의 종류 (2026-09-23 이후 빌드)

`threadPoolPending` 은 2026-09-23 저녁 빌드부터 **구간 최대**(매 틱 표본)이고 그 전 빌드에서는 요약 순간의 값 하나였습니다. 같은 빌드부터 옆에 이런 칸이 더 있습니다. `threadPoolWork` 는 이 서버가 스레드풀에 넘긴 일의 구간 합(패킷 처리, 전송, 접속, 종료, 뷰어)이고 `threadPoolCompleted` 에서 그 합을 뺀 것이 런타임 몫(소켓 완료 콜백 등)입니다. `threadPoolPeak` 은 대기가 가장 컸던 틱에 그 틱 동안 들어온 것이라 "튈 때 무엇이 몰렸나" 를 바로 답합니다. `threadPoolWaitMaxMs` 는 빈 일감이 도는 데 걸린 시간이라 개수가 아니라 실제로 굶은 정도입니다.

```sql
select to_char(ts at time zone 'Asia/Seoul','HH24:MI:SS') kst,
       (data->>'threadPoolPending')::int pending_max, (data->>'threadPoolPendingTicks')::int ticks_nonzero,
       (data->>'threadPoolWaitMaxMs')::numeric wait_max_ms, (data->>'threadPoolWaitAvgMs')::numeric wait_avg_ms,
       (data->>'threadPoolCompleted')::int completed,
       data->'threadPoolWork' work, data->'threadPoolPeak' peak
from server_log where app='GameServer' and evt='world.summary' and ts between :FROM and :TO
  and (data->>'threadPoolPending')::int > 0 order by (data->>'threadPoolPending')::int desc limit 10;
```

읽는 법입니다. `peak.packets` 가 크면 그 틱에 패킷 수신이 몰린 것(로그인·이동 묶음), `peak.sends` 가 크면 브로드캐스트 전송이 몰린 것, `peak.connects`·`disconnects` 가 크면 접속이 몰린 것입니다. 셋 다 작은데 `pending` 만 크면 런타임 몫이니 `completed - (work 합)` 을 같이 적습니다. `wait_max_ms` 가 틱 예산의 10%(5ms) 안이면 개수가 튀어도 굶은 스레드는 없는 것입니다. 한가한 풀에서도 스레드를 깨우는 데 몇 ms 가 들어 0 은 나오지 않습니다. 이 칸들이 없는 줄은 옛 빌드이니 "종류 못 읽음" 으로 적습니다.

## 7.2 스레드풀 합: 종류별 비율과 5ms 를 넘긴 구간 수

7.1 이 정점 틱 몇 개를 보는 것이라면 이것은 구간 전체입니다. 전송 비율(`sends / completed`)이 `threadpool_sends_ratio`, 5ms 를 넘긴 줄 수가 `threadpool_rows_wait_over_5ms` 로 결과 머리에 갑니다.

```sql
with w as (select data d from server_log where app='GameServer' and evt='world.summary' and ts between :FROM and :TO)
select count(*) rows, sum((d->>'threadPoolCompleted')::bigint) completed,
  sum((d->'threadPoolWork'->>'packets')::bigint) packets, sum((d->'threadPoolWork'->>'sends')::bigint) sends,
  sum((d->'threadPoolWork'->>'connects')::bigint) connects, sum((d->'threadPoolWork'->>'disconnects')::bigint) disconnects, sum((d->'threadPoolWork'->>'viewer')::bigint) viewer,
  max((d->>'threadPoolWaitMaxMs')::numeric) wait_max_ms, round(avg((d->>'threadPoolWaitAvgMs')::numeric),3) wait_avg_ms,
  round(avg((d->>'threadPoolPending')::numeric)) pending_avg, count(*) filter (where (d->>'threadPoolPending')::int>0) pending_rows,
  count(*) filter (where (d->>'threadPoolWaitMaxMs')::numeric>5) rows_wait_over5
from w;
```

2026-09-23 #30 과 #31 에서 전송이 95% 였습니다. 그 아래로 내려가면 무엇이 늘었는지 `packets`, `connects` 를 봅니다. `completed` 에서 넷의 합을 뺀 것이 런타임 몫입니다. **`send.inline` 이 켜진 빌드(2026-09-29 부터 부하 환경)에서는 `sends` 가 스레드풀 작업이 아닙니다.** 보내는 스레드가 소켓까지 바로 쓰므로 `sends` 는 보낸 횟수일 뿐이고 `completed` 보다 클 수 있습니다. 그 빌드에서는 전송 비율을 계산하지 않고 "인라인 전송" 이라고 적습니다. 서버 기동 로그 `config.loaded` 의 component `send` 로 켜졌는지 봅니다. **`send.dedicatedThread` 가 켜진 빌드에서는 `data->'sendWorker'` 를 읽습니다.** `waitAvgMs`·`waitMaxMs` 가 전송 줄에서 클라이언트가 기다린 시간(스레드풀 대기를 대신하는 값), `queueMax` 가 줄의 깊이, `sent` 가 보낸 수입니다. 5ms 문턱은 같이 씁니다.

```sql
with w as (select data d from server_log where app='GameServer' and evt='world.summary' and ts between :SFROM and :STO)
select count(*) rows, sum((d->'sendWorker'->>'sent')::bigint) sent, round(avg((d->'sendWorker'->>'waitAvgMs')::numeric),3) wait_avg_ms,
  max((d->'sendWorker'->>'waitMaxMs')::numeric) wait_max_ms, max((d->'sendWorker'->>'queueMax')::int) queue_max,
  count(*) filter (where (d->'sendWorker'->>'waitMaxMs')::numeric > 5) rows_wait_over5, sum((d->'sendWorker'->>'dropped')::int) dropped
from w where d ? 'sendWorker';
```

## 8. 시각을 나란히: 분 단위 실패와 서버가 튄 줄

```sql
select to_char(date_trunc('minute', ts) at time zone 'Asia/Seoul','HH24:MI') kst_min, count(*) fails
from loadgen_log where ts between :FROM and :TO and evt='task.fail' group by 1 order by 1;

select to_char(ts at time zone 'Asia/Seoul','HH24:MI:SS') kst, (data->>'threadPoolPending')::int tp_pending, (data->>'tickMaxMs')::numeric tick_max,
       (data->>'tickOverBudget')::int over_budget, (data->>'users')::int users, (data->'stageMaxMs'->>'8_sync')::numeric sync_max, (data->>'gcPauseMs')::numeric gc_ms
from server_log where app='GameServer' and evt='world.summary' and ts between :FROM and :TO
  and ((data->>'threadPoolPending')::int > 0 or (data->>'tickMaxMs')::numeric > 12 or (data->>'tickOverBudget')::int > 0) order by ts;
```

## 9. 실패 유저 한 명의 흐름 (구간 안에서만)

```sql
with u as (select user_id, ts from loadgen_log where ts between :FROM and :TO and evt='scenario.end' and data->>'outcome'='Failed' order by ts limit 1)
select to_char(l.ts at time zone 'Asia/Seoul','HH24:MI:SS.MS') kst, l.level, l.evt, l.task_name, l.data
from loadgen_log l, u where l.user_id=u.user_id and l.ts between :FROM and :TO order by l.ts;

-- 같은 유저를 서버 쪽에서 (user_id 는 서버에서 bigint 라 세션 키나 시각으로 맞춥니다)
select to_char(ts at time zone 'Asia/Seoul','HH24:MI:SS.MS') kst, app, level, evt, session_key, user_id, data
from server_log where ts between :FROM and :TO and evt is not null and evt not in ('world.summary') and session_key = :SESSION order by ts;
```

## 10. 로그가 아예 없을 때

```sql
select app, count(*) n, min(ts) first_ts, max(ts) last_ts from server_log where ts between :FROM and :TO group by 1;
select host, count(*) n from loadgen_log where ts between :FROM and :TO group by 1;
```

서버 줄이 없으면 게임 서버가 안 떠 있었거나 Vector 가 멈춘 것이고, LoadGen 줄이 없으면 에이전트가 LoadGen 을 못 띄운 것입니다. 허브의 에이전트별 출력([hub/hub.md](../../../hub/hub.md) 의 `show`)을 봅니다.

## 11. 안정 구간, 바닥 틱, 유저 0 의 작업 집합 (한 방에)

6단계의 첫 질의입니다. `:TARGET` 은 서버 기준 유저 수(`run.md` 의 `user_count_total`)입니다. 회차 앞뒤 30초를 더 읽어 유저 0 줄을 잡습니다. 결과의 `steady_from`, `steady_to` 를 `run.md` 의 `steady_utc` 에 적고 6, 7절의 `:SFROM`, `:STO` 로 씁니다. `idle_tick` 은 결과 머리의 `idle_tick_ms`, `idle_ws_mb` 는 회차끼리 작업 집합의 바닥을 견주는 값입니다.

```sql
with w as (select ts, (data->>'users')::int users, (data->>'tickAvgMs')::numeric tick, (data->>'workingSetMB')::numeric ws
           from server_log where app='GameServer' and evt='world.summary'
           and ts between :FROM::timestamptz - interval '30 seconds' and :TO::timestamptz + interval '30 seconds')
select count(*) rows,
  to_char(min(ts) filter (where users >= :TARGET * 0.9) at time zone 'UTC','YYYY-MM-DD"T"HH24:MI:SS"Z"') steady_from,
  to_char(max(ts) filter (where users >= :TARGET * 0.9) at time zone 'UTC','YYYY-MM-DD"T"HH24:MI:SS"Z"') steady_to,
  to_char(min(ts) filter (where users > 0) at time zone 'Asia/Seoul','HH24:MI:SS') first_user_kst,
  max(users) users_max,
  round(avg(tick) filter (where users=0),2) idle_tick, count(*) filter (where users=0) idle_rows,
  round(min(ws) filter (where users=0),1) idle_ws_mb
from w;
```

`steady_from` 이 비어 있으면 유저가 목표의 90% 에 닿지 못한 회차입니다. 그때는 유저 최대의 90% 로 다시 돌리고 결과 파일에 "목표 미달" 이라고 적습니다. `idle_rows` 가 0 이면 회차 앞뒤에 유저 0 줄이 없는 것이니(바로 이어 돈 회차) `idle_tick_ms` 는 null 입니다.

## 12. 5분 단위 추세 (길이 20분 이상인 회차)

긴 회차에서 값이 시간에 따라 흐르는지 봅니다. 틱과 8_sync 가 오르면 수명 문제, 작업 집합만 오르고 GC 힙이 평평하면 아직 돌려주지 않은 몫, 둘 다 오르면 누수 의심입니다. 결과 파일 6장에 "추세" 한 줄로 적고 머리의 `tick_trend_5min` 에 틱 값을 차례로 둡니다.

```sql
with w as (select ts, data d from server_log where app='GameServer' and evt='world.summary' and ts between :SFROM and :STO)
select to_char(date_trunc('hour', ts at time zone 'Asia/Seoul') + floor(extract(minute from ts at time zone 'Asia/Seoul')/5)*interval '5 min','HH24:MI') kst5, count(*) n,
  round(avg((d->>'tickAvgMs')::numeric),3) tick, round(avg((d->'stageAvgMs'->>'8_sync')::numeric),3) sync, round(avg((d->'stageAvgMs'->>'2_think')::numeric),3) think,
  round(avg((d->>'users')::numeric)) users, round(avg((d->>'cpuCores')::numeric),3) cpu,
  round(max((d->>'workingSetMB')::numeric)) ws_mb, round(avg((d->>'gcHeapMB')::numeric)) heap_mb, sum((d->>'gcGen2')::int) gen2,
  round(avg((d->>'syncPackets')::numeric)) packets_10s, round(avg((d->>'syncObjects')::numeric)) objects_10s,
  sum((d->>'pathFailed')::int) path_failed, round(avg((d->>'threadPoolWaitAvgMs')::numeric),2) tp_wait_ms
from w group by 1 order by 1;
```

2026-09-23 #31(30분)에서 틱은 4.25, 4.16, 4.20, 4.28, 4.03, 4.09ms 로 평평했고 작업 집합은 401 에서 415MB 로 올랐으며 GC 힙은 123 에서 129MB 였습니다.

## 13. 실패 유저의 입장 위치 (이동·접근 실패가 있을 때)

`MoveNear`, `MoveFar`, `ApproachNpc` 에서 멈춘 유저가 어디로 들어왔는지 봅니다. 가장자리 비율이 전체 유저와 다르면 자리 문제이고 같으면 자리가 아닙니다. `:TASKS` 는 `('MoveFar','MoveNear')` 처럼 마지막 태스크 목록입니다.

```sql
-- 실패 유저의 입장 위치
with f as (select user_id, ts from loadgen_log where ts between :FROM and :TO and evt='scenario.end' and data->>'outcome'='Failed' and data->>'lastTask' in :TASKS),
     s as (select l.user_id, (l.data->>'x')::numeric x, (l.data->>'y')::numeric y from loadgen_log l join f on f.user_id=l.user_id and l.ts between :FROM and f.ts where l.evt='game.character_select')
select count(*) n, count(*) filter (where x < 30 or x > 970 or y < 30 or y > 970) near_edge,
       round(avg(x)) avg_x, round(avg(y)) avg_y, min(x) min_x, max(x) max_x, min(y) min_y, max(y) max_y from s;

-- 전체 유저의 입장 위치 (견줄 값)
select count(*) n, count(*) filter (where x < 30 or x > 970 or y < 30 or y > 970) near_edge
from (select (data->>'x')::numeric x, (data->>'y')::numeric y from loadgen_log where ts between :FROM and :TO and evt='game.character_select') a;
```

## 14. 전투 시나리오: Hunt 시간 초과의 갈래 (2026-09-28 LoadGen 빌드부터)

`TaskAttackNpc` 가 잡지 못하고 끝날 때 `task.step` `hunt_end` 를 남깁니다. 시야에 몬스터가 없었는지, 타겟은 잡았는데 못 죽였는지, 거절만 받았는지를 가릅니다. #33 에서 62% / 22% / 16% 였습니다.

```sql
select case when (data->>'visibleNpcs')::int = 0 and (data->>'targetAcked')::boolean = false then '시야 없음'
            when (data->>'targetAcked')::boolean then '타겟 잡고 못 죽임'
            when (data->>'rejected')::int > 0 then '거절만' else '기타' end kind,
       count(*) n, round(avg((data->>'noCandidateTicks')::numeric)) nocand_avg,
       round(avg((data->>'rejected')::numeric),2) rejected_avg, round(avg((data->>'visibleNpcs')::numeric),1) visible_avg
from loadgen_log where ts between :FROM and :TO and evt='task.step' and data->>'step'='hunt_end' group by 1 order by n desc;

-- 처치 한 번에 걸린 시간과 거절 횟수
select count(*) n, round(avg((data->>'elapsedMs')::numeric)/1000,1) avg_s,
       percentile_cont(0.5) within group (order by (data->>'elapsedMs')::numeric)/1000 p50_s,
       percentile_cont(0.95) within group (order by (data->>'elapsedMs')::numeric)/1000 p95_s,
       round(avg((data->>'rejected')::numeric),2) rejected_avg
from loadgen_log where ts between :FROM and :TO and evt='game.kill';
```

옛 LoadGen 빌드에는 이 로그가 없으니 "갈래 못 읽음" 으로 적습니다.

입장 위치는 `game.character_select` 에만 있고 이동 목적지(`random_dest`)는 LoadGen 이 Debug 로만 남겨 로그 DB 에 오지 않습니다. 목적지가 필요하면 결과 파일의 `unread` 에 적습니다.


## 15. 50ms 를 넘은 처리의 원인 (`tick.slow`, 2026-10-15)

서버는 50ms 를 넘은 처리마다 `tick.slow`(Warning) 한 줄을 남깁니다. 처리 시간(`totalMs`)을 로직 스레드가 CPU 를 쓴 시간(`cpuMs`), GC 멈춤(`gcPauseMs`), 그 밖(`otherMs`, CPU 차례 대기와 단계 도우미 기다림)으로 나눈 값과 단계별 시간(`stages`)이 들어 있습니다. 회차 전체 구간(`:FROM`, `:TO`)으로 셉니다.

분류 규칙(정본)입니다. 위에서부터 먼저 맞는 것 하나입니다. #89~#93 보고서가 손으로 센 값과 같습니다(#91 42/21/9, #93 204/85/6 으로 확인).

| 분류 | 조건 | 뜻 |
|---|---|---|
| `unmeasured` | `cpuMs` 나 `otherMs` 가 음수 | 로직 스레드 CPU 시간을 못 읽음 |
| `gc` | GC 멈춤 > 처리 시간의 절반 | GC 가 주인 |
| `gc_mixed` | GC 멈춤 > 0 | GC 가 끼었지만 절반 이하 |
| `cpu_wait` | 그 밖 > 처리 시간의 절반 | GC 없이 CPU 차례를 기다림(또는 도우미를 기다림) |
| `cpu_work` | 나머지 | GC 없이 로직이 CPU 를 오래 씀 |

`wait_major` 는 GC 와 상관없이 그 밖이 절반을 넘은 수입니다. #88 설계 문서(`2026-10-13-event-driven-waits.md` 1.1)의 규칙이라 `gc_mixed` 와 겹칩니다.

```sql
-- 분류별 수와 평균
with t as (select (data->>'totalMs')::numeric total, (data->>'cpuMs')::numeric cpu, (data->>'gcPauseMs')::numeric gc, (data->>'otherMs')::numeric other
           from server_log where evt='tick.slow' and ts between :FROM and :TO),
     c as (select *, case when cpu < 0 or other < 0 then 'unmeasured' when gc > total / 2 then 'gc' when gc > 0 then 'gc_mixed'
                          when other > total / 2 then 'cpu_wait' else 'cpu_work' end cls from t)
select cls, count(*) n, count(*) filter (where other > total / 2) wait_major, round(avg(total),1) total_avg, round(max(total),1) total_max,
       round(avg(cpu),1) cpu_avg, round(avg(gc),1) gc_avg, round(avg(other),1) other_avg
from c group by cls order by n desc;

-- 넘은 처리마다 가장 길었던 단계
with t as (select data->'stages' st from server_log where evt='tick.slow' and ts between :FROM and :TO)
select top_stage, count(*) n
from (select (select k from jsonb_each_text(st) as e(k, v) order by v::numeric desc limit 1) top_stage from t) a
group by top_stage order by n desc;

-- 회차 전체의 50ms 초과(world.summary 합)와 tick.slow 줄 수. 줄이 모자라고 occurrences 가 5,000 에 닿았으면 상한에 걸린 것
with w as (select data d from server_log where app='GameServer' and evt='world.summary' and ts between :FROM and :TO)
select sum((d->>'tickOverBudget')::int) over_budget, sum((d->>'tickCount')::int) ticks, max((d->>'tickMaxMs')::numeric) tick_max_ms,
       (select count(*) from server_log where evt='tick.slow' and ts between :FROM and :TO) slow_rows,
       (select max((data->>'occurrences')::int) from server_log where evt='tick.slow' and ts between :FROM and :TO) slow_occurrences_max
from w;
```

읽는 법입니다.

- `cpu_wait` 가 많으면 로직 스레드가 CPU 를 다른 스레드에 빼앗긴 것입니다. 장비 측정([analysis/host.md](../../host.md))의 로직 스레드 %wait, 양보, 문맥 교환을 봅니다.
- `gc` 나 `gc_mixed` 가 많으면 할당 추적(gc-verbose)과 메모리 덤프를 봅니다.
- `cpu_work` 가 많으면 가장 길었던 단계의 일 자체가 큰 것입니다. 그 단계의 입력(동기화 객체 수, 객체 수)과 CPU 프로파일을 봅니다.
- `tick.slow` 는 프로세스당 5,000줄에서 멈추고 줄 번호(`occurrences`)는 프로세스가 끝날 때까지 쌓입니다. 같은 프로세스로 회차를 이어 돌리면 뒤 회차의 줄이 빠질 수 있습니다.
- 2026-10-12 이전 빌드에는 이 로그가 없습니다. 그때는 "원인 못 가름" 으로 적습니다.
- 수집 스크립트(`collect.js`)가 이 셋을 `slow_ticks`, `slow_stages`, `tick_window` 로 받고, `mkresult.js` 가 `pglog.md` 의 6.1 절과 `slow_*` 숫자로 씁니다.
