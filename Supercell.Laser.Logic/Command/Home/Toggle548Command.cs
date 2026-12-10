namespace Supercell.Laser.Logic.Command.Home;
public sealed class Toggle548Command : LogicCommand
{
    public override int CommandType => 548;

    // 548: Boolean. Decoder 0xee482c. Not stored.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        stream.readBoolean();
    }
}
