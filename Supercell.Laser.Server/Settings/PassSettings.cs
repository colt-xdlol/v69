namespace Supercell.Laser.Server.Settings;
public sealed class PassSettings
{
    public int Season { get; init; } = 56;
    public int Tokens { get; init; } = 0;
    public bool Premium { get; init; } = false;
    public bool Plus { get; init; } = false;
    // Brawl Pass tokens earned per rated battle, and the extra for a win
    // (Showdown: places 1-4 count as a win).
    public int TokensPerBattle { get; init; } = 20;
    public int TokensPerWin { get; init; } = 20;
    public int BasicPackage { get; init; } = 586;
    public int PlusPackage { get; init; } = 587;
}
