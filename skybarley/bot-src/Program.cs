using System.Reflection;
using System.Runtime.InteropServices;
using SkybarleyBot.Core;
using SkybarleyBot.Net;
using SkybarleyBot.Scenario;
using SkybarleyBot.Tasks;
using SkybarleyBot.User;

namespace SkybarleyBot;

/// <summary>
/// 하늘보리 부하 봇 진입점. 허브가 ./scripts/skybarley/bot/skybarley-bot --user_count=N ... 으로 띄우고 길이가 지나면 끊습니다.
/// 설정, 시나리오, 사전은 작업 폴더가 아니라 실행 파일 폴더에서 읽습니다(허브의 작업 폴더가 달라도 돌게).
/// </summary>
public static class Program
{
    private static readonly ManualResetEventSlim Stop = new(false);
    private static int _stopped;

    public static int Main(string[] args)
    {
        string baseDir = AppContext.BaseDirectory;
        string host = Environment.MachineName;
        string hostTag = host.Length >= 3 ? host[^3..] : host;

        BotConfig cfg;
        ScenarioDef scenario;
        try
        {
            cfg = BotConfig.Load(baseDir, args);
            BotLog.Init(cfg, host);
            PacketRegistry.Init();
            PacketCodec.Init(Path.Combine(baseDir, "Data", "sync-zstd-v1.dict"));
            scenario = ScenarioDef.Load(Path.Combine(baseDir, cfg.ScenarioPath), StepFactory.Exists);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("기동 실패: " + ex.Message);
            BotLog.Error("app.start_fail", new { message = ex.Message }, ex: ex);
            BotLog.CloseAndFlush();
            return 2;
        }

        Metrics.Init(cfg, host);
        LoginApi.Init(cfg);

        var asm = Assembly.GetExecutingAssembly();
        string build = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
        string builtAt = File.GetLastWriteTimeUtc(Environment.ProcessPath ?? asm.Location).ToString("o");
        BotLog.Info("app.start", new { environment = "load", section = (string?)null, buildVersion = build, builtAt, bot = "skybarley-bot" });
        BotLog.Info("config.loaded", new
        {
            source = "final",
            user_count = cfg.UserCount,
            scenario_path = cfg.ScenarioPath,
            rampup_step = cfg.RampupStep,
            rampup_interval = cfg.RampupInterval,
            duration_min = cfg.DurationMin,
            user_prefix = cfg.UserPrefix,
            runner_loop = cfg.RunnerLoop,
            login_addr = cfg.LoginAddr,
            world_id = cfg.WorldId,
            workers = Environment.ProcessorCount * 2,
        });
        if (cfg.Overrides.Count > 0)
            BotLog.Info("config.loaded", new { source = "args", values = cfg.Overrides });

        using var term = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx => { ctx.Cancel = true; Stop.Set(); });
        using var intr = PosixSignalRegistration.Create(PosixSignal.SIGINT, ctx => { ctx.Cancel = true; Stop.Set(); });
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Shutdown("process_exit");

        LogicWorkers.Init(Environment.ProcessorCount * 2);
        RunnerManager.Start(cfg, scenario, hostTag);

        Stop.Wait();
        Shutdown("signal");
        return 0;
    }

    private static void Shutdown(string cause)
    {
        if (Interlocked.Exchange(ref _stopped, 1) == 1) return;
        BotLog.Info("app.stop", new { cause });
        Metrics.Shutdown();
        BotLog.CloseAndFlush();
    }
}
