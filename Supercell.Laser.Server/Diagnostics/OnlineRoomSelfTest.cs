namespace Supercell.Laser.Server.Diagnostics;

public static class OnlineRoomSelfTest
{
    sealed class Peer : IDisposable
    {
        readonly Socket client;
        readonly Pepper crypto = new(true);
        public readonly Connection Connection;
        public Peer()
        {
            using var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            listener.Listen(1);
            client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            client.ReceiveTimeout = 3000;
            client.Connect(listener.LocalEndPoint);
            Connection = new Connection(listener.Accept()) { crypto = crypto };
        }
        public (int Id, Stream Payload) Read()
        {
            Connection.FlushOutgoing();
            var header = ReadBytes(7);
            int length = (header[2] << 16) | (header[3] << 8) | header[4];
            return ((header[0] << 8) | header[1], new Stream(ReadBytes(length)));
        }
        byte[] ReadBytes(int length)
        {
            byte[] data = new byte[length];
            int offset = 0;
            while (offset < length)
            {
                int n = client.Receive(data, offset, length - offset, SocketFlags.None);
                if (n == 0) throw new EndOfStreamException();
                offset += n;
            }
            return data;
        }
        public void Dispose() { Connection.Dispose(); client.Dispose(); crypto.Dispose(); }
    }

    sealed record Snapshot(ulong Id, int Location, List<(ulong Id, bool Owner, bool Ready, int Brawler)> Members);
    static Snapshot ReadRoom(Peer peer, Action<bool, string> check)
    {
        var (id, s) = peer.Read();
        check(id == 24124, "room packet ID");
        s.readVInt(); s.readBoolean();
        check(s.readVInt() == 3, "room capacity");
        int[] room = s.readLong();
        s.readVInt(); s.readBoolean(); s.readBoolean();
        for (int i = 0; i < 3; i++) s.readVInt();
        var location = s.readDataReference();
        s.readBoolean();
        int count = s.readVInt();
        var members = new List<(ulong, bool, bool, int)>();
        for (int n = 0; n < count; n++)
        {
            bool owner = s.readBoolean();
            var account = s.readLong();
            int brawler = s.readDataReference()[1];
            s.readDataReference();
            for (int i = 0; i < 6; i++) s.readVInt();
            bool ready = s.readBoolean();
            for (int i = 0; i < 7; i++) s.readVInt();
            s.readString();
            for (int i = 0; i < 4; i++) s.readVInt();
            s.readBoolean(); s.readVInt(); s.readVInt();
            for (int i = 0; i < 9; i++) s.readDataReference();
            for (int i = 0; i < 7; i++) s.readVInt();
            for (int i = 0; i < 4; i++) s.readDataReference();
            members.Add((((ulong)(uint)account[0] << 32) | (uint)account[1], owner, ready, brawler));
        }
        for (int i = 0; i < 4; i++) s.readVInt();
        s.readBoolean(); s.readBoolean(); s.readBoolean(); s.readVInt();
        s.readBoolean(); s.readVInt(); s.readVInt();
        check(s.offset == s.buffer.Count, "complete room snapshot");
        return new Snapshot(((ulong)(uint)room[0] << 32) | (uint)room[1], location[1], members);
    }

    public static void Run(Action<bool, string> check)
    {
        var rooms = new OnlineRooms();
        using var a = new Peer(); using var b = new Peer(); using var c = new Peer(); using var d = new Peer();
        var peers = new[] { a, b, c, d };
        var avatars = Enumerable.Range(1, 4).Select(i => new ClientAvatar { Id = (ulong)i, Name = "Room test " + i }).ToArray();
        for (int i = 0; i < 4; i++) rooms.Register(peers[i].Connection, avatars[i]);
        check(!rooms.Create(a.Connection, avatars[0], 99, 0), "reject invalid room type");
        check(rooms.Create(a.Connection, avatars[0], 0, 0), "create room");
        ulong id = ReadRoom(a, check).Id;
        check(!rooms.Join(b.Connection, avatars[1], id + 1), "reject missing room");
        check(!rooms.Join(b.Connection, avatars[1], id), "reject uninvited join");
        check(!rooms.Respond(b.Connection, avatars[1], id, 1), "reject forged acceptance");
        check(!rooms.Invite(a.Connection, avatars[0].Id, 0), "reject self invite");
        check(!rooms.Invite(a.Connection, 999999, 0), "reject offline invite");
        check(rooms.Invite(a.Connection, avatars[1].Id, 0), "invite guest");
        check(b.Read().Id == 24589, "invitation packet");
        check(rooms.Respond(b.Connection, avatars[1], id, 0), "decline invitation");
        check(!rooms.Join(b.Connection, avatars[1], id), "declined invitation revoked");
        check(rooms.Invite(a.Connection, avatars[1].Id, 0), "invite again");
        b.Read();
        check(rooms.Respond(b.Connection, avatars[1], id, 1), "accept invitation");
        var first = ReadRoom(a, check); var second = ReadRoom(b, check);
        check(first.Members.SequenceEqual(second.Members) && first.Members.Count == 2, "both players see same members");
        check(rooms.Join(b.Connection, avatars[1], id), "repeated join is idempotent");
        ReadRoom(a, check); ReadRoom(b, check);
        check(rooms.Invite(a.Connection, avatars[2].Id, 0), "invite third player");
        check(rooms.Invite(a.Connection, avatars[3].Id, 0), "invite fourth player");
        c.Read(); d.Read();
        bool cJoined = false, dJoined = false;
        Parallel.Invoke(() => cJoined = rooms.Join(c.Connection, avatars[2], id),
            () => dJoined = rooms.Join(d.Connection, avatars[3], id));
        check(cJoined != dJoined, "concurrent joins cannot overfill room");
        var third = cJoined ? c : d;
        check(ReadRoom(a, check).Members.Count == 3, "three room members");
        ReadRoom(b, check); ReadRoom(third, check);
        rooms.SetReady(b.Connection, true);
        ReadRoom(a, check);
        check(ReadRoom(b, check).Members.Single(x => x.Id == 2).Ready, "ready broadcast");
        ReadRoom(third, check);
        rooms.Refresh(b.Connection); // Empty home turns must preserve readiness and enqueue nothing.
        rooms.SetStatus(b.Connection, 1);
        ReadRoom(a, check);
        check(ReadRoom(b, check).Members.Single(x => x.Id == 2).Ready, "empty home turn preserves ready");
        ReadRoom(third, check);
        avatars[1].Home.SelectedBrawler = 1;
        rooms.Refresh(b.Connection);
        ReadRoom(a, check);
        var changed = ReadRoom(b, check);
        check(changed.Members.Single(x => x.Id == 2).Brawler == 1 && changed.Members.All(x => !x.Ready), "selection updates and resets ready");
        ReadRoom(third, check);
        int validLocation = Csv.locations().First(x => !x.disabled && x.id != 0).id;
        rooms.SetLocation(b.Connection, validLocation);
        rooms.SetReady(a.Connection, true);
        check(ReadRoom(a, check).Location == 0, "non-owner cannot change location");
        ReadRoom(b, check); ReadRoom(third, check);
        rooms.SetLocation(a.Connection, validLocation);
        check(ReadRoom(a, check).Location == validLocation, "owner changes location");
        ReadRoom(b, check); ReadRoom(third, check);
        rooms.Disconnect(a.Connection);
        var rejected = cJoined ? d : c;
        var rejectedAvatar = cJoined ? avatars[3] : avatars[2];
        check(!rooms.Join(rejected.Connection, rejectedAvatar, id), "departed inviter revokes invitation");
        var promoted = ReadRoom(b, check);
        check(promoted.Members.Count == 2 && promoted.Members[0].Id == 2 && promoted.Members[0].Owner, "disconnect transfers ownership");
        ReadRoom(third, check);
        rooms.Leave(b.Connection);
        check(b.Read().Id == 24125, "leave acknowledgement");
        ReadRoom(third, check);
        rooms.Disconnect(third.Connection);
        check(!rooms.Join(b.Connection, avatars[1], id), "empty room removed");
        rooms.Register(d.Connection, avatars[0]);
        rooms.Disconnect(a.Connection);
        check(!rooms.Create(a.Connection, avatars[0], 0, 0), "stale connection cannot create room");
        check(rooms.Create(d.Connection, avatars[0], 0, 0), "old disconnect preserves replacement session");
        ReadRoom(d, check);
        foreach (var peer in peers) rooms.Disconnect(peer.Connection);

        // Exercise actual dispatch and incoming packet layouts, not only membership methods.
        using var host = new Peer(); using var guest = new Peer();
        var hostAvatar = new ClientAvatar { Id = 900001, Name = "Host" };
        var guestAvatar = new ClientAvatar { Id = 900002, Name = "Guest" };
        var online = OnlineRooms.Instance;
        online.Register(host.Connection, hostAvatar);
        online.Register(guest.Connection, guestAvatar);
        using var hostMatchmaking = new Matchmaking(host.Connection);
        using var guestMatchmaking = new Matchmaking(guest.Connection);
        try
        {
            var create = new Stream();
            create.writeLong(0, 0); create.writeVInt(0); create.writeVInt(-1); create.writeVInt(0);
            MessageManager.Dispatch(12541, create.buffer.ToArray(), host.Connection, ref hostAvatar, hostMatchmaking);
            var created = ReadRoom(host, check);
            check(created.Members.Count == 1 && created.Members[0].Owner,
                "V70 slot -1 creates room with owner instead of kicking player");
            check(created.Location == Csv.firstLocation(Configuration.Instance.Events.Slots[0].Mode),
                "V70 unspecified event uses default map");
            var createZero = new Stream();
            createZero.writeLong(0, 0); createZero.writeVInt(0); createZero.writeVInt(0); createZero.writeVInt(0);
            MessageManager.Dispatch(12541, createZero.buffer.ToArray(), host.Connection, ref hostAvatar, hostMatchmaking);
            check(ReadRoom(host, check).Id == created.Id, "slot zero remains supported and preserves existing room");
            var search = new Stream();
            search.writeVInt(0); search.writeDataReference(0, 0); search.writeVInt(1);
            search.writeVInt(0); search.writeVInt(0);
            MessageManager.Dispatch(18977, search.buffer.ToArray(), host.Connection, ref hostAvatar, hostMatchmaking);
            check(hostMatchmaking.searching() && host.Connection.Searching, "solo room starts matchmaking");
            check(host.Read().Id == 20405, "solo room receives matchmaking status instead of cancellation");
            check(online.Contains(host.Connection), "matchmaking preserves solo room");
            check(!online.Invite(host.Connection, guestAvatar.Id, 0), "cannot invite while searching");
            hostMatchmaking.cancel();
            check(host.Read().Id == 20406 && !host.Connection.Searching, "cancel releases room matchmaking lock");
            var invite = new Stream();
            invite.writeLogicLong(guestAvatar.HighId, guestAvatar.LowId); invite.writeVInt(0);
            MessageManager.Dispatch(14365, invite.buffer.ToArray(), host.Connection, ref hostAvatar, hostMatchmaking);
            var notification = guest.Read();
            check(notification.Id == 24589 && notification.Payload.readVInt() == 1, "dispatch invitation");
            int[] notifiedRoom = notification.Payload.readLong();
            check((((ulong)(uint)notifiedRoom[0] << 32) | (uint)notifiedRoom[1]) == created.Id, "invitation room ID");
            var join = new Stream();
            join.writeLong(0, 0); join.writeLong((int)(created.Id >> 32), (int)created.Id);
            var accept = new Stream();
            accept.writeVInt(1); accept.writeLong((int)(created.Id >> 32), (int)created.Id); accept.writeBoolean(false);
            MessageManager.Dispatch(14479, accept.buffer.ToArray(), guest.Connection, ref guestAvatar, guestMatchmaking);
            check(ReadRoom(host, check).Members.Count == 2, "dispatch acceptance updates host");
            ReadRoom(guest, check);
            MessageManager.Dispatch(14881, join.buffer.ToArray(), guest.Connection, ref guestAvatar, guestMatchmaking);
            check(ReadRoom(host, check).Members.Count == 2, "dispatch host sees joined guest");
            check(ReadRoom(guest, check).Members.Count == 2, "dispatch guest receives room");
            MessageManager.Dispatch(18977, search.buffer.ToArray(), host.Connection, ref hostAvatar, hostMatchmaking);
            check(!hostMatchmaking.searching(), "group battle remains explicitly unsupported");
            check(host.Read().Id == 20406, "unsupported group search is cancelled");
            MessageManager.Dispatch(14353, Array.Empty<byte>(), guest.Connection, ref guestAvatar, guestMatchmaking);
            check(guest.Read().Id == 24125, "dispatch leave");
            check(ReadRoom(host, check).Members.Count == 1, "dispatch leave updates host");
            // Seed an active battle without binding UDP or launching a game loop.
            // Verify that ClientInfo retries preserve the existing session instead of creating another duel.
            var battleSessions = (Dictionary<long, BattleSession>)typeof(Battles)
                .GetField("duels", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .GetValue(null);
            const long testSession = 987654321;
            battleSessions.Add(testSession, new BattleSession { player = hostAvatar.Id });
            try
            {
                var clientInfo = new Stream();
                clientInfo.writeString("test-platform"); clientInfo.writeString("test-version"); clientInfo.writeVInt(0);
                for (int retry = 0; retry < 2; retry++)
                {
                    MessageManager.Dispatch(10177, clientInfo.buffer.ToArray(), host.Connection, ref hostAvatar, hostMatchmaking);
                    var udp = host.Read();
                    check(udp.Id == 24112, "ClientInfo returns UDP connection info");
                    check(udp.Payload.readVInt() == Configuration.Instance.Network.UdpPort, "UDP info uses configured port");
                    udp.Payload.readString();
                    check(udp.Payload.readInt() == 10, "UDP session envelope is ten bytes");
                    int[] session = udp.Payload.readLong();
                    check((((long)(uint)session[0] << 32) | (uint)session[1]) == testSession,
                        "ClientInfo retries preserve battle session");
                }
            }
            finally { battleSessions.Remove(testSession); }
        }
        finally
        {
            online.Disconnect(host.Connection);
            online.Disconnect(guest.Connection);
        }
    }
}
