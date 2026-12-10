namespace Supercell.Laser.Logic.Message.Battle;
public sealed class StartLoadingMessage(ClientAvatar player, Vec<int> team, Vec<int> botTeam, int variation, int location, BattleRules rules) : GameMessage
{
    public override int MessageType => 20559;
    public override int Version => 0;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.int_(2);
        w.int_(0); // Own player index.
        w.int_(0); // Own team.
        w.int_(2);
        BattleEncoding.battlePlayer(w, player.HighId, player.LowId, 0, 0, team, player.Home.SelectedSkins, player.Name, player, rules);
        BattleEncoding.battlePlayer(w, 0, 1, 1, 1, botTeam, new(), "", null, rules);
        w.int_(0);
        w.int_(0);
        w.int_(0); // Random seed.
        w.vint(1); // Normal server battle, as in v64 StartLoadingMessage.
        w.vint(1); // Map mode.
        w.vint(variation); // Variation (+248).
        w.vint(0);
        w.boolean(false);
        w.vint(0);
        w.vint(0);
        w.dataRef(Csv.Class.location, location);
        w.boolean(false); // ClientAvatar map.
        w.boolean(false);
        w.boolean(false);
        for (int i = 0; i < 4; ++i)
            w.vint(0);
        w.boolean(false);
        for (int i = 0; i < 3; ++i)
            w.vint(0);
        for (int i = 0; i < 3; ++i)
            w.dataRef(0, 0);
        w.int_(0);
    }
}
