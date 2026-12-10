namespace Supercell.Laser.Logic.Command.Home;
public sealed class ViewBrawlerCommand : LogicCommand
{
    public override int CommandType => 522;

    // 522: DataReference, Int. Decoder 0xed6000. Not stored.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        stream.readDataReference();
        stream.readInt();
    }
}
