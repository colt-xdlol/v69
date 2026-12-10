namespace Supercell.Laser.Logic.Command.Home;
public sealed class SelectBrawlerCommand : LogicCommand
{
    public override int CommandType => 525;

    // 525: DataReference, Byte team slot (0 normally, 0..2 in duels). Decoder 0xee11d0.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        var reference = stream.readDataReference();
        int index = stream.readByte();
        var brawler = reference[0] == Csv.Class.character ? Csv.brawler(reference[1]) : null;
        if (brawler == null || !player.Home.OwnsBrawler(brawler.character) || index >= 16)
            return;
        player.Home.Team.resize(Math.Max(player.Home.Team.size(), index + 1), -1);
        player.Home.Team[index] = brawler.character;
        if (index == 0)
        {
            player.Home.SelectedBrawler = brawler.character;
            player.Home.SelectedBrawlerCard = brawler.card;
        }

        home.Listener.AvatarChanged(player);
    }
}
