using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Server.Database;

internal sealed record V69PlayerState
{
    public ulong Id { get; init; }
    public string Token { get; init; }
    public string Name { get; init; }
    public int Gems { get; init; }
    public int Coins { get; init; }
    public int PowerPoints { get; init; }
    public int Blings { get; init; }
    public int[] VaultKeys { get; init; }
    public int Trophies { get; init; }
    public int HighestTrophies { get; init; }
    public int SelectedBrawler { get; init; }
    public int[] Team { get; init; }
    public int Thumbnail { get; init; }
    public int Frame { get; init; }
    public int Title { get; init; }
    public int FavoriteBrawler { get; init; }
    public Dictionary<int, int> SelectedSkins { get; init; }
    public int[] OwnedBrawlers { get; init; }
    public int[] OwnedSkins { get; init; }
    public Dictionary<int, int> OfferPurchases { get; init; }
    public string RandomRewards { get; init; }
    public int PassTokens { get; init; }
    public int PassSeason { get; init; }
    public bool PassPremium { get; init; }
    public bool PassPlus { get; init; }
    public string PassFreeTrack { get; init; }
    public string PassPremiumTrack { get; init; }
    public string PassPlusTrack { get; init; }
    public int TrophyWorldProgress { get; init; }

    public static V69PlayerState Capture(ClientAvatar avatar)
    {
        var home = avatar.Home;
        return new()
        {
            Id = avatar.Id, Token = avatar.Token, Name = avatar.Name,
            Gems = avatar.Gems, Coins = avatar.Coins, PowerPoints = avatar.PowerPoints, Blings = avatar.Blings,
            VaultKeys = avatar.VaultKeys.ToArray(),
            Trophies = avatar.Trophies, HighestTrophies = avatar.HighestTrophies,
            SelectedBrawler = home.SelectedBrawler, Team = home.Team.ToArray(),
            Thumbnail = home.Thumbnail, Frame = home.Frame, Title = home.Title, FavoriteBrawler = home.FavoriteBrawler,
            SelectedSkins = new(home.SelectedSkins),
            OwnedBrawlers = home.OwnedBrawlers.ToArray(), OwnedSkins = home.OwnedSkins.ToArray(),
            OfferPurchases = new(home.OfferPurchases),
            RandomRewards = ClaimableBox.FormatList(home.RandomRewards),
            PassTokens = home.PassTokens, PassSeason = home.PassSeason, PassPremium = home.PassPremium, PassPlus = home.PassPlus,
            PassFreeTrack = home.PassFree.ToString(), PassPremiumTrack = home.PassPremiumTrack.ToString(),
            PassPlusTrack = home.PassPlusTrack.ToString(), TrophyWorldProgress = home.TrophyWorldProgress
        };
    }

    public void Restore(ClientAvatar avatar)
    {
        avatar.Name = Name;
        avatar.Gems = Gems;
        avatar.Coins = Coins;
        avatar.PowerPoints = PowerPoints;
        avatar.Blings = Blings;
        VaultKeys.CopyTo(avatar.VaultKeys, 0);
        avatar.Trophies = Trophies;
        avatar.HighestTrophies = HighestTrophies;

        var home = avatar.Home;
        home.SelectedBrawler = SelectedBrawler;
        home.SelectedBrawlerCard = Csv.brawler(SelectedBrawler)?.card ?? 0;
        home.Team.Clear();
        home.Team.AddRange(Team);
        home.Thumbnail = Thumbnail;
        home.Frame = Frame;
        home.Title = Title;
        home.FavoriteBrawler = FavoriteBrawler;
        home.SelectedSkins.Clear();
        foreach (var (brawler, skin) in SelectedSkins)
            home.SelectedSkins.Add(brawler, skin);
        home.OwnedBrawlers.Clear();
        home.OwnedBrawlers.UnionWith(OwnedBrawlers);
        home.OwnedSkins.Clear();
        home.OwnedSkins.UnionWith(OwnedSkins);
        home.OfferPurchases.Clear();
        foreach (var (offer, count) in OfferPurchases)
            home.OfferPurchases.Add(offer, count);
        home.RefreshOffers();
        home.RandomRewards = ClaimableBox.ParseList(RandomRewards);
        home.PassTokens = PassTokens;
        home.PassSeason = PassSeason;
        home.PassPremium = PassPremium;
        home.PassPlus = PassPlus;
        home.PassFree = PassTrack.Parse(PassFreeTrack);
        home.PassPremiumTrack = PassTrack.Parse(PassPremiumTrack);
        home.PassPlusTrack = PassTrack.Parse(PassPlusTrack);
        home.TrophyWorldProgress = TrophyWorldProgress;
    }
}
