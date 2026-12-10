namespace Supercell.Laser.Server.Settings;
public sealed class DatabaseSettings
{
    public string Host { get; init; } = "";
    public uint Port { get; init; } = 3306;
    public string Socket { get; init; } = "127.0.0.1";
    public string User { get; init; } = "admin";
    public string Password { get; init; } = "1928374650";
    public string Name { get; init; } = "bsa";
    public uint Timeout { get; init; } = 5;
}
