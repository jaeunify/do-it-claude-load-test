using System.Collections.Concurrent;
using System.Diagnostics;

namespace SkybarleyBot.Core;

/// <summary>
/// 워커 스레드 하나. 일 큐(넣는 쪽 여럿, 꺼내는 쪽 이 워커)와 이 워커만 만지는 예약 힙으로 돕니다.
/// 설계도 2.3, 2.7 의 MessageWorker 와 같은 모양입니다. 유저 상태는 그 유저가 고정된 워커만 만집니다(2.5).
/// </summary>
public sealed class MessageWorker
{
    private const int MaxActionsPerPass = 4096;

    private readonly ConcurrentQueue<Action> _actions = new();
    private readonly ConcurrentQueue<(long Due, Action Action)> _newTimers = new();
    private readonly PriorityQueue<Action, long> _timers = new();   // 이 워커만 만집니다
    private readonly SemaphoreSlim _signal = new(0);
    private readonly Thread _thread;
    private int _sleeping;
    private long _timerRuns;

    public string Name { get; }

    public MessageWorker(string name)
    {
        Name = name;
        _thread = new Thread(Loop) { Name = name, IsBackground = true };
        _thread.Start();
    }

    /// <summary>지금 스레드가 이 워커인지. 유저 상태를 고치는 곳에서 디버그 검사로 씁니다(2.6).</summary>
    public bool IsCurrent => Thread.CurrentThread == _thread;

    public void Enqueue(Action action)
    {
        _actions.Enqueue(action);
        Wake();
    }

    /// <summary>delayMs 뒤 한 번 돕니다. 갱신이 끝난 뒤 다음 갱신을 거는 데 씁니다(2.5).</summary>
    public void AddTimer(long delayMs, Action action)
    {
        if (delayMs <= 0) { Enqueue(action); return; }
        _newTimers.Enqueue((Stopwatch.GetTimestamp() + delayMs * Stopwatch.Frequency / 1000, action));
        Wake();
    }

    /// <summary>func 가 false 를 돌려줄 때까지 돈 뒤 같은 간격으로 다시 겁니다.</summary>
    public void AddPeriodicTimer(long intervalMs, Func<bool> func)
    {
        void Tick()
        {
            bool again = true;
            try { again = func(); }
            finally { if (again) AddTimer(intervalMs, Tick); }
        }
        AddTimer(intervalMs, Tick);
    }

    private void Wake()
    {
        if (Volatile.Read(ref _sleeping) == 1 && Interlocked.Exchange(ref _sleeping, 0) == 1)
            _signal.Release();
    }

    private void Loop()
    {
        while (true)
        {
            while (_newTimers.TryDequeue(out var t)) _timers.Enqueue(t.Action, t.Due);

            for (int i = 0; i < MaxActionsPerPass && _actions.TryDequeue(out var action); i++)
                Run(action);

            long now = Stopwatch.GetTimestamp();
            while (_timers.TryPeek(out var timer, out long due) && due <= now)
            {
                _timers.Dequeue();
                if ((++_timerRuns & 63) == 0)
                    Metrics.RecordJitter((now - due) * 1000.0 / Stopwatch.Frequency);
                Run(timer);
            }

            if (!_actions.IsEmpty || !_newTimers.IsEmpty) continue;

            int waitMs = Timeout.Infinite;
            if (_timers.TryPeek(out _, out long next))
            {
                long left = next - Stopwatch.GetTimestamp();
                if (left <= 0) continue;
                waitMs = (int)Math.Max(1, left * 1000 / Stopwatch.Frequency);
            }

            Interlocked.Exchange(ref _sleeping, 1);
            if (!_actions.IsEmpty || !_newTimers.IsEmpty)
            {
                Interlocked.Exchange(ref _sleeping, 0);
                continue;
            }
            _signal.Wait(waitMs);
            Interlocked.Exchange(ref _sleeping, 0);
        }
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) { BotLog.Error("internal.error", new { worker = Name, cause = "worker_action" }, ex: ex); }
    }
}

/// <summary>유저 워커 묶음. CPU 수의 2배를 두고 유저 번호로 하나에 고정합니다(2.1, 2.5).</summary>
public static class LogicWorkers
{
    private static MessageWorker[] _workers = [];

    public static int Count => _workers.Length;

    public static void Init(int count)
    {
        _workers = new MessageWorker[count];
        for (int i = 0; i < count; i++) _workers[i] = new MessageWorker("LogicWorker-" + i);
    }

    public static MessageWorker Get(int key) => _workers[Math.Abs(key) % _workers.Length];
}

/// <summary>램프업과 집계처럼 유저에 속하지 않는 전역 일을 한 스레드에 모읍니다(2.5 마지막 두 줄, 2.8).</summary>
public static class ProcessTimer
{
    public static readonly MessageWorker Worker = new("ProcessTimer");
}
