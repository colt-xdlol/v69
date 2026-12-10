namespace Supercell.Laser.Logic.Message.Home;
public sealed class AvatarNameFailedMessage() : GameMessage
{
    public override int MessageType => 20205;

    public override void Encode()
    {
        new Writer(Stream).int_(1);
    }
}
