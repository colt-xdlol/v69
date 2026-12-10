namespace Supercell.Laser.Logic.Command.Home;
public sealed class SetThumbnailCommand : LogicCommand
{
    public override int CommandType => 505;

    // 505: DataReference of the profile icon. Decoder 0xee44f4.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        var reference = stream.readDataReference();
        if (reference[0] != Csv.Class.thumbnail || reference[1] < 0 || (int)(reference[1]) >= Csv.thumbnails().size())
            return;
        player.Home.Thumbnail = reference[1];
        home.Listener.AvatarChanged(player);
    }
}
