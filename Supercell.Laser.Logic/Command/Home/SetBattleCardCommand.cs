namespace Supercell.Laser.Logic.Command.Home;
public sealed class SetBattleCardCommand : LogicCommand
{
    public override int CommandType => 568;

    // Command 568 slot type to battle card slot (setters 0xeb62e0..0xeb6310).
    public static int cardSlot(int type)
    {
        if (type == 0)
            return 0;
        if (type >= 1 && type <= 4)
            return 1;
        if (type == 5)
            return 2;
        if (type == 10)
            return 3;
        if (type == 15)
            return 4;
        return -1;
    }

    // 568: Owner and item DataReference, Boolean, VInt slot type. Decoder 0xee2b08.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        var owner = stream.readDataReference();
        var item = stream.readDataReference();
        bool flag = stream.readBoolean();
        int slot = cardSlot(stream.readVInt());
        if (slot < 0 || (owner[0] != 0 && (owner[0] != Csv.Class.character || Csv.brawler(owner[1]) == null)))
            return;
        int key = owner[0] == 0 ? -1 : owner[1];
        if (!player.Home.BattleCards.ContainsKey(key))
            player.Home.BattleCards[key] = new();
        var card = player.Home.BattleCards[key];
        card.items[slot] = item;
        card.flags[slot] = flag;
        home.Listener.AvatarChanged(player);
    }
}
