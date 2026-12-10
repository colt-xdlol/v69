namespace Supercell.Laser.Logic.Message.Battle;
public sealed class UdpConnectionInfoMessage(int port, string address, long session) : GameMessage
{
    public override int MessageType => 24112;

    public override void Encode()
    {
        Writer writer = new(Stream);
        writer.vint(port);
        writer.str(address);
        byte[] id = new byte[10];
        System.Buffers.Binary.BinaryPrimitives.WriteInt64BigEndian(id, session);
        writer.bytes(id);
        writer.bytes(Array.Empty<byte>());
    }
}
