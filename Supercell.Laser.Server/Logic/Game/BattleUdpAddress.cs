namespace Supercell.Laser.Server.Logic.Game;

public static class BattleUdpAddress
{
    public static string For(Connection connection)
    {
        string configured = Environment.GetEnvironmentVariable("BSA_UDP_ADDRESS");
        if (string.IsNullOrWhiteSpace(configured)) configured = Configuration.Instance.Network.UdpAddress;
        if (!string.IsNullOrWhiteSpace(configured)) return configured;

        // Use the same server IP through which this client reached TCP.
        // A fixed LAN IP becomes stale whenever the machine changes networks.
        if (connection.handle.LocalEndPoint is IPEndPoint endpoint)
        {
            var address = endpoint.Address;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (!IPAddress.Any.Equals(address) && !IPAddress.IPv6Any.Equals(address))
                return address.ToString();
        }
        throw new InvalidOperationException("Cannot determine battle UDP address; set BSA_UDP_ADDRESS");
    }
}