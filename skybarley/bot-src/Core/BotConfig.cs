using Microsoft.Extensions.Configuration;

namespace SkybarleyBot.Core;

/// <summary>
/// 부하 조건. appsettings.json 의 값을 명령줄 --키=값 이 덮습니다. 키 이름은 허브 인자와 같습니다(설계도 8.1).
/// 없는 키를 0 으로 조용히 읽던 결함(8.3)을 옮기지 않으려고, 필수 값이 비거나 0 이면 기동을 멈춥니다.
/// </summary>
public sealed class BotConfig
{
    public string LoginAddr { get; init; } = "";
    public int WorldId { get; init; }
    public string ScenarioPath { get; init; } = "";
    public int UserCount { get; init; }
    public string UserPrefix { get; init; } = "";
    public int RampupStep { get; init; }
    public int RampupInterval { get; init; }
    public int DurationMin { get; init; }
    public int RunnerLoop { get; init; }
    public int HttpTimeoutMs { get; init; }

    public string MetricsEndpoint { get; init; } = "";
    public int MetricsIntervalMs { get; init; }
    public string LogUrl { get; init; } = "";
    public string LogApiKey { get; init; } = "";
    public string LogMinimumLevel { get; init; } = "Information";
    public bool LogConsole { get; init; }

    /// <summary>명령줄로 덮은 키. config.loaded 의 source=args 에 남깁니다.</summary>
    public Dictionary<string, string> Overrides { get; init; } = new();

    public static BotConfig Load(string baseDir, string[] args)
    {
        var root = new ConfigurationBuilder()
            .SetBasePath(baseDir)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.secret.json", optional: true)   // 배포 때 넣는 로그 수집 키. git 에 올리지 않습니다
            .AddCommandLine(args)
            .Build();

        var overrides = new Dictionary<string, string>();
        foreach (var a in args)
        {
            if (!a.StartsWith("--")) continue;
            int eq = a.IndexOf('=');
            if (eq > 2) overrides[a[2..eq]] = a[(eq + 1)..];
        }

        var cfg = new BotConfig
        {
            LoginAddr = root["login_addr"] ?? "",
            WorldId = Int(root, "world_id"),
            ScenarioPath = root["scenario_path"] ?? "",
            UserCount = Int(root, "user_count"),
            UserPrefix = root["user_prefix"] ?? "",
            RampupStep = Int(root, "rampup_step"),
            RampupInterval = Int(root, "rampup_interval"),
            DurationMin = Int(root, "duration_min"),
            RunnerLoop = Int(root, "runner_loop"),
            HttpTimeoutMs = Int(root, "http_timeout_ms"),
            MetricsEndpoint = root["Telemetry:MetricsEndpoint"] ?? "",
            MetricsIntervalMs = Int(root, "Telemetry:MetricsIntervalMs"),
            LogUrl = root["Telemetry:LogUrl"] ?? "",
            LogApiKey = root["Telemetry:LogApiKey"] ?? "",
            LogMinimumLevel = root["Telemetry:MinimumLevel"] ?? "Information",
            LogConsole = bool.TryParse(root["Telemetry:Console"], out var c) && c,
            Overrides = overrides,
        };
        cfg.Validate();
        return cfg;
    }

    private static int Int(IConfiguration c, string key)
    {
        var s = c[key];
        if (string.IsNullOrWhiteSpace(s)) return 0;
        if (!int.TryParse(s, out var v)) throw new InvalidOperationException($"설정 {key}={s} 는 정수가 아닙니다");
        return v;
    }

    private void Validate()
    {
        var bad = new List<string>();
        if (string.IsNullOrWhiteSpace(LoginAddr)) bad.Add("login_addr");
        if (WorldId <= 0) bad.Add("world_id");
        if (string.IsNullOrWhiteSpace(ScenarioPath)) bad.Add("scenario_path");
        if (UserCount <= 0) bad.Add("user_count");
        if (string.IsNullOrWhiteSpace(UserPrefix)) bad.Add("user_prefix");
        if (RampupStep <= 0) bad.Add("rampup_step");
        if (RampupInterval <= 0) bad.Add("rampup_interval");
        if (DurationMin <= 0) bad.Add("duration_min");
        if (RunnerLoop <= 0) bad.Add("runner_loop");
        if (HttpTimeoutMs <= 0) bad.Add("http_timeout_ms");
        if (MetricsIntervalMs <= 0) bad.Add("Telemetry:MetricsIntervalMs");
        if (bad.Count > 0) throw new InvalidOperationException("설정이 비었거나 0 입니다: " + string.Join(", ", bad));
    }
}
