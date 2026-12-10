namespace Supercell.Laser.Server.Networking;

// Entry point for the patched V69 client; shared messaging drives both battle engines.
public static class MenuGateway
{
    public static ClientAvatar CreatePlayer(ulong id, string token)
    {
        var player = new ClientAvatar
        {
            Id = id, Token = token, Name = "Laser", Gems = 1000,
            Trophies = 1, HighestTrophies = 1
        };
        V69Shop.Populate(player.Home);
        player.Home.LobbyTheme = 41000000;
        player.Home.BasicPassPackage = 586;
        player.Home.PlusPassPackage = 587;
        player.Home.Events = Configuration.Instance.Events.Slots;
        player.Home.EventDuration = Configuration.Instance.Events.Duration;
        return player;
    }

    public static int Run(string[] args)
    {
        int port = 9339;
        foreach (string arg in args)
            if (!int.TryParse(arg, out port) || port is < 1 or > 65535)
                throw new ArgumentException("Usage: Supercell.Laser.Server [port]");
        Csv.load(Configuration.Instance.Network.AssetsDir);
        Battles.start();
        Logger.Info($"Supercell.Laser V69.229: TCP {port}, UDP {Configuration.Instance.Network.UdpPort}");
        TCPGateway.Run(port, 128, plaintext: true);
        return 0;
    }
}
