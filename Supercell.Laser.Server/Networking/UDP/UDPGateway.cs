namespace Supercell.Laser.Server.Networking.UDP;
public static class UDPGateway
{
    public static void Send(Socket socket, IPEndPoint peer, long session, GameMessage message)
        => socket.SendTo(Encode(session, message), peer);

    public static byte[] Encode(long session, GameMessage message)
    {
        byte[] body = message.GetPayload();
        Stream packet = new();
        packet.writeLongLong(session);
        packet.writeShort(0);
        packet.writeVInt(message.MessageType);
        packet.writeVInt(body.Length);
        packet.buffer.AddRange(body);
        return packet.buffer.ToArray();
    }
}
