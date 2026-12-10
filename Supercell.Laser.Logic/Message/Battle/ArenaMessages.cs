using Supercell.Laser.Logic.Battle.Arena;

namespace Supercell.Laser.Logic.Message.Battle;

public sealed class ArenaLoadingMessage(ArenaBattle battle, ArenaHero own, ClientAvatar account) : GameMessage
{
    public override int MessageType => 20559;
    internal static void Display(Writer w, ArenaHero h)
    {
        w.str(h.Name);
        foreach (int n in new[] { 5000, 28000000, 43000000, 0 }) w.vint(n);
        w.boolean(false); w.vint(0); w.vint(0);
    }
    public override void Encode()
    {
        Writer w = new(Stream);
        foreach (int n in new[] { battle.Heroes.Count, own.Index, own.Team, battle.Heroes.Count }) w.int_(n);
        foreach (var h in battle.Heroes)
        {
            Vec<int> heroes = new(new[] { h.Character.Id });
            Map<int, int> skins = new();
            skins[h.Character.Id] = h.Skin;
            BattleEncoding.battlePlayer(w, (int)(h.Account >> 32), (int)h.Account,
                h.Index, h.Team, heroes, skins, h.Name, h == own ? account : null);
        }
        w.int_(0); w.int_(0); w.int_(0);
        w.vint(1); w.vint(1); w.vint(battle.Variation); w.vint(0);
        w.boolean(false); w.vint(0); w.vint(0);
        w.dataRef(Csv.Class.location, battle.Location);
        w.boolean(false); w.boolean(false); w.boolean(false);
        for (int i = 0; i < 4; i++) w.vint(0);
        w.boolean(false);
        for (int i = 0; i < 3; i++) w.vint(0);
        for (int i = 0; i < 3; i++) w.dataRef(0, 0);
        w.int_(0);
    }
}

// The third value acknowledges the recipient's last handled input index, as
// VisionUpdateMessage does for duels. Without it the client never sees its
// inputs confirmed and shows the bad-connection indicator.
public sealed class ArenaVisionMessage(int tick, byte[] frame, int handled = 0) : GameMessage
{
    public override int MessageType => 24109;
    public override void Encode()
    {
        foreach (int n in new[] { tick, -1, Math.Max(0, handled), 0, 0, 0 }) Stream.writeVInt(n);
        for (int i = 0; i < 3; i++) Stream.writeBoolean(false);
        Stream.writeBytes(frame);
    }
}

// V70 BattleEnd: team outcome (0/1/2) or solo placement with persisted rewards.
public sealed class ArenaEndMessage(ArenaBattle battle, ArenaHero own) : GameMessage
{
    public int TrophyChange { get; init; }
    public int TrophiesBefore { get; init; }
    public bool Rated { get; init; }
    public int? Outcome { get; init; }
    public override int MessageType => 23456;
    public override void Encode()
    {
        Writer w = new(Stream);
        for (int i = 0; i < 2; i++) w.long_((int)(own.Account >> 32), (int)own.Account);
        int result = battle.Winner == null ? 2 : battle.Winner == own.Team ? 0 : 1;
        if (battle.Variation == 6) result = own.Rank != 0 ? own.Rank : battle.Heroes.Count(h => h.Hp > own.Hp) + 1;
        foreach (int n in new[] { battle.Variation == 6 ? 2 : 1, Outcome ?? result, 0, TrophyChange, 0, 0, 0, 0, 0, 0, 0 }) w.vint(n);
        w.boolean(false); w.vint(0); w.vint(0); w.boolean(false); w.boolean(false);
        for (int i = 0; i < 8; i++) w.vint(0);
        w.boolean(false); w.boolean(false); w.boolean(!Rated); // Without trophy rewards.
        w.boolean(true); w.boolean(false); w.boolean(false); // Server PvP result.
        w.vint(-1); w.boolean(false); w.vint(battle.Heroes.Count);
        foreach (var h in battle.Heroes)
        {
            w.boolean(h == own); w.boolean(h.Team != own.Team); w.boolean(false);
            w.@byte(1); w.dataRef(16, h.Character.Id); w.@byte(1); w.dataRef(29, h.Skin);
            foreach (int n in new[] { h == own ? TrophiesBefore : 0, 11, 0 }) { w.@byte(1); w.vint(n); }
            w.vint(0); w.boolean(h.Account > 0);
            if (h.Account > 0) w.long_((int)(h.Account >> 32), (int)h.Account);
            ArenaLoadingMessage.Display(w, h); w.boolean(false);
            w.short_(h.Kills); w.short_(h.Deaths); w.int_(h.Damage);
            w.int_(0);
            w.dataRef(0, 0); w.dataRef(0, 0);
            w.vint(0); w.vint(0); w.vint(0);
        }
        for (int i = 0; i < 5; i++) w.vint(0);
        for (int i = 0; i < 4; i++) w.boolean(false);
        foreach (int n in new[] { battle.Variation, 0, 0 }) w.vint(n);
        w.boolean(false); w.vint(0); w.boolean(false); w.vint(0);
        for (int i = 0; i < 5; i++) w.boolean(false);
        for (int i = 0; i < 2; i++) w.vint(0);
        w.boolean(false); w.boolean(false);
        for (int i = 0; i < 5; i++) w.vint(0);
        w.boolean(false); w.boolean(false); w.boolean(false);
        w.vint(0); w.boolean(false); w.vint(0); w.dataRef(0, 0); w.boolean(false);
        w.vint(0); w.vint(0); w.vint(0); w.boolean(false); w.vint(0); w.boolean(false); w.vint(0);
    }
}
