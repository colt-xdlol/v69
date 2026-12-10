namespace Supercell.Laser.Logic.Message.Home;
public sealed class PlayerProfileMessage(ClientAvatar player) : GameMessage
{
    public override int MessageType => 24113;
    public override int Version => 0;

    // PlayerProfile (24113). Message encoder 0x1088b64, profile body 0x10883ec.
    public override void Encode()
    {
        Writer w = new(Stream);
        w.vint(player.HighId);
        w.vint(player.LowId);
        w.dataRef(Csv.Class.character, player.Home.FavoriteBrawler >= 0 ? player.Home.FavoriteBrawler : player.Home.SelectedBrawler); // Battle card brawler.
        w.dataRef(0, 0);
        // Brawler entries, encoder 0x1074ffc.
        Vec<BrawlerData> owned = new();
        if (player.Home.UnlockBrawlers)
        {
            owned = Csv.brawlers();
        }
        else
        {
            owned.Add(new(player.Home.SelectedBrawler, player.Home.SelectedBrawlerCard));
        }

        w.vint((int)(owned.size()));
        foreach (var brawler in owned)
        {
            w.dataRef(Csv.Class.character, brawler.character);
            var skin = player.Home.SelectedSkins.find(brawler.character);
            if (skin != player.Home.SelectedSkins.end())
            {
                w.dataRef(Csv.Class.skin, skin.second);
            }
            else
            {
                w.dataRef(0, 0);
            }

            w.vint(0); // Trophies.
            w.vint(0); // Highest trophies.
            w.vint(1); // Power level.
            w.vint(0);
            w.vint(0);
        }

        // Statistics as key and value pairs, keys follow laser v5x. Key 8 is showdown wins.
        Vec<(int, int)> stats = new()
        {
            (3, player.Trophies),
            (4, player.Trophies),
        };
        w.vint((int)(stats.size()));
        foreach (var (key, value) in stats)
        {
            w.vint(key);
            w.vint(value);
        }

        // ClientAvatar display data, encoder 0x105d498.
        w.str(player.Name);
        w.vint(100);
        w.vint(28000000); // Thumbnail, class 28 row 0.
        w.vint(43000000); // Name color, class 43 row 0.
        w.vint(-1);
        w.boolean(false);
        w.vint(0);
        w.vint(0);
        w.boolean(false);
        w.str("");
        w.vint(0);
        w.vint(0);
        w.vint(0);
        for (int i = 0; i < 7; ++i)
        {
            w.dataRef(0, 0);
        }

        w.vint(0);
        w.str("");
        w.str("");
        w.boolean(false); // Club.
        w.dataRef(0, 0);
        w.vint(0);
    }
}
