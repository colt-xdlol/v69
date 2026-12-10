namespace Supercell.Laser.Logic.Message.Battle;
public sealed class BattleEndMessage(ClientAvatar player, Result result, int before, int botBrawler, BattleRules rules) : GameMessage
{
    public override int MessageType => 23456;
    public override int Version => 0;

    // BattleEndPlayerData decode, 0x1062e8c.
    private void writePlayer(Writer w, bool own, int brawler, int skin, int trophies, ClientAvatar account, string name)
    {
        w.boolean(own);
        w.boolean(!own); // Enemy team.
        w.boolean(false); // Star player.
        w.@byte(1);
        w.dataRef(Csv.Class.character, brawler);
        w.@byte(1);
        if (skin >= 0)
            w.dataRef(Csv.Class.skin, skin);
        else
            w.dataRef(0, 0);
        w.@byte(1);
        w.vint(trophies);
        w.@byte(1);
        w.vint(rules.PowerLevel + 1);
        w.@byte(1);
        w.vint(0);
        w.vint(0);
        w.boolean(account != null); // Account ID.
        if (account != null)
            w.long_(account.HighId, account.LowId);
        // ClientAvatar display data, decoder 0x105d554.
        w.str(name);
        w.vint(100);
        w.vint(28000000 + (account != null ? account.Home.Thumbnail : 0));
        w.vint(43000000);
        w.vint(-1);
        w.boolean(false);
        w.vint(0);
        w.vint(0);
        w.boolean(false); // Profile information.
        w.short_(0); // Kills.
        w.short_(0); // Deaths.
        for (int i = 0; i < 4; ++i)
            w.int_(0);
        w.dataRef(0, 0);
        w.dataRef(0, 0);
        w.vint(0);
        w.vint(0);
        w.vint(0); // DataReference list.
        w.vint(0);
        for (int i = 0; i < 9; ++i)
            w.dataRef(0, 0);
    }

    public override void Encode()
    {
        // BattleEndMessage decode, 0x105e3cc. Fields after the last one written are optional.
        Writer w = new(Stream);
        w.long_(player.HighId, player.LowId); // +144
        w.long_(player.HighId, player.LowId); // +152
        w.vint(1); // +160 mode. BattleEndPopup (0x9c1208) shows a rank for 2 and 5.
        w.vint(result.won ? 0 : 1); // +164 result: 0 victory, 1 defeat.
        w.vint(0); // +168 tokens.
        w.vint(player.Trophies - before); // +172 trophies.
        for (int i = 0; i < 7; ++i)
            w.vint(0); // +176..+200.
        w.boolean(false); // +216 gem offer.
        w.vint(0); // +204
        w.vint(0); // +208
        w.boolean(false); // +212
        w.boolean(false); // +213
        for (int i = 0; i < 8; ++i)
            w.vint(0); // +224..+252.
        w.boolean(false); // +261 XP capped.
        w.boolean(false); // +262 token capped.
        w.boolean(false); // +263 without trophies.
        w.boolean(true); // +264 PvP.
        w.boolean(false); // +265
        w.boolean(false); // +266
        w.vint(-1); // +268 challenge type.
        w.boolean(false); // +272
        w.vint(2); // +280 players.
        writePlayer(w, true, result.brawler, result.skin, before, player, player.Name);
        writePlayer(w, false, botBrawler, -1, before, null, "Bot");
        w.vint(0); // +288 XP entries.
        w.vint(0); // +296 DataReferences.
        w.vint(0); // +304 milestones.
        w.dataRef(0, 0); // +312
        w.boolean(false); // +320
        w.boolean(false); // +336
        w.boolean(false); // +344
        w.boolean(false); // +345
        w.vint(result.variation); // +360 variation, BattleEndPopup compares it with 34 and 83.
        w.vint(0); // +364
        w.vint(0); // +368
        w.boolean(false); // +352 ranked state.
        w.vint(-1); // +372
        w.boolean(false); // +376
        w.vint(0); // +256
        w.boolean(false); // +260
        w.boolean(false); // +384
        w.boolean(false); // +385
        w.boolean(false); // +328
        w.boolean(false); // +416
        w.vint(0); // +420
        w.vint(0); // +424
        w.boolean(false); // +428..+440
        w.boolean(false); // +456
        for (int i = 0; i < 5; ++i)
            w.vint(0); // +460..+476.
        for (int i = 0; i < 3; ++i)
            w.boolean(false); // +480, +488, +496.
        w.vint(0); // +512
        w.boolean(false); // +528
        w.vint(0); // +516
        w.dataRef(0, 0); // +520
        w.boolean(false); // +560
        w.vint(0); // +532
        w.vint(0); // +536
        w.vint(0); // +540
        w.boolean(false); // +548
        w.vint(0); // +504
        w.boolean(false); // +508
        w.vint(0); // +544
        w.vint(0); // +552
    }
}
