namespace Supercell.Laser.Server;
public static class Resources
{
    public static ClientHome CreateHome()
    {
        var config = Configuration.Instance;
        return new ClientHome
        {
            PassSeason = config.Pass.Season,
            PassTokens = config.Pass.Tokens,
            PassPremium = config.Pass.Premium,
            PassPlus = config.Pass.Plus,
            BasicPassPackage = config.Pass.BasicPackage,
            PlusPassPackage = config.Pass.PlusPackage,
            LobbyTheme = config.Home.LobbyTheme,
            UnlockBrawlers = config.Accounts.UnlockBrawlers,
            UnlockSkins = config.Accounts.UnlockSkins,
            UnlockFrames = config.Accounts.UnlockFrames,
            UnlockTitles = config.Accounts.UnlockTitles,
            UnlockThumbnails = config.Accounts.UnlockThumbnails,
            EventDuration = config.Events.Duration,
            Events = config.Events.Slots
        };
    }
}
