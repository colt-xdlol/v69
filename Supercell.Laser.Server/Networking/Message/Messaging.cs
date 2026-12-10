namespace Supercell.Laser.Server.Networking.Message;
public static class Messaging
{
    public static void Handle(Socket socket, bool plaintext)
    {
        string endpoint = "unknown";
        int? messageId = null;
        ulong playerId = 0;
        using var ownedSocket = socket;
        Connection activeConnection = null;
        try
        {
            endpoint = socket.RemoteEndPoint?.ToString() ?? "unknown";
            using Connection conn = new(socket);
            using Pepper crypto = new(plaintext);
            conn.crypto = crypto;
            activeConnection = conn;
            using Matchmaking m = new(conn);
            ClientAvatar player = new();
            byte[] header = new byte[7];
            bool firstPacket = true;
            while (true)
            {
                while (true)
                {
                    ArenaBattles.CompleteResults(conn, player);
                    conn.FlushOutgoing();
                    if (m.searching())
                        m.tick();
                    if (Battles.finished(player.Id, out var result))
                        BattleResultService.Complete(conn, player, result);
                    int wait = m.searching() ? m.msUntilTick() : Battles.playing(player.Id) ? Configuration.Instance.Battle.Rules.TickMs : -1;
                    wait = wait < 0 ? 100 : Math.Min(wait, 100);
                    if (conn.waitReadable(wait))
                        break;
                }

                if (!conn.readAll(header))
                    break;
                int id = (header[0] << 8) | header[1], len = (header[2] << 16) | (header[3] << 8) | header[4];
                messageId = id;
                byte[] body = new byte[len];
                if (!conn.readAll(body))
                    break;
                body = ClientHandshake.Decode(crypto, id, body, firstPacket);
                firstPacket = false;
                ArenaBattles.CompleteResults(conn, player);
                MessageManager.Dispatch(id, body, conn, ref player, m);
                playerId = player.Id;
            }
        }
        catch (Exception e)
        {
            Logger.Error(e, $"Client failed: endpoint={endpoint}, player={playerId}, message={messageId?.ToString() ?? "none"}");
        }
        finally
        {
            if (activeConnection != null) ArenaBattles.Leave(activeConnection);
            if (activeConnection != null) ArenaBattles.ForgetResults(activeConnection);
            if (activeConnection != null) OnlineRooms.Instance.Disconnect(activeConnection);
        }
    }
}
