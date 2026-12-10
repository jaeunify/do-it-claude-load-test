using System.Reflection;
using Packet;

namespace SkybarleyBot.Net;

/// <summary>
/// 패킷 번호와 메시지 클래스의 짝. 서버 PacketRegistry 와 같은 규칙입니다:
/// 클래스 이름이 Request, Response, Notification 으로 끝나면 앞의 CS 를 Cs, SC 를 Sc 로 바꿔 PacketProtocol 에서 찾습니다.
/// 짝이 없는 클래스는 보내지 않습니다(설계도 10장의 이름 짝 예외를 기동 때 막습니다).
/// </summary>
public static class PacketRegistry
{
    private static readonly Dictionary<Type, int> IdByType = new();
    private static readonly Dictionary<int, Type> TypeById = new();

    public static void Init()
    {
        var types = typeof(CSPingRequest).Assembly.GetTypes()
            .Where(t => t.Namespace == "Packet" && t.IsClass &&
                        (t.Name.EndsWith("Request") || t.Name.EndsWith("Response") || t.Name.EndsWith("Notification")));
        foreach (var t in types)
        {
            string name = t.Name;
            if (name.StartsWith("CS")) name = "Cs" + name[2..];
            else if (name.StartsWith("SC")) name = "Sc" + name[2..];
            if (!Enum.TryParse<PacketProtocol>(name, out var id)) continue;
            IdByType[t] = (int)id;
            TypeById[(int)id] = t;
        }
        if (!IdByType.ContainsKey(typeof(CSLoginRequest)) || !TypeById.ContainsKey((int)PacketProtocol.ScSyncNotification))
            throw new InvalidOperationException("패킷 번호 짝을 만들지 못했습니다. PacketProtocol 이름 규칙을 확인하세요");
    }

    public static int IdOf<T>() => IdByType.TryGetValue(typeof(T), out var id)
        ? id
        : throw new InvalidOperationException($"{typeof(T).Name} 의 패킷 번호가 없습니다");

    public static Type? TypeOf(int id) => TypeById.GetValueOrDefault(id);
}
