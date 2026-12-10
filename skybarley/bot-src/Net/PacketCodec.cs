using System.Buffers.Binary;
using System.IO.Compression;
using ProtoBuf.Meta;
using ZstdSharp;
using ZstdSharp.Unsafe;

namespace SkybarleyBot.Net;

/// <summary>
/// TCP 틀(서버 PacketHeader, PacketProcessor, SyncCompression 과 같은 모양).
/// 헤더 5바이트 리틀 엔디언: 전체 크기(ushort, 헤더 포함), 패킷 번호(ushort), 종류(byte).
/// 종류 0 = 원본, 1 = raw Deflate, 2 = zstd(magicless, 사전 sync-zstd-v1). 봇은 종류 0 으로만 보냅니다.
/// </summary>
public static class PacketCodec
{
    public const int HeaderSize = 5;
    public const int MaxPacketLength = 32768;

    private static byte[] _dict = [];

    [ThreadStatic] private static Decompressor? _zstd;   // 받기는 IO 스레드에서 하므로 스레드마다 하나

    public static void Init(string dictPath) => _dict = File.ReadAllBytes(dictPath);

    public static byte[] Encode(int packetId, object message)
    {
        using var ms = new MemoryStream(256);
        ms.SetLength(HeaderSize);
        ms.Position = HeaderSize;
        RuntimeTypeModel.Default.Serialize(ms, message);
        int total = (int)ms.Length;
        if (total > MaxPacketLength) throw new InvalidOperationException($"패킷 {packetId} 가 {total} 바이트로 상한을 넘습니다");
        var buf = ms.GetBuffer();
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(0, 2), (ushort)total);
        BinaryPrimitives.WriteUInt16LittleEndian(buf.AsSpan(2, 2), (ushort)packetId);
        buf[4] = 0;
        return buf.AsSpan(0, total).ToArray();
    }

    /// <summary>본문 종류에 따라 풀고 역직렬화합니다. 모르는 번호면 null.</summary>
    public static object? Decode(int packetId, byte kind, ReadOnlySpan<byte> body)
    {
        var type = PacketRegistry.TypeOf(packetId);
        if (type == null) return null;

        ReadOnlyMemory<byte> plain = kind switch
        {
            0 => body.ToArray(),
            1 => Inflate(body),
            2 => Unzstd(body),
            _ => throw new InvalidDataException($"모르는 본문 종류 {kind}"),
        };
        return RuntimeTypeModel.Default.Deserialize(type, plain);
    }

    private static byte[] Inflate(ReadOnlySpan<byte> body)
    {
        using var src = new MemoryStream(body.ToArray());
        using var ds = new DeflateStream(src, CompressionMode.Decompress);
        using var dst = new MemoryStream(body.Length * 4);
        ds.CopyTo(dst);
        return dst.ToArray();
    }

    private static byte[] Unzstd(ReadOnlySpan<byte> body)
    {
        var d = _zstd;
        if (d == null)
        {
            d = new Decompressor();
            d.SetParameter(ZSTD_dParameter.ZSTD_d_experimentalParam1, (int)ZSTD_format_e.ZSTD_f_zstd1_magicless);
            d.LoadDictionary(_dict);
            _zstd = d;
        }
        // 서버가 내용 크기를 싣지 않으므로 출력 버퍼를 줍니다(SyncCompression.cs 와 같음).
        var back = new byte[MaxPacketLength * 2];
        int n = d.Unwrap(body, back);
        return back.AsSpan(0, n).ToArray();
    }
}
