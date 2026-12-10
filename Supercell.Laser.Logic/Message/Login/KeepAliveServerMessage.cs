namespace Supercell.Laser.Logic.Message.Login;
public sealed class KeepAliveServerMessage : GameMessage
{
    public override int MessageType => 20108;

    public override void Encode()
    {
    }
}
