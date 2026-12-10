using SkybarleyBot.Core;
using SkybarleyBot.Scenario;

namespace SkybarleyBot.User;

/// <summary>
/// 램프업과 유지(설계도 4장). 유저 목록과 수는 ProcessTimer 워커만 만집니다.
/// rampup_interval 마다 끝난 유저를 걷고 user_count 에 모자란 만큼 최대 rampup_step 명을 만듭니다.
/// duration_min 이 지나면 새로 만들기만 멈추고 걷기는 계속해, 동시 유저 수가 끝난 유저를 세지 않게 합니다
/// (10장 둘째 결함을 옮기지 않음). 프로세스는 밖(허브)이 끊습니다.
/// </summary>
public static class RunnerManager
{
    private static readonly List<VUser> Users = new();
    private static int _seq;
    private static int _created;
    private static DateTime _createUntilUtc;
    private static BotConfig _cfg = null!;
    private static ScenarioDef _scenario = null!;
    private static string _hostTag = "";

    public static void Start(BotConfig cfg, ScenarioDef scenario, string hostTag)
    {
        _cfg = cfg;
        _scenario = scenario;
        _hostTag = hostTag;
        _createUntilUtc = DateTime.UtcNow.AddMinutes(cfg.DurationMin);

        ProcessTimer.Worker.Enqueue(() => Ramp());
        ProcessTimer.Worker.AddPeriodicTimer(cfg.RampupInterval, Ramp);
        ProcessTimer.Worker.AddPeriodicTimer(10_000, Stat);
    }

    private static bool Ramp()
    {
        Users.RemoveAll(u => !u.Alive);
        int running = Users.Count;
        if (DateTime.UtcNow < _createUntilUtc)
        {
            int make = Math.Min(_cfg.RampupStep, _cfg.UserCount - running);
            for (int i = 0; i < make; i++)
            {
                int seq = ++_seq;
                var u = new VUser(seq, $"{_cfg.UserPrefix}{_hostTag}_{seq}", _scenario, _cfg);
                Users.Add(u);
                _created++;
                u.Start();
            }
        }
        Metrics.SetActiveUsers(Users.Count);
        return true;
    }

    private static bool Stat()
    {
        int running = Users.Count(u => u.Alive);
        BotLog.Info("runner.stat", new { running, needed = _cfg.UserCount, created = _created, creating = DateTime.UtcNow < _createUntilUtc });
        return true;
    }
}
