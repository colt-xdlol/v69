namespace Supercell.Laser.Server.Settings;
public sealed class NetworkSettings
{
    public int TcpPort { get; init; } = 9339;
    public int Backlog { get; init; } = 128;
    public string KeyFile { get; init; } = "Keys/server.key";
    public string AssetsDir { get; init; } = Path.Combine(AppContext.BaseDirectory, "Assets");
    public int UdpPort { get; init; } = 9339;
    // If unset, advertise the address of the TCP connection the client used.
    // Set BSA_UDP_ADDRESS when the UDP endpoint is behind a different public IP.
    public string UdpAddress { get; init; } = "";
}
