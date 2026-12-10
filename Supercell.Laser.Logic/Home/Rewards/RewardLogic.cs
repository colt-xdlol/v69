using Supercell.Laser.Logic.Message.Home;

namespace Supercell.Laser.Logic.Home.Rewards;

// Brawl Pass (command 517) and Trophy World (command 664) claims, ported from
// v64 LogicClaimRankUpRewardCommand and LogicClaimTrophyWorldRewardCommand.
// Pure state transitions: the caller persists the avatar and sends the result.
public static class RewardLogic
{
    public const int PassPremium = 9, PassFree = 10, PassPlus = 12;

    public enum Status { Claimed, Rejected, Unsupported }

    // A claim result. Unsupported rewards still return an empty delivery so
    // the client leaves its waiting state, but the claim is not recorded.
    public sealed record Claim(Status Status, string Reason, DeliveryItemsMessage Message = null, GameMessage Refresh = null);

    static CsvTable Table(string name) => Csv.table("csv_logic/" + name + ".csv")
        ?? throw new InvalidDataException("Missing table " + name);
    static int Number(string value, int fallback = 0) => int.TryParse(value, out int n) ? n : fallback;

    // milestones.csv reward types (v64 ProcessReward) that map to wallet drops.
    static GatchaDrop PassDrop(int type, int count) => type switch
    {
        1 => new(GatchaDrop.Coins, count),
        16 or 44 => new(GatchaDrop.Gems, count),
        41 => new(GatchaDrop.PowerPoints, count),
        45 => new(GatchaDrop.Blings, count),
        // VAULT_RESOURCE_KEY..VAULT_BUDDY_KEY (V70 reward name parser 0x10e2074).
        >= 78 and <= 81 => new(GatchaDrop.ResourceKey + type - 78, Math.Max(1, count)),
        _ => null
    };

    public static Random Random { get; set; } = Random.Shared;
    public const int MegaBoxReward = 55, PassTierGemCost = 30;

    static DeliveryUnit PassUnit(int type, int count)
    {
        var drop = PassDrop(type, count);
        return drop == null ? null : new DeliveryUnit { Drops = { drop } };
    }

    // 536 LogicPurchaseBrawlPassProgressCommand (v64; V70 execute 0xed8234):
    // charges 30 gems, as v64 (a live client bought 52 tiers where 41 per tier
    // could not have been afforded), and moves the tokens to the end of the
    // current free-track tier. A rejected purchase resends the home so the
    // client, which already applied it locally, resynchronises.
    public static Claim PurchasePassTier(ClientAvatar avatar, int season)
    {
        var home = avatar.Home;
        var resync = new OwnHomeDataMessage(avatar);
        if (season != home.PassSeason) return new(Status.Rejected, $"season {season}, active {home.PassSeason}", null, resync);
        if (avatar.Gems < PassTierGemCost) return new(Status.Rejected, $"gems {avatar.Gems}, required {PassTierGemCost}", null, resync);
        var table = Table("milestones");
        for (int tier = 0; ; tier++)
        {
            int row = table.find($"Goal_{PassFree}_{season}_{tier}");
            if (row < 0) return new(Status.Rejected, "pass already complete", null, resync);
            int end = Number(table.value(row, "ProgressStart")) + Number(table.value(row, "Progress"));
            if (end <= home.PassTokens) continue;
            avatar.Gems -= PassTierGemCost;
            int before = home.PassTokens;
            home.PassTokens = end;
            return new(Status.Claimed, $"tier {tier}: tokens {before} -> {end} for {PassTierGemCost} gems");
        }
    }

    // trophy_world_milestones.csv reward types. Credits are power points in v64.
    static GatchaDrop TrophyWorldDrop(string type, int count) => type switch
    {
        "Coins" => new(GatchaDrop.Coins, count),
        "PowerPoints" or "Credits" => new(GatchaDrop.PowerPoints, count),
        "Bling" => new(GatchaDrop.Blings, count),
        _ => null
    };

    // Feature unlocks are derived from the claimed index on the client (v64).
    static readonly HashSet<string> trophyWorldFeatures = new() { "", "EventSlot", "DailyQuestsFeature", "QuestsFeature", "ClubFeature", "SpraySlot" };

    static PassTrack Track(ClientHome home, int track) => track switch
    {
        PassPremium => home.PassPremiumTrack,
        PassFree => home.PassFree,
        PassPlus => home.PassPlusTrack,
        _ => null
    };

    public static Claim ClaimPass(ClientAvatar avatar, int track, int season, int tier)
    {
        var home = avatar.Home;
        var bits = Track(home, track);
        if (bits == null) return new(Status.Rejected, $"unknown reward track {track}");
        if (season != home.PassSeason) return new(Status.Rejected, $"season {season}, active {home.PassSeason}");
        if (track == PassPremium && !home.PassPremium) return new(Status.Rejected, "premium pass not owned");
        if (track == PassPlus && !home.PassPlus) return new(Status.Rejected, "plus pass not owned");
        int bit = PassTrack.Bit(tier);
        if (tier < 0 || bit >= PassTrack.Bits) return new(Status.Rejected, $"tier {tier} out of range");
        if (bits.Get(bit)) return new(Status.Rejected, $"tier {tier} already claimed");

        var table = Table("milestones");
        int row = table.find($"Goal_{track}_{season}_{tier}");
        if (row < 0) return new(Status.Rejected, $"missing milestone Goal_{track}_{season}_{tier}");
        int required = Number(table.value(row, "ProgressStart")) + Number(table.value(row, "Progress"));
        if (home.PassTokens < required) return new(Status.Rejected, $"tokens {home.PassTokens}, required {required}");

        int type = Number(table.value(row, "PrimaryLvlUpRewardType"), -1);
        int count = Number(table.value(row, "PrimaryLvlUpRewardCount"));
        var message = new DeliveryItemsMessage(avatar)
        {
            RewardTrack = track, RewardForRank = bit, PassSeason = season, ClaimMode = DeliveryItemsMessage.ClaimRankUp
        };
        if (type == MegaBoxReward)
        {
            // V70 NEW_MEGA_BOX is the "MegaBox" random reward container: give it
            // unopened so the client plays the opening animation (command 571).
            var box = RandomRewardLogic.Roll("MegaBox", Random);
            avatar.Home.RandomRewards.Add(box);
            bits.Set(bit);
            return new(Status.Claimed, $"Goal_{track}_{season}_{tier}: Mega Box with {box.Offers.Count} rewards", message,
                new RandomRewardsMessage(avatar));
        }
        var unit = PassUnit(type, count);
        if (unit == null) return new(Status.Unsupported, $"pass reward type {type} is not supported", message);

        message.Units.Add(unit);
        foreach (var drop in unit.Drops)
            drop.Apply(avatar);
        bits.Set(bit);
        return new(Status.Claimed, $"Goal_{track}_{season}_{tier}: unit {unit.Type}, " +
            string.Join(", ", unit.Drops.Select(d => $"drop {d.Type} x{d.Count}")), message);
    }

    public static Claim ClaimTrophyWorld(ClientAvatar avatar, int index)
    {
        var home = avatar.Home;
        if (index <= home.TrophyWorldProgress) return new(Status.Rejected, $"milestone {index} already claimed (progress {home.TrophyWorldProgress})");
        var table = Table("trophy_world_milestones");
        int row = Enumerable.Range(0, table.size()).FirstOrDefault(r => Number(table.value(r, "Index"), -1) == index, -1);
        if (row < 0) return new(Status.Rejected, $"missing Trophy World milestone {index}");
        int required = Number(table.value(row, "TrophyCount"));
        int highest = Math.Max(avatar.Trophies, avatar.HighestTrophies);
        if (highest < required) return new(Status.Rejected, $"highest trophies {highest}, required {required}");

        string type = table.value(row, "RewardType");
        int count = Number(table.value(row, "RewardCount"));
        var message = new DeliveryItemsMessage(avatar)
        {
            RewardForRank = index, ClaimMode = DeliveryItemsMessage.ClaimTrophyWorld
        };
        var drop = TrophyWorldDrop(type, count);
        if (drop == null && !trophyWorldFeatures.Contains(type))
            return new(Status.Unsupported, $"Trophy World reward '{type}' is not supported", message);

        if (drop != null)
        {
            message.Units.Add(new DeliveryUnit { Drops = { drop } });
            drop.Apply(avatar);
        }
        home.TrophyWorldProgress = index;
        return new(Status.Claimed, $"Trophy World {index}: {(drop == null ? type : $"drop {drop.Type} x{drop.Count}")}", message);
    }
}
