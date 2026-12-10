namespace Supercell.Laser.Logic.Battle.Encoding;
public static partial class BattleEncoding
{
    public static void battlePlayer(Writer w, int hi, int lo, int index, int team, Vec<int> heroes, Map<int, int> skins, string name, ClientAvatar account = null, BattleRules rules = null)
    {
        w.int_(hi);
        w.int_(lo);
        w.boolean(true); // Display data (0x10d7b44), the client reads it without a null check.
        w.str(index == 0 ? name : "Bot"); // PlayerDisplayData, 0x105d554.
        w.vint(100);
        w.vint(28000000 + Math.Max(0, account?.Home.Thumbnail ?? 0));
        w.vint(43000000);
        w.vint(-1);
        w.boolean(false);
        w.vint(0);
        w.vint(0);
        w.vint(0);
        // Battle card shown in the intro (0x10d7b44): profile thumbnail, then five card items.
        // The card of the first brawler is used when it has one, otherwise the default card.
        // The client resolves all six references, yet the intro still shows only the icon.
        BattleCard card = new();
        if (account != null)
        {
            var it = account.Home.BattleCards.find(heroes.empty() ? -1 : heroes[0]);
            if (it == account.Home.BattleCards.end())
                it = account.Home.BattleCards.find(-1);
            if (it != account.Home.BattleCards.end())
                card = it.second;
        }

        // V70 0x10d7b98 reads a thumbnail (class 28), not the card's owner character.
        w.dataRef(Csv.Class.thumbnail, Math.Max(0, account?.Home.Thumbnail ?? 0));
        foreach (var item in card.items)
            w.dataRef(item[0], item[1]);
        w.vint(0);
        w.vint(index);
        w.vint(team);
        w.int_(BattleSimulation.objectBase + index); // Same object ID as the first vision frame.
        w.@byte((byte)(heroes.size()));
        foreach (var character in heroes)
        { // Hero entry, decoder 0x10c493c.
            w.dataRef(Csv.Class.character, character);
            w.boolean(true); // Upgrades (0x10c53b4), the battle screen reads them without a null check.
            w.vint((rules ?? new BattleRules()).PowerLevel); // Power level index, also applied to HP and damage.
            for (int i = 0; i < 7; ++i)
                w.dataRef(0, 0);
            w.vint(0); // Two DataReference lists.
            w.vint(0);
            for (int i = 0; i < 4; ++i)
                w.dataRef(0, 0);
            w.boolean(false);
            w.boolean(false);
            w.dataRef(Csv.Class.skin, BattleSimulation.battleSkin(character, skins.GetValueOrDefault(character, -1)));
            w.dataRef(0, 0);
            w.dataRef(0, 0);
            w.dataRef(0, 0);
        }

        w.boolean(false);
        w.boolean(false);
        w.@byte(0);
        for (int i = 0; i < 6; ++i)
            w.vint(0);
        w.boolean(false);
        for (int i = 0; i < 3; ++i)
            w.vint(0);
        for (int i = 0; i < 3; ++i)
            w.boolean(false);
        for (int i = 0; i < 3; ++i)
            w.vint(0); // Three empty DataReference lists.
        w.vint(0);
        w.boolean(false);
        for (int i = 0; i < 3; ++i)
            w.vint(0);
    }
}
