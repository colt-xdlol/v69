namespace Supercell.Laser.Logic.Command.Home;
public sealed class Counter845Command : LogicCommand
{
    public override int CommandType => 845;

    // 845: VInt. Decoder 0xecd140. Not stored.
    public override void Execute(Stream stream, HomeMode home)
    {
        ClientAvatar player = home.Avatar;
        stream.readVInt();
    }
}
