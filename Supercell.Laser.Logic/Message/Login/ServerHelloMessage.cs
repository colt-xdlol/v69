namespace Supercell.Laser.Logic.Message.Login;
public sealed class ServerHelloMessage(byte[] session) : GameMessage
{
    public override int MessageType => 20100;

    public override void Encode() => Stream.writeBytes(session);
}
