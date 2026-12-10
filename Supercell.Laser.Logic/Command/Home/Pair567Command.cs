namespace Supercell.Laser.Logic.Command.Home;
public sealed class Pair567Command : LogicCommand
{
    public override int CommandType => 567;

    // 567: Two Int. Decoder 0xee3754. Not stored, only logged.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        int x = stream.readInt();
        int y = stream.readInt();
        home.Listener.Info($"Command 567 {x} {y}");
    }
}
