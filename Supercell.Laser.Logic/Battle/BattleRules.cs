namespace Supercell.Laser.Logic.Battle;
public sealed record BattleRules
{
    public int TickMs { get; init; } = 50;
    public int PinTicks { get; init; } = 40;
    public int PowerLevel { get; init; } = 10;
    public int StatIncreasePercent { get; init; } = 10;
    public int RoundTicks { get; init; } = 2400;
    public int RoundPauseTicks { get; init; } = 60;
    public int TwoWeaponForward { get; init; } = 50;
    public int TwoWeaponSidePercent { get; init; } = 70;
    public int ProjectileHeight { get; init; } = 300;
    public int MaxInputs { get; init; } = 240;
    public int MaxProjectiles { get; init; } = 128;
    public int CollisionStep { get; init; } = 25;
    public int HitRadius { get; init; } = 100;
    public int ProjectileEndTicks { get; init; } = 3;
    public int HeroRadius { get; init; } = 50;
}
