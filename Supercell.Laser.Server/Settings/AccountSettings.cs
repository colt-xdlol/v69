namespace Supercell.Laser.Server.Settings;
public sealed class AccountSettings
{
    public int Brawler { get; init; } = 0;
    public int UnlockCard { get; init; } = 0;
    public int Trophies { get; init; } = 15;
    public int Gems { get; init; } = 1000;
    public bool UnlockBrawlers { get; init; } = true;
    public bool UnlockSkins { get; init; } = true;
    public bool UnlockFrames { get; init; } = true;
    public bool UnlockTitles { get; init; } = true;
    public bool UnlockThumbnails { get; init; } = true;
}
