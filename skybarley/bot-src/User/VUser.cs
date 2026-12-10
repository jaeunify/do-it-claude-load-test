using System.Diagnostics;
using Packet;
using SkybarleyBot.Core;
using SkybarleyBot.Net;
using SkybarleyBot.Scenario;
using SkybarleyBot.Tasks;

namespace SkybarleyBot.User;

/// <summary>
/// 가상 유저 한 명. 상태는 모두 이 유저의 워커(LogicWorkers.Get(Seq))만 만집니다.
/// 다른 스레드(IO, HTTP 완료)는 Worker.Enqueue 로 일을 넣기만 합니다(설계도 2.4, 2.5).
/// 응답은 패킷 종류별 대기열에 보낸 순서대로 짝짓고, 단계가 끝나면 그 단계의 짝을 지웁니다.
/// </summary>
public sealed class VUser : IUserLogContext
{
    private readonly ScenarioDef _scenario;
    private readonly BotConfig _cfg;
    private readonly Dictionary<int, LinkedList<(StepTask Owner, Action<object> Callback)>> _expects = new();
    private readonly Dictionary<int, Action<object>> _handlers = new();
    private readonly Dictionary<int, int> _noHandlerCount = new();
    private readonly List<(PeriodicTask Task, int IntervalMs, long Next)> _periodic = new();
    private StepTask? _current;
    private int _taskRunSeq;
    private int _alive;

    public int Seq { get; }
    public string UserName { get; }
    public MessageWorker Worker { get; }
    public BotConfig Config => _cfg;
    public bool Alive => Volatile.Read(ref _alive) == 1;
    public string? CurrentTaskName => _current?.Name;
    public int CurrentTaskRunId => _current?.RunId ?? 0;

    // 게임 상태(설계도 7.1 마지막 줄)
    public long UserId { get; set; }
    public string SessionKey { get; set; } = "";
    public string GameHost { get; set; } = "";
    public int GamePort { get; set; }
    public TcpConnection? Conn { get; set; }
    public bool TcpLoggedIn { get; set; }
    public long CharacterId { get; set; }
    public long MyObjectId { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public long LastMoveTicks { get; set; }

    // 핑
    public int PingSeq { get; set; }
    public long PingSentTicks { get; set; }
    public bool PingOutstanding { get; set; }

    public VUser(int seq, string userName, ScenarioDef scenario, BotConfig cfg)
    {
        Seq = seq;
        UserName = userName;
        _scenario = scenario;
        _cfg = cfg;
        Worker = LogicWorkers.Get(seq);
        RegisterHandlers();
    }

    /// <summary>ProcessTimer 스레드에서 부릅니다. 첫 갱신을 워커에 넣는 순간부터는 워커만 만집니다(2.2).</summary>
    public void Start()
    {
        Volatile.Write(ref _alive, 1);
        long now = Stopwatch.GetTimestamp();
        foreach (var p in _scenario.PeriodicTasks)
            _periodic.Add((StepFactory.CreatePeriodic(p.ClassName), p.IntervalMs, now + p.IntervalMs * Stopwatch.Frequency / 1000));
        SetTask(_scenario.InitialTask);
        Metrics.Creation("create");
        Worker.Enqueue(ScheduleUpdate);
    }

    private void ScheduleUpdate()
    {
        Worker.AddTimer(_cfg.RunnerLoop, () =>
        {
            if (!Alive) return;
            try { Update(); }
            catch (Exception ex) { _current?.FailByException(ex); }
            finally { if (Alive) ScheduleUpdate(); }   // 예외가 나도 다음 갱신을 겁니다(10장 첫 결함을 옮기지 않음)
        });
    }

    /// <summary>갱신 한 번: 끝난 단계면 다음으로, 주기 태스크, 현재 단계(설계도 3.2).</summary>
    private void Update()
    {
        Debug.Assert(Worker.IsCurrent);
        if (_current != null && _current.State != StepState.Running)
        {
            string next = _current.Def.PickNext(_current.State == StepState.Succ);
            if (next == ScenarioDef.EndScenario || next == ScenarioDef.Failed)
            {
                End(next);
                return;
            }
            SetTask(next);
        }

        long now = Stopwatch.GetTimestamp();
        for (int i = 0; i < _periodic.Count; i++)
        {
            var p = _periodic[i];
            if (now < p.Next) continue;
            _periodic[i] = (p.Task, p.IntervalMs, now + p.IntervalMs * Stopwatch.Frequency / 1000);
            try { p.Task.Run(this); }
            catch (Exception ex) { BotLog.Error("internal.error", new { cause = "periodic", message = ex.Message }, this, ex); }
        }

        _current?.Update();
    }

    private void SetTask(string name)
    {
        var def = _scenario.ByName[name];
        var task = StepFactory.Create(def.ClassName);
        task.Bind(this, def, ++_taskRunSeq);
        _current = task;
    }

    private void End(string outcome)
    {
        BotLog.Info("scenario.end", new { outcome, lastTask = _current?.Name, failReason = _current?.FailReason }, this);
        Release();
    }

    /// <summary>주기 태스크(핑)를 다음 갱신에 바로 돌게 합니다. 그 뒤로는 원래 간격으로 돕니다. 이 유저의 워커에서만 부릅니다.</summary>
    public void RunPeriodicSoon()
    {
        for (int i = 0; i < _periodic.Count; i++)
            _periodic[i] = (_periodic[i].Task, _periodic[i].IntervalMs, 0);
    }

    /// <summary>유저를 내립니다. 이 유저의 워커에서만 부릅니다. 목록에서 지우는 일은 RunnerManager 가 합니다.</summary>
    public void Release()
    {
        if (Interlocked.Exchange(ref _alive, 0) == 0) return;
        Conn?.Close();
        TcpLoggedIn = false;
        _expects.Clear();
        Metrics.Creation("delete");
    }

    // ── 보내기와 받기 ───────────────────────────────────────────────

    public void Send<T>(T message) where T : class
    {
        int id = PacketRegistry.IdOf<T>();
        if (Conn == null)
        {
            BotLog.Error("tcp.disconnect", new { cause = "not_connected", packetId = id }, this);
            return;
        }
        Conn.Send(id, PacketCodec.Encode(id, message));
    }

    /// <summary>요청을 보내고 응답 TRes 를 기다립니다. 응답은 이 유저의 워커에서 owner 가 살아 있을 때만 부릅니다.</summary>
    public void SendAndExpect<TReq, TRes>(StepTask owner, TReq request, Action<TRes> onResponse) where TReq : class where TRes : class
    {
        Expect(owner, onResponse);
        Send(request);
    }

    public void Expect<TRes>(StepTask owner, Action<TRes> onResponse) where TRes : class
    {
        int id = PacketRegistry.IdOf<TRes>();
        if (!_expects.TryGetValue(id, out var list)) _expects[id] = list = new();
        list.AddLast((owner, o => onResponse((TRes)o)));
    }

    public void ForgetExpectations(StepTask owner)
    {
        foreach (var list in _expects.Values)
        {
            var node = list.First;
            while (node != null)
            {
                var nextNode = node.Next;
                if (ReferenceEquals(node.Value.Owner, owner)) list.Remove(node);
                node = nextNode;
            }
        }
    }

    /// <summary>비동기 일(HTTP, 연결)의 결과를 이 유저의 워커로 되돌립니다. owner 가 끝났으면 버립니다.</summary>
    public void Await<T>(StepTask owner, Task<T> task, Action<T> onDone)
    {
        task.ContinueWith(t => Worker.Enqueue(() =>
        {
            if (!owner.IsActive) return;
            if (t.IsFaulted) { owner.FailByException(t.Exception!.GetBaseException()); return; }
            try { onDone(t.Result); }
            catch (Exception ex) { owner.FailByException(ex); }
        }), TaskScheduler.Default);
    }

    // IO 스레드에서 부릅니다. 워커로 넘기기만 합니다.
    public void OnPacketFromIo(int id, object msg) => Worker.Enqueue(() => Dispatch(id, msg));
    public void OnNoTypeFromIo(int id) => Worker.Enqueue(() => NoHandler(id));
    public void OnClosedFromIo() => Worker.Enqueue(() => TcpLoggedIn = false);

    private void Dispatch(int id, object msg)
    {
        if (!Alive) return;
        if (_expects.TryGetValue(id, out var list) && list.First != null)
        {
            var (owner, cb) = list.First.Value;
            list.RemoveFirst();
            if (!owner.IsActive) return;
            try { cb(msg); }
            catch (Exception ex) { owner.FailByException(ex); }
            return;
        }
        if (_handlers.TryGetValue(id, out var h))
        {
            h(msg);
            return;
        }
        // 응답인데 기다리는 단계가 없으면 늦게 온 응답입니다(시간 초과 뒤). 처리 함수 없음으로 세지 않습니다.
        if (msg.GetType().Name.EndsWith("Response")) return;
        NoHandler(id);
    }

    private void NoHandler(int id)
    {
        _noHandlerCount.TryGetValue(id, out int n);
        _noHandlerCount[id] = ++n;
        if (n == 1 || n % 1000 == 0)
            BotLog.Error("tcp.no_handler", new { packetId = id, droppedCount = n }, this);
    }

    /// <summary>서버가 요청 없이 보내는 패킷(서버 알림 6종). 위치만 반영하고 나머지는 받아 버립니다.</summary>
    private void RegisterHandlers()
    {
        _handlers[PacketRegistry.IdOf<SCSyncNotification>()] = o =>
        {
            var sync = (SCSyncNotification)o;
            if (MyObjectId == 0) return;
            foreach (var obj in sync.Objects)
            {
                if (obj.ObjectId != MyObjectId || obj.Position == null) continue;
                X = obj.Position.PosX;
                Y = obj.Position.PosY;
                LastMoveTicks = Stopwatch.GetTimestamp();
            }
        };
        _handlers[PacketRegistry.IdOf<SCPongResponse>()] = o => PingTask.OnPong(this, (SCPongResponse)o);
        _handlers[PacketRegistry.IdOf<SCFieldEnterNotification>()] = _ => { };
        _handlers[PacketRegistry.IdOf<SCFieldLeaveNotification>()] = _ => { };
        _handlers[PacketRegistry.IdOf<SCAttackNotification>()] = _ => { };
        _handlers[PacketRegistry.IdOf<SCKillRewardNotification>()] = _ => { };
        _handlers[PacketRegistry.IdOf<SCTargetLostNotification>()] = _ => { };
    }
}
