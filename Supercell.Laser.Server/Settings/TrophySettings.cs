namespace Supercell.Laser.Server.Settings;
public sealed class TrophySettings
{
    public IReadOnlyList<TrophyBracket> Brackets
    {
        get; init;
    } = new TrophyBracket[]
    {
        new(50, 20, 0),
        new(100, 16, -2),
        new(200, 16, -4),
        new(300, 16, -6),
        new(400, 16, -8),
        new(600, 16, -10),
        new(900, 16, -12),
        new(1000, 16, -14),
        new(1050, 14, -14),
        new(1100, 12, -16),
        new(1150, 10, -18),
        new(1200, 8, -20),
        new(1250, 6, -24),
        new(2147483647, 6, -26),
    };
}
