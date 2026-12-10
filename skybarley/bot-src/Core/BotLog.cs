using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace SkybarleyBot.Core;

/// <summary>
/// 관측 계약 3장의 로그. 한 줄에 이벤트 하나, 이벤트 이름은 evt, 내용은 data(JSON).
/// 줄마다 host, pid 를 붙이고 유저 줄에는 userId, runnerSeq, taskName, taskRunId 를 붙입니다.
/// Vector(/loadgen 경로)가 이 속성들을 loadgen_log 의 칸으로 옮깁니다.
/// 비동기 싱크(Seq 싱크의 배치 큐)로 보내므로 받기 경로에서 파일을 쓰지 않습니다.
/// </summary>
public static class BotLog
{
    private static Logger _logger = new LoggerConfiguration().CreateLogger();

    public static void Init(BotConfig cfg, string host)
    {
        var level = Enum.TryParse<LogEventLevel>(cfg.LogMinimumLevel, out var l) ? l : LogEventLevel.Information;
        var lc = new LoggerConfiguration()
            .MinimumLevel.Is(level)
            .Enrich.WithProperty("host", host)
            .Enrich.WithProperty("pid", Environment.ProcessId.ToString());

        if (!string.IsNullOrWhiteSpace(cfg.LogUrl))
            lc = lc.WriteTo.Seq(cfg.LogUrl, apiKey: string.IsNullOrEmpty(cfg.LogApiKey) ? null : cfg.LogApiKey,
                period: TimeSpan.FromSeconds(2), batchPostingLimit: 1000, queueSizeLimit: 100_000);
        if (cfg.LogConsole)
            lc = lc.WriteTo.Console(outputTemplate: "{Timestamp:HH:mm:ss.fff} {Level:u3} {evt} {userId} {taskName} {data}{NewLine}{Exception}");
        else
            lc = lc.WriteTo.Console(restrictedToMinimumLevel: LogEventLevel.Error,
                outputTemplate: "{Timestamp:HH:mm:ss.fff} {Level:u3} {evt} {data}{NewLine}{Exception}");

        _logger = lc.CreateLogger();
    }

    public static void Info(string evt, object? data = null, IUserLogContext? u = null) => Write(LogEventLevel.Information, evt, data, u, null);
    public static void Warn(string evt, object? data = null, IUserLogContext? u = null) => Write(LogEventLevel.Warning, evt, data, u, null);
    public static void Error(string evt, object? data = null, IUserLogContext? u = null, Exception? ex = null) => Write(LogEventLevel.Error, evt, data, u, ex);
    public static void Debug(string evt, object? data = null, IUserLogContext? u = null) => Write(LogEventLevel.Debug, evt, data, u, null);

    public static void Write(LogEventLevel level, string evt, object? data, IUserLogContext? u, Exception? ex)
    {
        if (!_logger.IsEnabled(level)) return;
        ILogger log = _logger;
        if (u != null)
        {
            log = log.ForContext("userId", u.UserName).ForContext("runnerSeq", u.Seq);
            if (u.CurrentTaskName != null)
                log = log.ForContext("taskName", u.CurrentTaskName).ForContext("taskRunId", u.CurrentTaskRunId);
        }
        log.Write(level, ex, "{evt} {@data}", evt, data ?? new { });
    }

    public static void CloseAndFlush() => _logger.Dispose();
}

/// <summary>로그 줄에 붙일 유저 정보.</summary>
public interface IUserLogContext
{
    string UserName { get; }
    int Seq { get; }
    string? CurrentTaskName { get; }
    int CurrentTaskRunId { get; }
}
