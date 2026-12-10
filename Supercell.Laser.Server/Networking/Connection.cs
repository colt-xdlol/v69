namespace Supercell.Laser.Server.Networking;
public sealed class Connection : IDisposable
{
    GameMessage latestVision;
    public void EnqueueVision(GameMessage message) => Interlocked.Exchange(ref latestVision, message);
    public void ClearVision() => Interlocked.Exchange(ref latestVision, null);
    readonly System.Collections.Concurrent.ConcurrentQueue<(int Id, byte[] Payload, int Version)> outgoing = new();
    public void Enqueue(GameMessage message)
    {
        if (outgoing.Count >= 128) { handle.Close(); return; }
        outgoing.Enqueue((message.MessageType, message.GetPayload(), message.Version));
    }
    public void FlushOutgoing()
    {
        while (outgoing.TryDequeue(out var message)) Send(message.Id, message.Payload, message.Version);
        var vision = Interlocked.Exchange(ref latestVision, null);
        if (vision != null) Send(vision);
    }

    internal volatile bool Searching;
    public int ClientPing { get; set; }
    public int ReceivedBattlePackets;
    public Socket handle;
    public Pepper crypto;
    public Connection(Socket s)
    {
        handle = s;
        s.NoDelay = true;
    }

    public void Send(GameMessage message) => Send(message.MessageType, message.GetPayload(), message.Version);
    public bool readAll(byte[] data)
    {
        int n = 0;
        while (n < data.Length)
        {
            int got = handle.Receive(data, n, data.Length - n, SocketFlags.None);
            if (got == 0)
                return false;
            n += got;
        }

        return true;
    }

    public bool waitReadable(int ms) => handle.Poll(ms * 1000, SelectMode.SelectRead);
    public void Send(int id, byte[] body, int version = 0)
    {
        body = crypto.Encrypt(id, body);
        byte[] h =
        {
            (byte)(id >> 8),
            (byte)id,
            (byte)(body.Length >> 16),
            (byte)(body.Length >> 8),
            (byte)body.Length,
            (byte)(version >> 8),
            (byte)version
        };
        Write(h);
        Write(body);
    }

    void Write(byte[] b)
    {
        int n = 0;
        while (n < b.Length)
        {
            int sent = handle.Send(b, n, b.Length - n, SocketFlags.None);
            if (sent == 0)
                throw new IOException("Socket closed");
            n += sent;
        }
    }

    public void Dispose() => handle.Dispose();
}
