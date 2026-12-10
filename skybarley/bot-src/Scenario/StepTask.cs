using System.Diagnostics;
using SkybarleyBot.Core;
using SkybarleyBot.User;

namespace SkybarleyBot.Scenario;

public enum StepState { Running, Succ, Fail }

/// <summary>
/// 단계 하나의 수명(설계도 3.3). 모든 메서드는 그 유저의 워커에서만 돕니다.
/// 시간 초과 시각은 "시작 + 지연 + 제한"이고, 시간 초과는 task.timeout 과 task.fail(Timeover)을 남깁니다(계약 3.2 고정 값).
/// LoadGen 과 달리 OnStart 도 지연이 끝난 뒤 부릅니다.
/// </summary>
public abstract class StepTask
{
    public VUser User { get; private set; } = null!;
    public TaskDef Def { get; private set; } = null!;
    public int RunId { get; private set; }
    public StepState State { get; private set; } = StepState.Running;
    public string? FailReason { get; private set; }

    private long _startTicks;
    private long _delayUntil;
    private long _deadline;
    private bool _begun;
    private bool _onStartCalled;

    public string Name => Def.TaskName;
    public bool IsActive => State == StepState.Running && User.Alive;

    public void Bind(VUser user, TaskDef def, int runId)
    {
        User = user;
        Def = def;
        RunId = runId;
    }

    public void Update()
    {
        long now = Stopwatch.GetTimestamp();
        if (!_begun)
        {
            _begun = true;
            _startTicks = now;
            _delayUntil = now + Ms(Def.DelayMs ?? 0);
            _deadline = _delayUntil + Ms(Def.TimeoutMs ?? 60000);
            Metrics.Running(Name, +1);
        }
        if (State != StepState.Running) return;

        if (now > _deadline)
        {
            BotLog.Error("task.timeout", new { timeoutMs = Def.TimeoutMs }, User);
            Metrics.Result(Name, "timerover");
            Fail("Timeover");
            return;
        }
        if (now < _delayUntil) return;

        if (!_onStartCalled)
        {
            _onStartCalled = true;
            OnStart();
        }
        else
        {
            OnUpdate();
        }
    }

    protected abstract void OnStart();
    protected virtual void OnUpdate() { }

    protected void Succ()
    {
        if (State != StepState.Running) return;
        State = StepState.Succ;
        Metrics.Result(Name, "succ");
        Finish("succ");
    }

    protected void Fail(string reason)
    {
        if (State != StepState.Running) return;
        State = StepState.Fail;
        FailReason = reason;
        BotLog.Error("task.fail", new { reason }, User);
        Metrics.Result(Name, "fail");
        Finish("fail");
    }

    /// <summary>단계 코드에서 예외가 났을 때. 유저가 멈추지 않고 실패 흐름을 탑니다(설계도 10장 첫 줄을 옮기지 않음).</summary>
    public void FailByException(Exception ex)
    {
        if (State != StepState.Running) return;
        State = StepState.Fail;
        FailReason = "exception";
        BotLog.Error("task.fail", new { reason = "exception", message = ex.Message }, User, ex);
        Metrics.Result(Name, "fail");
        Finish("exception");
    }

    private void Finish(string result)
    {
        double ms = (Stopwatch.GetTimestamp() - _startTicks) * 1000.0 / Stopwatch.Frequency;
        Metrics.Elapsed(Name, result, ms);
        Metrics.Running(Name, -1);
        User.ForgetExpectations(this);   // 늦게 온 응답이 다음 단계 요청에 붙지 않게 짝을 지웁니다(2.5)
    }

    protected static long Ms(long ms) => ms * Stopwatch.Frequency / 1000;
    protected static long NowTicks => Stopwatch.GetTimestamp();
    protected static double ElapsedMs(long since) => (Stopwatch.GetTimestamp() - since) * 1000.0 / Stopwatch.Frequency;
}

/// <summary>주기 행동(핑). 유저가 살아 있는 동안 워커에서 돕니다.</summary>
public abstract class PeriodicTask
{
    public abstract void Run(VUser user);
}
