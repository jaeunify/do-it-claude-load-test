using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net.Sockets;
using SkybarleyBot.Core;

namespace SkybarleyBot.Net;

/// <summary>
/// 유저 하나의 TCP 연결. 지키는 것(설계도 2.5):
/// - 받기는 연결마다 하나만 겁니다. 받기 버퍼와 남은 조각은 이 연결만 씁니다. 크기 상한을 검사합니다.
/// - IO 스레드에서는 자르기, 풀기, 역직렬화까지만 하고 게임 상태 반영은 onPacket 으로 유저 워커에 넘깁니다.
/// - 송신은 연결마다 대기열 하나, 한 번에 쓰기 하나만 진행합니다.
/// - 닫힌 뒤 늦게 온 받기 완료는 버립니다.
/// </summary>
public sealed class TcpConnection
{
    private readonly Socket _socket;
    private readonly IUserLogContext _log;
    private readonly Action<int, object> _onPacket;      // IO 스레드에서 부릅니다. 받는 쪽이 워커로 넘깁니다
    private readonly Action<int> _onNoHandler;
    private readonly Action _onClosed;                    // 서버나 네트워크가 끊었을 때
    private readonly ConcurrentQueue<(int Id, byte[] Bytes)> _sendQueue = new();
    private int _sending;
    private int _closed;          // 1 이면 닫힘(우리가 닫았든 끊겼든)
    private int _closedByUs;

    public bool IsConnected => Volatile.Read(ref _closed) == 0;

    public TcpConnection(IUserLogContext log, Action<int, object> onPacket, Action<int> onNoHandler, Action onClosed)
    {
        _log = log;
        _onPacket = onPacket;
        _onNoHandler = onNoHandler;
        _onClosed = onClosed;
        _socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)
        {
            NoDelay = true,
            ReceiveBufferSize = 1 << 20,
            SendBufferSize = 256 << 10,
        };
    }

    public async Task<bool> ConnectAsync(string host, int port, int timeoutMs)
    {
        try
        {
            using var cts = new CancellationTokenSource(timeoutMs);
            await _socket.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Interlocked.Exchange(ref _closed, 1);
            BotLog.Error("tcp.connect_fail", new { host, port, cause = ex.GetType().Name, message = ex.Message }, _log);
            return false;
        }
        _ = Task.Run(ReceiveLoop);
        return true;
    }

    public void Send(int packetId, byte[] bytes)
    {
        if (Volatile.Read(ref _closed) == 1)
        {
            BotLog.Error("tcp.disconnect", new { cause = "already_disconnected", packetId }, _log);
            return;
        }
        _sendQueue.Enqueue((packetId, bytes));
        if (Interlocked.CompareExchange(ref _sending, 1, 0) == 0)
            _ = Task.Run(SendPump);
    }

    private async Task SendPump()
    {
        while (true)
        {
            while (_sendQueue.TryDequeue(out var item))
            {
                if (Volatile.Read(ref _closed) == 1) continue;
                try
                {
                    int off = 0;
                    while (off < item.Bytes.Length)
                        off += await _socket.SendAsync(item.Bytes.AsMemory(off), SocketFlags.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    HandleBroken("send", ex.GetType().Name, 0);
                }
            }
            Interlocked.Exchange(ref _sending, 0);
            // 내려놓은 사이에 들어온 것이 있으면 다시 잡습니다.
            if (_sendQueue.IsEmpty || Interlocked.CompareExchange(ref _sending, 1, 0) != 0) return;
        }
    }

    private async Task ReceiveLoop()
    {
        var buffer = new byte[PacketCodec.MaxPacketLength * 2];
        int filled = 0;
        while (Volatile.Read(ref _closed) == 0)
        {
            int n;
            try
            {
                n = await _socket.ReceiveAsync(buffer.AsMemory(filled), SocketFlags.None).ConfigureAwait(false);
            }
            catch (SocketException ex)
            {
                HandleBroken("recv", ex.SocketErrorCode.ToString(), 0);
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            if (n == 0)
            {
                HandleBroken("recv", "Success", 0);
                return;
            }

            filled += n;
            int consumed = 0;
            while (filled - consumed >= PacketCodec.HeaderSize)
            {
                var span = buffer.AsSpan(consumed, filled - consumed);
                int total = BinaryPrimitives.ReadUInt16LittleEndian(span);
                if (total < PacketCodec.HeaderSize || total > PacketCodec.MaxPacketLength)
                {
                    HandleBroken("recv", "bad_header", total);
                    return;
                }
                if (span.Length < total) break;
                int id = BinaryPrimitives.ReadUInt16LittleEndian(span[2..]);
                byte kind = span[4];
                object? msg = null;
                try
                {
                    msg = PacketCodec.Decode(id, kind, span.Slice(PacketCodec.HeaderSize, total - PacketCodec.HeaderSize));
                }
                catch (Exception ex)
                {
                    BotLog.Error("tcp.decode_fail", new { packetId = id, kind, total, cause = ex.GetType().Name, message = ex.Message }, _log);
                }
                if (msg != null) _onPacket(id, msg);
                else _onNoHandler(id);
                consumed += total;
            }
            if (consumed > 0)
            {
                Buffer.BlockCopy(buffer, consumed, buffer, 0, filled - consumed);
                filled -= consumed;
            }
        }
    }

    private void HandleBroken(string where, string socketError, int bytesTransferred)
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1) return;
        if (Volatile.Read(ref _closedByUs) == 1) return;
        BotLog.Warn("tcp.recv_error", new { socketError, bytesTransferred, where }, _log);
        try { _socket.Close(); } catch { }
        _onClosed();
    }

    /// <summary>유저를 내릴 때 우리가 닫습니다. 이때는 끊김으로 세지 않습니다.</summary>
    public void Close()
    {
        Interlocked.Exchange(ref _closedByUs, 1);
        if (Interlocked.Exchange(ref _closed, 1) == 1) return;
        try { _socket.Shutdown(SocketShutdown.Both); } catch { }
        try { _socket.Close(); } catch { }
    }
}
