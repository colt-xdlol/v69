namespace Supercell.Laser.Logic.Message.Leaderboard;
public sealed class LeaderboardMessage(int type, int[] brawler, int extra, Vec<LeaderboardEntry> rows) : GameMessage
{
    public override int MessageType => 24403;
    public override int Version => 0;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.vint(type); // +144: tab, echoed from the request.
        w.vint(extra); // +148.
        w.dataRef(brawler[0], brawler[1]); // +152: brawler of the brawler tab.
        w.str(""); // +160: region.
        w.vint((int)(rows.size()));
        for (int i = 0; i < rows.size(); ++i)
        { // Entry, decoder 0x10a8698.
            var row = rows[i];
            int rank = (int)(i) + 1;
            w.boolean(false); // Club (0x10a7ba8): name, VInt badge, DataReference.
            w.vint(row.Trophies); // +24.
            w.vint(rank); // +28.
            w.boolean(true); // ClientAvatar (0x10a8290): String, then PlayerDisplayData (0x105d554).
            w.str("");
            w.str(row.Name);
            w.vint(100);
            w.vint(28000000 + row.Thumbnail);
            w.vint(43000000); // Name color.
            w.vint(-1);
            w.boolean(false);
            w.vint(0);
            w.vint(0);
            w.vint(rank); // +16.
            w.boolean(true); // LogicLong player ID.
            w.int_((int)(row.Id >> 32));
            w.int_((int)(row.Id));
            w.vint(row.Trophies); // +20: score shown in the row.
        }

        for (int i = 0; i < 4; ++i)
            w.vint(0);
        w.str("");
    }
}
