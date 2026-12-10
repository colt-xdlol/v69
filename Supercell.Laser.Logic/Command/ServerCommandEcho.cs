namespace Supercell.Laser.Logic.Command;

// Server commands echoed back by the client (v64 LogicGiveDeliveryItemsCommand
// Echo). Layouts follow the V70 decoders: 201 0xeea52c, 203 0xeed9dc,
// each followed by the server command tail 0xef3d18.
public static class ServerCommandEcho
{
    public static bool Skip(int type, Stream s)
    {
        if (type == 228) { SkipRandomRewards(s); return true; }
        switch (type)
        {
            case 201: // LogicChangeAvatarNameCommand.
                s.readString(); s.readVInt(); s.readString();
                break;
            case 203: // LogicGiveDeliveryItemsCommand.
                s.readVInt();
                for (int units = Count(s); units > 0; units--)
                {
                    s.readVInt();
                    for (int drops = Count(s); drops > 0; drops--)
                    {
                        s.readVInt(); s.readDataReference(); s.readVInt();
                        s.readDataReference(); s.readDataReference(); s.readDataReference();
                        for (int i = 0; i < 6; i++) s.readVInt();
                        s.readBoolean();
                    }
                }
                if (s.readBoolean()) throw new InvalidDataException("Forced drops are never sent by this server");
                for (int i = 0; i < 4; i++) s.readVInt();
                s.readBoolean(); s.readBoolean();
                s.readDataReference();
                for (int i = 0; i < 3; i++) s.readVInt();
                s.readBoolean(); s.readBoolean();
                s.readVInt(); s.readVInt(); s.readBoolean();
                break;
            default:
                return false;
        }
        s.readVInt(); // Server command ID.
        s.readVInt(); s.readVInt(); s.readLogicLong(); // Common command header.
        return true;
    }

    // 228 LogicRefreshRandomRewardsCommand (0xef3168): the tail comes first, then
    // the optional manager in the layout RandomRewardsMessage sends.
    static void SkipRandomRewards(Stream s)
    {
        s.readVInt(); s.readVInt(); s.readVInt(); s.readLogicLong();
        if (!s.readBoolean()) return;
        void Slots() { for (int n = Count(s); n > 0; n--) { s.readDataReference(); s.readVInt(); s.readVInt(); } }
        void Ints() { for (int n = Count(s); n > 0; n--) s.readVInt(); }
        Slots();
        for (int boxes = Count(s); boxes > 0; boxes--)
        {
            if (!s.readBoolean()) continue;
            s.readDataReference();
            for (int offers = Count(s); offers > 0; offers--) { s.readVInt(); s.readVInt(); s.readDataReference(); s.readVInt(); }
            s.readVInt(); s.readVInt();
            Ints();
        }
        s.readInt();
        s.readBoolean(); s.readVInt(); s.readVInt(); s.readVInt();
        Ints(); s.readVInt(); Ints(); Ints(); Ints();
        s.readVInt(); s.readBoolean();
        Slots();
        if (Count(s) != 0) throw new InvalidDataException("Unexpected V70 random reward list in echo");
        Slots();
    }

    static int Count(Stream s)
    {
        int n = s.readVInt();
        if (n < 0 || n > 64) throw new InvalidDataException("Invalid echoed delivery count");
        return n;
    }
}
