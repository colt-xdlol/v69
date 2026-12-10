namespace Supercell.Laser.Server.Settings;
public sealed class Configuration
{
    public static Configuration Instance { get; } = new();
    public NetworkSettings Network { get; init; } = new();
    public DatabaseSettings Database { get; init; } = new();
    public AccountSettings Accounts { get; init; } = new();
    public HomeSettings Home { get; init; } = new();
    public EventSettings Events { get; init; } = new();
    public PassSettings Pass { get; init; } = new();
    public BattleSettings Battle { get; init; } = new();
    public TrophySettings Trophies { get; init; } = new();
    public LeaderboardSettings Leaderboard { get; init; } = new();
}
