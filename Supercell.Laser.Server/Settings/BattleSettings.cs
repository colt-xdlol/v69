namespace Supercell.Laser.Server.Settings;
public sealed class BattleSettings
{
    public int ArenaSeconds { get; init; } = 150;
    public int LoadingSeconds { get; init; } = 20;
    public string Mode { get; init; } = "TagTeam";
    public int IdleSeconds { get; init; } = 30;
    public int BotBrawler { get; init; } = 0;
    public BattleRules Rules
    {
        get; init;
    } = new()
    {
        TickMs = 50,
        PinTicks = 40,
        PowerLevel = 10,
        StatIncreasePercent = 10,
        RoundTicks = 2400,
        RoundPauseTicks = 60,
        TwoWeaponForward = 50,
        TwoWeaponSidePercent = 70,
        ProjectileHeight = 300,
        MaxInputs = 240,
        MaxProjectiles = 128,
        CollisionStep = 25,
        HitRadius = 100,
        ProjectileEndTicks = 3,
        HeroRadius = 50,
    };
}
