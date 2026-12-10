using System.Diagnostics.Metrics;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace SkybarleyBot.Core;

/// <summary>
/// 관측 계약 2장의 봇 지표. OTLP 로 Prometheus 에 1초마다 보냅니다.
/// job = service.name(LoadGen), instance = service.instance.id(장비 이름)이라 프로세스를 다시 띄워도 라벨이 같습니다.
/// 이름은 Prometheus 가 단위와 _total 을 붙여 계약 이름이 되게 정했습니다
/// (scenario_result → scenario_result_total, task_elapsed + ms → task_elapsed_milliseconds_bucket).
/// OTel 계기는 잠금 없이 원자 연산으로 더하므로 받기 경로에서 불러도 됩니다(2.5).
/// </summary>
public static class Metrics
{
    private static readonly Meter Meter = new("LoadGen");
    private static MeterProvider? _provider;

    private static readonly Counter<long> ScenarioResult = Meter.CreateCounter<long>("scenario_result");
    private static readonly Counter<long> ScenarioCreation = Meter.CreateCounter<long>("scenario_creation");
    private static readonly Histogram<double> TaskElapsed = Meter.CreateHistogram<double>("task_elapsed", unit: "ms");
    private static readonly Histogram<double> PingRtt = Meter.CreateHistogram<double>("ping_rtt", unit: "ms");
    private static readonly UpDownCounter<long> TaskRunning = Meter.CreateUpDownCounter<long>("task_running");
    private static readonly Counter<long> HttpRequests = Meter.CreateCounter<long>("http_requests");
    private static readonly Counter<long> HttpStatus = Meter.CreateCounter<long>("http_status");
    private static readonly Histogram<double> HttpLatency = Meter.CreateHistogram<double>("http_latency", unit: "ms");
    private static readonly Counter<long> GameMoves = Meter.CreateCounter<long>("game_moves");

    private static int _activeUsers;
    private static long _jitterMaxBits;   // 지난 내보내기 뒤 예약 지연 최대(ms, double 비트)

    public static void Init(BotConfig cfg, string host)
    {
        Meter.CreateObservableGauge("active_users", () => new Measurement<int>(Volatile.Read(ref _activeUsers),
            new KeyValuePair<string, object?>("label", "running")));
        Meter.CreateObservableGauge("timer_schedule_jitter_ms", () =>
            BitConverter.Int64BitsToDouble(Interlocked.Exchange(ref _jitterMaxBits, BitConverter.DoubleToInt64Bits(0))));

        if (string.IsNullOrWhiteSpace(cfg.MetricsEndpoint)) return;

        _provider = Sdk.CreateMeterProviderBuilder()
            .SetResourceBuilder(ResourceBuilder.CreateEmpty().AddService("LoadGen", serviceInstanceId: host, autoGenerateServiceInstanceId: false))
            .AddMeter("LoadGen")
            .AddView("task_elapsed", new ExplicitBucketHistogramConfiguration { Boundaries = [10, 50, 100, 250, 500, 1000, 2500, 5000, 10000, 20000, 30000, 60000] })
            .AddView("ping_rtt", new ExplicitBucketHistogramConfiguration { Boundaries = [1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000] })
            .AddView("http_latency", new ExplicitBucketHistogramConfiguration { Boundaries = [5, 10, 25, 50, 100, 250, 500, 1000, 2500, 5000, 10000] })
            .AddOtlpExporter((o, reader) =>
            {
                o.Endpoint = new Uri(cfg.MetricsEndpoint);
                o.Protocol = OtlpExportProtocol.HttpProtobuf;
                reader.PeriodicExportingMetricReaderOptions.ExportIntervalMilliseconds = cfg.MetricsIntervalMs;
                reader.TemporalityPreference = MetricReaderTemporalityPreference.Cumulative;
            })
            .Build();
    }

    public static void Shutdown() => _provider?.Dispose();

    public static void SetActiveUsers(int n) => Volatile.Write(ref _activeUsers, n);

    public static void RecordJitter(double ms)
    {
        while (true)
        {
            long cur = Interlocked.Read(ref _jitterMaxBits);
            if (BitConverter.Int64BitsToDouble(cur) >= ms) return;
            if (Interlocked.CompareExchange(ref _jitterMaxBits, BitConverter.DoubleToInt64Bits(ms), cur) == cur) return;
        }
    }

    /// <summary>label: succ, fail, timerover, moved. 시간 초과는 timerover 와 fail 에 함께 셉니다(계약 2장).</summary>
    public static void Result(string taskName, string label) =>
        ScenarioResult.Add(1, new("task_name", taskName), new("label", label));

    /// <summary>result: succ, fail, exception. 시간 초과도 fail 입니다.</summary>
    public static void Elapsed(string taskName, string result, double ms) =>
        TaskElapsed.Record(ms, new("task_name", taskName), new("result", result));

    public static void Running(string taskName, int delta) => TaskRunning.Add(delta, new KeyValuePair<string, object?>("task_name", taskName));
    public static void Creation(string kind) => ScenarioCreation.Add(1, new KeyValuePair<string, object?>("task_name", kind));
    public static void Ping(double ms) => PingRtt.Record(ms);
    public static void Move(string result) => GameMoves.Add(1, new KeyValuePair<string, object?>("result", result));

    public static void Http(string api, string result, int status, double ms)
    {
        HttpRequests.Add(1, new("api", api), new("result", result));
        if (status > 0) HttpStatus.Add(1, new("api", api), new("status", status.ToString()));
        HttpLatency.Record(ms, new KeyValuePair<string, object?>("api", api));
    }
}
