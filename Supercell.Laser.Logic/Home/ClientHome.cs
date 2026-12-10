using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Home;
public sealed class ClientHome
{
    public int SelectedBrawler
    {
        get; set;
    }
    public int SelectedBrawlerCard
    {
        get; set;
    }
    public Vec<int> Team { get; } = new();
    public int FavoriteBrawler { get; set; } = -1;
    public int Thumbnail
    {
        get; set;
    }
    public int Frame { get; set; } = -1;
    public int Title { get; set; } = -1;
    public Map<int, int> SelectedSkins { get; set; } = new();
    public Map<int, BattleCard> BattleCards { get; set; } = new();

    public int PassSeason
    {
        get; set;
    }
    public int PassTokens
    {
        get; set;
    }
    public bool PassPremium
    {
        get; set;
    }
    public bool PassPlus { get; set; }
    // Claimed Brawl Pass tiers, 128 bits per track; tier t is bit t + 2 (as in v64).
    public PassTrack PassFree { get; set; } = new();
    public PassTrack PassPremiumTrack { get; set; } = new();
    public PassTrack PassPlusTrack { get; set; } = new();
    // Index of the last claimed Trophy World milestone (trophy_world_milestones.csv).
    public int TrophyWorldProgress { get; set; }
    // Unopened random reward containers (Mega Boxes), opened by command 571.
    public List<Supercell.Laser.Logic.Home.Rewards.ClaimableBox> RandomRewards { get; set; } = new();
    public int BasicPassPackage
    {
        get; set;
    }
    public int PlusPassPackage
    {
        get; set;
    }
    public int LobbyTheme
    {
        get; set;
    }
    public HashSet<int> OwnedBrawlers { get; } = new() { 0 };
    public HashSet<int> OwnedSkins { get; } = new();

    public bool OwnsBrawler(int id) => UnlockBrawlers || OwnedBrawlers.Contains(id);
    public bool OwnsSkin(SkinData skin) => UnlockSkins || OwnedSkins.Contains(skin.id) ||
        Csv.table(Csv.Class.character).value(skin.character, "DefaultSkin") == skin.name;

    public bool UnlockBrawlers
    {
        get; set;
    }
    public bool UnlockSkins
    {
        get; set;
    }
    public bool UnlockFrames
    {
        get; set;
    }
    public bool UnlockTitles
    {
        get; set;
    }
    public bool UnlockThumbnails
    {
        get; set;
    }
    public int EventDuration
    {
        get; set;
    }
    public IReadOnlyList<EventSlot> Events { get; set; } = Array.Empty<EventSlot>();
    public List<OfferBundle> OfferBundles { get; } = new();
    public Dictionary<int, int> OfferPurchases { get; } = new();

    public ClientHome()
    {
        GenerateOffers();
    }

    // Edit the shop here, as in v64. Keep IDs stable across restarts/releases.
    public void GenerateOffers()
    {
        OfferBundles.Clear();
        OfferBundles.Add(new OfferBundle
        {
            OfferId = 1,
            Title = "1000 гемов",
            Cost = 0,
            MaxPurchases = 1,
            Items = new[] { new LogicGemOffer(ShopItem.Gems, 1000) }
        });
        OfferBundles.Add(new OfferBundle
        {
            OfferId = 2,
            Title = "10000 гемов",
            Cost = 0,
            MaxPurchases = 1,
            Items = new[] { new LogicGemOffer(ShopItem.Gems, 10000) }
        });
        RefreshOffers();
    }

    public void RefreshOffers()
    {
        foreach (var bundle in OfferBundles)
            bundle.Purchased = bundle.MaxPurchases > 0 && OfferPurchases.GetValueOrDefault(bundle.OfferId) >= bundle.MaxPurchases;
    }

    public bool TryPurchase(ClientAvatar avatar, int offerId, DateTimeOffset now)
    {
        var bundle = OfferBundles.SingleOrDefault(o => o.OfferId == offerId);
        if (bundle == null || !bundle.IsAvailable(now) || bundle.Cost < 0 ||
            avatar.Gems < bundle.Cost || bundle.Items.Count == 0)
            return false;
        int purchases = OfferPurchases.GetValueOrDefault(offerId);
        if (bundle.MaxPurchases > 0 && purchases >= bundle.MaxPurchases)
            return false;

        int gems = avatar.Gems - bundle.Cost, coins = avatar.Coins;
        int powerPoints = avatar.PowerPoints, bling = avatar.Blings;
        var brawlers = new HashSet<int>();
        var skins = new List<SkinData>();
        var boxes = new List<ClaimableBox>();
        try
        {
            foreach (var item in bundle.Items)
            {
                if (item.Count <= 0) return false;
                switch (item.Type)
                {
                    case ShopItem.Gems: gems = checked(gems + item.Count); break;
                    case ShopItem.Coins: coins = checked(coins + item.Count); break;
                    case ShopItem.PowerPoints: powerPoints = checked(powerPoints + item.Count); break;
                    case ShopItem.Bling: bling = checked(bling + item.Count); break;
                    case ShopItem.Brawler:
                        if (item.Count != 1 || Csv.brawler(item.ItemId) == null ||
                            OwnsBrawler(item.ItemId) || !brawlers.Add(item.ItemId))
                            return false;
                        break;
                    case ShopItem.Skin:
                        if (item.Count != 1 || item.ItemId < 0 || item.ItemId >= Csv.skins().Count)
                            return false;
                        var skin = Csv.skins()[item.ItemId];
                        if (skin.disabled || skin.character < 0 || OwnsSkin(skin) || skins.Contains(skin))
                            return false;
                        skins.Add(skin);
                        break;
                    case ShopItem.MegaBox:
                        if (item.Count > 64 - RandomRewards.Count - boxes.Count) return false;
                        for (int i = 0; i < item.Count; i++)
                            boxes.Add(RandomRewardLogic.Roll("MegaBox", RewardLogic.Random));
                        break;
                    default: return false;
                }
            }

            if (skins.Any(skin => !OwnsBrawler(skin.character) && !brawlers.Contains(skin.character)))
                return false;
            OfferPurchases[offerId] = checked(purchases + 1);
        }
        catch (OverflowException)
        {
            return false;
        }

        avatar.Gems = gems;
        avatar.Coins = coins;
        avatar.PowerPoints = powerPoints;
        avatar.Blings = bling;
        OwnedBrawlers.UnionWith(brawlers);
        OwnedSkins.UnionWith(skins.Select(skin => skin.id));
        RandomRewards.AddRange(boxes);
        RefreshOffers();
        return true;
    }
}
