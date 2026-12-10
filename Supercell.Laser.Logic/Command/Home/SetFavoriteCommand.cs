namespace Supercell.Laser.Logic.Command.Home;
public sealed class SetFavoriteCommand : LogicCommand
{
    public override int CommandType => 570;

    // 570: DataReference of the favorite brawler. Decoder 0xee1a60.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        var reference = stream.readDataReference();
        if (reference[0] != Csv.Class.character || Csv.brawler(reference[1]) == null)
            return;
        player.Home.FavoriteBrawler = reference[1];
        home.Listener.AvatarChanged(player);
    }
}
