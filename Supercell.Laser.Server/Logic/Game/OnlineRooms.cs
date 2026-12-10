using Supercell.Laser.Logic.Message.Team;

namespace Supercell.Laser.Server.Logic.Game;

// All membership changes and snapshots are serialized; socket writes stay on each client's thread.
public sealed class OnlineRooms
{
    public static OnlineRooms Instance { get; } = new();
    readonly object gate = new();
    readonly Dictionary<ulong, Room> rooms = new();
    readonly Dictionary<Connection, Member> members = new();
    readonly Dictionary<ulong, Connection> sessions = new();
    ulong nextId = (ulong)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    sealed class Room(ulong id, int type, int location)
    {
        public readonly ulong Id = id;
        public readonly int Type = type;
        public int Location = location;
        public readonly List<Member> Members = new();
        public readonly Dictionary<ulong, Invitation> Invitations = new();
    }
    sealed record Invitation(ulong InviterId, long ExpiresAt);
    sealed class Member(Connection connection, ClientAvatar avatar, Room room)
    {
        public readonly Connection Connection = connection;
        public readonly ClientAvatar Avatar = avatar;
        public readonly Room Room = room;
        public LobbyMember Profile = Capture(avatar);
        public bool Ready;
        public int Status;
    }

    public void Register(Connection connection, ClientAvatar avatar)
    {
        lock (gate)
        {
            if (sessions.TryGetValue(avatar.Id, out var old) && old != connection)
                Leave(old, false);
            sessions[avatar.Id] = connection;
        }
    }

    public bool Contains(Connection connection)
    {
        lock (gate) return members.ContainsKey(connection);
    }

    public bool StartMatchmaking(Connection connection, ClientAvatar avatar, Matchmaking matchmaking, int slot)
    {
        lock (gate)
        {
            if (!Current(connection, avatar) || Battles.playing(avatar.Id)) return false;
            if (members.TryGetValue(connection, out var member) && member.Room.Members.Count != 1)
            {
                Logger.Warning($"Group battle is not supported: room={member.Room.Id}, members={member.Room.Members.Count}");
                return false;
            }
            matchmaking.start(slot, avatar);
            return matchmaking.searching();
        }
    }

    static bool Busy(Room room) => room.Members.Any(m => m.Connection.Searching || Battles.playing(m.Avatar.Id));

    public void Disconnect(Connection connection)
    {
        lock (gate)
        {
            Leave(connection, false);
            foreach (var id in sessions.Where(x => x.Value == connection).Select(x => x.Key).ToArray())
                sessions.Remove(id);
        }
    }

    public bool Create(Connection connection, ClientAvatar avatar, int type, int location)
    {
        lock (gate)
        {
            if (!Current(connection, avatar) || type is < 0 or > 1 || location < 0 || Battles.playing(avatar.Id)) return false;
            if (members.TryGetValue(connection, out var existing))
            {
                Broadcast(existing.Room);
                return true;
            }
            var room = new Room(++nextId, type, location);
            rooms.Add(room.Id, room);
            Add(connection, avatar, room);
            return true;
        }
    }

    public bool Join(Connection connection, ClientAvatar avatar, ulong roomId)
    {
        lock (gate)
        {
            if (!Current(connection, avatar) || Battles.playing(avatar.Id) || !rooms.TryGetValue(roomId, out var room)) return false;
            if (members.TryGetValue(connection, out var existing) && existing.Room == room)
            {
                Broadcast(room);
                return true;
            }
            if (connection.Searching || Busy(room) || room.Members.Count >= 3 || !room.Invitations.TryGetValue(avatar.Id, out var invitation) ||
                invitation.ExpiresAt <= Environment.TickCount64) return false;
            room.Invitations.Remove(avatar.Id);
            Leave(connection, false);
            Add(connection, avatar, room);
            return true;
        }
    }

    public bool Invite(Connection connection, ulong targetId, int slot)
    {
        lock (gate)
        {
            if (slot is < 0 or > 2 || !members.TryGetValue(connection, out var inviter) ||
                targetId == inviter.Avatar.Id || !sessions.TryGetValue(targetId, out var target) ||
                Busy(inviter.Room) || inviter.Room.Members.Count >= 3 || inviter.Room.Members.Any(m => m.Avatar.Id == targetId)) return false;
            var room = inviter.Room;
            foreach (var id in room.Invitations.Where(x => x.Value.ExpiresAt <= Environment.TickCount64).Select(x => x.Key).ToArray())
                room.Invitations.Remove(id);
            if (room.Invitations.Count >= 128 && !room.Invitations.ContainsKey(targetId)) return false;
            room.Invitations[targetId] = new Invitation(inviter.Avatar.Id, Environment.TickCount64 + 120000);
            target.Enqueue(new TeamInvitationMessage(room.Id, inviter.Profile));
            return true;
        }
    }

    public bool Respond(Connection connection, ClientAvatar avatar, ulong roomId, int response)
    {
        lock (gate)
        {
            if (!Current(connection, avatar) || response is < 0 or > 1 ||
                !rooms.TryGetValue(roomId, out var room) || !room.Invitations.ContainsKey(avatar.Id)) return false;
            if (response == 1) return Join(connection, avatar, roomId);
            room.Invitations.Remove(avatar.Id);
            return true;
        }
    }

    bool Current(Connection c, ClientAvatar a) => sessions.GetValueOrDefault(a.Id) == c;

    void Add(Connection c, ClientAvatar a, Room room)
    {
        var member = new Member(c, a, room);
        members.Add(c, member);
        room.Members.Add(member);
        ResetReady(room);
        Broadcast(room);
        Logger.Info($"Player {a.Id} joined online room {room.Id}");
    }

    public void Leave(Connection connection, bool notify = true)
    {
        lock (gate)
        {
            if (members.Remove(connection, out var member))
            {
                var room = member.Room;
                room.Members.Remove(member);
                foreach (var id in room.Invitations.Where(x => x.Value.InviterId == member.Avatar.Id).Select(x => x.Key).ToArray())
                    room.Invitations.Remove(id);
                if (room.Members.Count == 0) rooms.Remove(room.Id);
                else { ResetReady(room); Broadcast(room); }
            }
            if (notify) connection.Enqueue(new TeamLeftMessage());
        }
    }

    public void Refresh(Connection connection)
    {
        lock (gate)
            if (members.TryGetValue(connection, out var member))
            {
                var profile = Capture(member.Avatar);
                if (profile == member.Profile) return;
                member.Profile = profile;
                ResetReady(member.Room);
                Broadcast(member.Room);
            }
    }

    public void SetReady(Connection connection, bool ready)
    {
        lock (gate)
            if (members.TryGetValue(connection, out var member))
            {
                member.Ready = ready;
                Broadcast(member.Room);
            }
    }

    public void SetStatus(Connection connection, int status)
    {
        lock (gate)
            if (status is >= 0 and <= 10 && members.TryGetValue(connection, out var member))
            {
                member.Status = status;
                Broadcast(member.Room);
            }
    }

    public void SetLocation(Connection connection, int location)
    {
        lock (gate)
            if (members.TryGetValue(connection, out var active) && Busy(active.Room)) return;
            if (Csv.locations().Any(x => x.id == location && !x.disabled) &&
                members.TryGetValue(connection, out var member) && member.Room.Members[0] == member)
            {
                member.Room.Location = location;
                ResetReady(member.Room);
                Broadcast(member.Room);
            }
    }

    static void ResetReady(Room room)
    {
        foreach (var member in room.Members) member.Ready = false;
    }

    static LobbyMember Capture(ClientAvatar avatar) => new(avatar.Id, avatar.Name,
        avatar.Home.SelectedBrawler,
        avatar.Home.SelectedSkins.TryGetValue(avatar.Home.SelectedBrawler, out int skin) ? skin : -1,
        avatar.Home.Thumbnail, avatar.Trophies, false, false, 0);

    static void Broadcast(Room room)
    {
        var snapshot = room.Members.Select((m, index) => m.Profile with
            { Owner = index == 0, Ready = m.Ready, Status = m.Status }).ToArray();
        var message = new TeamMessage(room.Id, room.Type, room.Location, snapshot);
        foreach (var m in room.Members) m.Connection.Enqueue(message);
    }
}
