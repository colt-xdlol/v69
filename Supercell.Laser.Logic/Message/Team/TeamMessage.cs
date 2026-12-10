namespace Supercell.Laser.Logic.Message.Team;

// V70 libg.so: Team decoder 0x1051760, member decoder 0x1056f58.
public sealed record LobbyMember(ulong Id, string Name, int Brawler, int Skin, int Thumbnail,
    int Trophies, bool Owner, bool Ready, int Status);

public sealed class TeamMessage(ulong id, int type, int location, IReadOnlyList<LobbyMember> members) : GameMessage
{
    public override int MessageType => 24124;
    public override void Encode()
    {
        var w = new Writer(Stream);
        w.vint(type);
        w.boolean(type == 1);
        w.vint(3);
        w.long_((int)(id >> 32), (int)id);
        w.vint(0);
        w.boolean(false);
        w.boolean(false);
        w.vint(0); w.vint(0); w.vint(0);
        w.dataRef(15, location);
        w.boolean(false);
        w.vint(members.Count);
        foreach (var m in members)
        {
            w.boolean(m.Owner);
            w.long_((int)(m.Id >> 32), (int)m.Id);
            w.dataRef(16, m.Brawler);
            w.dataRef(m.Skin >= 0 ? 29 : 0, Math.Max(0, m.Skin));
            w.vint(0);
            w.vint(m.Trophies); w.vint(m.Trophies); w.vint(m.Trophies);
            w.vint(10);
            w.vint(m.Status);
            w.boolean(m.Ready);
            for (int i = 0; i < 7; i++) w.vint(0);
            w.str(m.Name);
            w.vint(100);
            w.vint(28000000 + Math.Max(0, m.Thumbnail));
            w.vint(43000000);
            w.vint(-1);
            w.boolean(false); w.vint(0); w.vint(0);
            for (int i = 0; i < 9; i++) w.dataRef(0, 0);
            // +b8, data-reference list count, +d8/+dc, two int-list counts, +100.
            for (int i = 0; i < 7; i++) w.vint(0);
            // V70 fields +108, +c0, +c8, +d0 (0x1057334..0x1057360).
            for (int i = 0; i < 4; i++) w.dataRef(0, 0);
        }
        // Invites, join requests, disabled bots, integer map.
        for (int i = 0; i < 4; i++) w.vint(0);
        w.boolean(true); w.boolean(true); w.boolean(true);
        w.vint(0); // Custom modifiers.
        // V70 tail at 0x1051ca4..0x1051d14: flag, scalar, extra entries count.
        w.boolean(false);
        w.vint(0);
        w.vint(0);
    }
}

public sealed class TeamLeftMessage(int reason = 0) : GameMessage
{
    public override int MessageType => 24125;
    public override void Encode() => Stream.writeInt(reason);
}

// Invitation envelope and friend display follow the same local reference as TeamMessage.
public sealed class TeamInvitationMessage(ulong roomId, LobbyMember inviter) : GameMessage
{
    public override int MessageType => 24589;
    public override void Encode()
    {
        var w = new Writer(Stream);
        w.vint(1);
        w.long_((int)(roomId >> 32), (int)roomId);
        w.long_((int)(inviter.Id >> 32), (int)inviter.Id);
        for (int i = 0; i < 6; i++) w.int_(-1); // null strings
        w.int_(inviter.Trophies);
        w.int_(0); w.int_(0); w.int_(0); w.int_(0);
        w.boolean(false);
        w.int_(-1);
        w.int_(0); w.int_(19);
        w.boolean(true);
        w.str(inviter.Name); w.vint(100);
        w.vint(28000000 + Math.Max(0, inviter.Thumbnail)); w.vint(43000000);
        w.vint(-1); w.boolean(false); w.vint(0); w.vint(0);
        w.int_(0); w.int_(0);
    }
}
