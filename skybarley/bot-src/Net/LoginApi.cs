using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using SkybarleyBot.Core;

namespace SkybarleyBot.Net;

/// <summary>
/// HTTP 로그인 서버(서버 LoginServer 의 LoginController, WorldController).
/// 서버 JSON 은 ASP.NET 기본(camelCase 출력, 대소문자 무시 입력, 열거형은 숫자)입니다.
/// HttpClient 는 프로세스에 하나만 두어 유저가 바뀔 때 쌓이지 않게 합니다(설계도 10장의 결함을 옮기지 않음).
/// </summary>
public static class LoginApi
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static HttpClient _http = new();
    private static int _timeoutMs;

    public static void Init(BotConfig cfg)
    {
        _timeoutMs = cfg.HttpTimeoutMs;
        _http = new HttpClient(new SocketsHttpHandler
        {
            MaxConnectionsPerServer = 256,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            ConnectTimeout = TimeSpan.FromMilliseconds(cfg.HttpTimeoutMs),
        })
        {
            BaseAddress = new Uri(cfg.LoginAddr.TrimEnd('/') + "/"),
            Timeout = Timeout.InfiniteTimeSpan,
        };
    }

    public sealed record LoginRes(int Result, long UserId, string SessionKey);
    public sealed record WorldListRes(int[] WorldIds);
    public sealed record WorldSelectRes(int Result, int WorldId, string ServerHost, int ServerPort);

    public static Task<LoginRes?> Login(string userName, IUserLogContext u) =>
        Post<LoginRes>("api/Login", new { userName }, u);

    public static Task<WorldListRes?> WorldList(IUserLogContext u) =>
        Post<WorldListRes>("api/World/list", new { }, u);

    public static Task<WorldSelectRes?> WorldSelect(long userId, string sessionKey, int worldId, IUserLogContext u) =>
        Post<WorldSelectRes>("api/World/select", new { userId, sessionKey, worldId }, u);

    /// <summary>실패면 http.error 나 http.timeout 을 Error 로 남기고 null 을 돌려줍니다(계약 3.2).</summary>
    private static async Task<T?> Post<T>(string api, object body, IUserLogContext u) where T : class
    {
        string reqId = Guid.NewGuid().ToString("N")[..8];
        var sw = Stopwatch.StartNew();
        using var cts = new CancellationTokenSource(_timeoutMs);
        int status = 0;
        try
        {
            using var res = await _http.PostAsJsonAsync(api, body, Json, cts.Token).ConfigureAwait(false);
            status = (int)res.StatusCode;
            if (!res.IsSuccessStatusCode)
            {
                Metrics.Http(api, "error", status, sw.Elapsed.TotalMilliseconds);
                BotLog.Error("http.error", new { api, reqId, cause = "status", status, errorType = "HttpStatus" }, u);
                return null;
            }
            var value = await res.Content.ReadFromJsonAsync<T>(Json, cts.Token).ConfigureAwait(false);
            Metrics.Http(api, value == null ? "error" : "ok", status, sw.Elapsed.TotalMilliseconds);
            if (value == null)
                BotLog.Error("http.error", new { api, reqId, cause = "empty_body", status, errorType = "EmptyBody" }, u);
            return value;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            Metrics.Http(api, "timeout", status, sw.Elapsed.TotalMilliseconds);
            BotLog.Error("http.timeout", new { api, reqId, timeoutMs = _timeoutMs }, u);
            return null;
        }
        catch (Exception ex)
        {
            Metrics.Http(api, "error", status, sw.Elapsed.TotalMilliseconds);
            BotLog.Error("http.error", new { api, reqId, cause = ex.Message, errorType = ex.GetType().Name }, u);
            return null;
        }
    }
}
