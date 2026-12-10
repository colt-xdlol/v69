namespace Supercell.Laser.Server.Networking;
public static class TCPGateway
{
    public static void Run(int port, int backlog, bool plaintext)
    {
        using Socket listener = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        listener.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        listener.Bind(new IPEndPoint(IPAddress.Any, port));
        listener.Listen(backlog);
        while (true)
        {
            var socket = listener.Accept();
            _ = Task.Run(() => Messaging.Handle(socket, plaintext));
        }
    }
}
