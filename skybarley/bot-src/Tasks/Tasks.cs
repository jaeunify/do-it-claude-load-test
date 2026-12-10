using System.Diagnostics;
using System.Text;
using Packet;
using SkybarleyBot.Core;
using SkybarleyBot.Net;
using SkybarleyBot.Scenario;
using SkybarleyBot.User;

namespace SkybarleyBot.Tasks;

/// <summary>시나리오의 taskClass 이름(앞의 Task 를 뗀 것)으로 행동을 만듭니다.</summary>
public static class StepFactory
{
    private static readonly Dictionary<string, Func<StepTask>> Steps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Login"] = () => new LoginTask(),
        ["GameLogin"] = () => new GameLoginTask(),
        ["Character"] = () => new CharacterTask(),
        ["FieldEnter"] = () => new FieldEnterTask(),
        ["MoveRandom"] = () => new MoveRandomTask(),
    };

    private static readonly Dictionary<string, Func<PeriodicTask>> Periodics = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ping"] = () => new PingTask(),
    };

    public static bool Exists(string name) => Steps.ContainsKey(name) || Periodics.ContainsKey(name);
    public static StepTask Create(string name) => Steps[name]();
    public static PeriodicTask CreatePeriodic(string name) => Periodics[name]();
}

/// <summary>HTTP 로그인, 월드 목록, 월드 선택. 처음 보는 이름이면 서버가 계정을 만듭니다(비밀번호 없음).</summary>
public sealed class LoginTask : StepTask
{
    protected override void OnStart()
    {
        User.Await(this, LoginApi.Login(User.UserName, User), res =>
        {
            if (res == null) { Fail("http_login"); return; }
            if (res.Result != 0) { Fail("login_result_" + res.Result); return; }
            User.UserId = res.UserId;
            User.SessionKey = res.SessionKey;
            BotLog.Info("game.login_success", new { userId = res.UserId }, User);

            User.Await(this, LoginApi.WorldList(User), list =>
            {
                if (list == null) { Fail("http_world_list"); return; }
                int worldId = User.Config.WorldId;
                if (Array.IndexOf(list.WorldIds, worldId) < 0) { Fail("world_not_listed"); return; }

                User.Await(this, LoginApi.WorldSelect(User.UserId, User.SessionKey, worldId, User), sel =>
                {
                    if (sel == null) { Fail("http_world_select"); return; }
                    if (sel.Result != 0) { Fail("world_select_result_" + sel.Result); return; }
                    User.GameHost = sel.ServerHost;
                    User.GamePort = sel.ServerPort;
                    Succ();
                });
            });
        });
    }
}

/// <summary>게임 서버 TCP 연결과 TCP 로그인. 세션 키(GUID 문자열)의 UTF-8 바이트를 보냅니다. 토큰은 한 번만 쓸 수 있습니다.</summary>
public sealed class GameLoginTask : StepTask
{
    protected override void OnStart()
    {
        var u = User;
        var conn = new TcpConnection(u, u.OnPacketFromIo, u.OnNoTypeFromIo, u.OnClosedFromIo);
        u.Conn = conn;
        u.Await(this, conn.ConnectAsync(u.GameHost, u.GamePort, (int)(Def.TimeoutMs ?? 15000)), ok =>
        {
            if (!ok) { Fail("connect_fail"); return; }
            u.SendAndExpect<CSLoginRequest, SCLoginResponse>(this,
                new CSLoginRequest { UserId = u.UserId, SessionKey = Encoding.UTF8.GetBytes(u.SessionKey) },
                res =>
                {
                    if (res.ErrorCode != ErrorCode.Success) { Fail("tcp_login_" + res.ErrorCode); return; }
                    u.TcpLoggedIn = true;
                    // 첫 핑을 10초 기다리지 않고 다음 갱신에 바로 보냅니다(적합성 시험 C8, 이슈 I-1, #217).
                    u.RunPeriodicSoon();
                    Succ();
                });
        });
    }
}

/// <summary>캐릭터 목록, 없으면 생성(이름 c{userId}), 그다음 선택. 선택이 되면 game.character_select 를 남깁니다(계약 3.2 "게임에 들어감").</summary>
public sealed class CharacterTask : StepTask
{
    private bool _created;

    protected override void OnStart() => RequestList();

    private void RequestList()
    {
        User.SendAndExpect<CSCharacterListRequest, SCCharacterListResponse>(this, new CSCharacterListRequest(), res =>
        {
            if (res.ErrorCode != ErrorCode.Success) { Fail("char_list_" + res.ErrorCode); return; }
            if (res.Characters.Count > 0) { Select(res.Characters[0].CharacterId); return; }
            if (_created) { Fail("char_list_empty_after_create"); return; }
            Create();
        });
    }

    private void Create()
    {
        _created = true;
        User.SendAndExpect<CSCharacterCreateRequest, SCCharacterCreateResponse>(this,
            new CSCharacterCreateRequest { Name = "c" + User.UserId },
            res =>
            {
                if (res.ErrorCode == ErrorCode.Success && res.Character != null) { Select(res.Character.CharacterId); return; }
                if (res.ErrorCode == ErrorCode.CharacterFailNameDuplicate) { RequestList(); return; }
                Fail("char_create_" + res.ErrorCode);
            });
    }

    private void Select(long characterId)
    {
        User.SendAndExpect<CSCharacterSelectRequest, SCCharacterSelectResponse>(this,
            new CSCharacterSelectRequest { CharacterId = characterId },
            res =>
            {
                if (res.ErrorCode != ErrorCode.Success) { Fail("char_select_" + res.ErrorCode); return; }
                User.CharacterId = characterId;
                var p = res.Character?.Position;
                BotLog.Info("game.character_select", new { characterId, x = p?.PosX ?? 0, y = p?.PosY ?? 0 }, User);
                Succ();
            });
    }
}

/// <summary>필드 입장. 서버는 존과 위치 인자를 쓰지 않고 존 1, 저장 위치(부하 환경은 무작위)로 넣습니다. 응답의 player 가 내 객체입니다.</summary>
public sealed class FieldEnterTask : StepTask
{
    protected override void OnStart()
    {
        User.SendAndExpect<CSFieldEnterRequest, SCFieldEnterResponse>(this,
            new CSFieldEnterRequest { ZoneId = 1 },
            res =>
            {
                if (res.ErrorCode != ErrorCode.Success || res.Player == null) { Fail("field_enter_" + res.ErrorCode); return; }
                User.MyObjectId = res.Player.ObjectId;
                User.X = res.Player.Position?.PosX ?? 0;
                User.Y = res.Player.Position?.PosY ?? 0;
                User.LastMoveTicks = Stopwatch.GetTimestamp();
                BotLog.Info("game.field_enter", new { objectId = res.Player.ObjectId, x = User.X, y = User.Y, nearby = res.Objects.Count }, User);
                Succ();
            });
    }
}

/// <summary>
/// 무작위 이동 한 번. 지금 위치에서 radius 안의 목적지로 CSMoveRequest 를 보내고, 서버가 길을 찾아 옮겨 주는 것을
/// 동기화(SCSyncNotification)의 내 위치로 봅니다. 도착(arriveDist 안)이나 멈춤(stallMs 동안 위치 변화 없음)이면 성공입니다.
/// 걸을 수 없는 목적지(153)는 다른 목적지로 다시 고르고, maxInvalid 번 넘으면 실패입니다.
/// </summary>
public sealed class MoveRandomTask : StepTask
{
    private float _tx, _ty, _startDist;
    private int _invalid;
    private bool _accepted;
    private long _sentTicks, _acceptedTicks;

    protected override void OnStart() => PickAndSend();

    private void PickAndSend()
    {
        float radius = Def.Param("radius", 40f);
        float minX = Def.Param("minX", 5f), maxX = Def.Param("maxX", 995f);
        float minY = Def.Param("minY", 5f), maxY = Def.Param("maxY", 995f);
        _tx = Math.Clamp(User.X + (float)(Random.Shared.NextDouble() * 2 - 1) * radius, minX, maxX);
        _ty = Math.Clamp(User.Y + (float)(Random.Shared.NextDouble() * 2 - 1) * radius, minY, maxY);
        _startDist = Dist();
        _sentTicks = NowTicks;
        User.SendAndExpect<CSMoveRequest, SCMoveResponse>(this,
            new CSMoveRequest { Target = new SyncPosition { PosX = _tx, PosY = _ty } },
            res =>
            {
                if (res.ErrorCode == ErrorCode.Success)
                {
                    _accepted = true;
                    _acceptedTicks = NowTicks;
                    return;
                }
                if (res.ErrorCode == ErrorCode.MoveFailInvalidTarget && ++_invalid <= Def.Param("maxInvalid", 10))
                {
                    Metrics.Move("invalid_target");
                    PickAndSend();
                    return;
                }
                Fail("move_" + res.ErrorCode);
            });
    }

    protected override void OnUpdate()
    {
        if (!_accepted) return;
        float d = Dist();
        string? result = null;
        if (d <= Def.Param("arriveDist", 2.5f)) result = "arrived";
        else
        {
            long stall = Ms(Def.Param("stallMs", 4000));
            long lastMove = Math.Max(User.LastMoveTicks, _acceptedTicks);
            if (NowTicks - lastMove > stall) result = "stalled";
        }
        if (result == null) return;

        Metrics.Move(result);
        BotLog.Info("game.move", new { result, elapsedMs = (int)ElapsedMs(_sentTicks), startDist = _startDist, endDist = d, invalid = _invalid }, User);
        Succ();
    }

    private float Dist()
    {
        float dx = User.X - _tx, dy = User.Y - _ty;
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}

/// <summary>주기 핑. 앞 핑의 응답이 없으면 game.ping(pong_not_received)을 경고로 남깁니다. 왕복 시간은 ping_rtt 로 기록합니다.</summary>
public sealed class PingTask : PeriodicTask
{
    public override void Run(VUser u)
    {
        if (!u.TcpLoggedIn || u.Conn == null || !u.Conn.IsConnected) return;
        if (u.PingOutstanding)
            BotLog.Warn("game.ping", new { cause = "pong_not_received", sequence = u.PingSeq }, u);
        u.PingSeq++;
        u.PingSentTicks = Stopwatch.GetTimestamp();
        u.PingOutstanding = true;
        u.Send(new CSPingRequest { Sequence = u.PingSeq });
    }

    public static void OnPong(VUser u, SCPongResponse pong)
    {
        if (!u.PingOutstanding || pong.Sequence != u.PingSeq) return;
        u.PingOutstanding = false;
        Metrics.Ping((Stopwatch.GetTimestamp() - u.PingSentTicks) * 1000.0 / Stopwatch.Frequency);
    }
}
