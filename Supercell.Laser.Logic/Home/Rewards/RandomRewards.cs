using Supercell.Laser.Logic.Message.Home;

namespace Supercell.Laser.Logic.Home.Rewards;

// One offer inside a claimable container: the random_rewards.csv row it was
// rolled from (shown by the client), the LogicGemOffer type and the drop it gives.
public sealed record RandomOffer(int Row, int OfferType, int Count, int DropType);

// An unopened container (random_reward_containers.csv row), ported from v64
// ClaimableRandomReward. Contents are rolled when it is given, because the
// client plays the opening animation from them.
public sealed class ClaimableBox
{
    public int Container { get; init; }
    public List<RandomOffer> Offers { get; } = new();

    public override string ToString() => Container + ":" + string.Join(';', Offers.Select(o => $"{o.Row},{o.OfferType},{o.Count},{o.DropType}"));

    public static List<ClaimableBox> ParseList(string value)
    {
        var boxes = new List<ClaimableBox>();
        foreach (var part in (value ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries))
        {
            var head = part.Split(':', 2);
            if (head.Length != 2 || !int.TryParse(head[0], out int container)) continue;
            var box = new ClaimableBox { Container = container };
            foreach (var offer in head[1].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var n = offer.Split(',').Select(v => int.TryParse(v, out int x) ? x : int.MinValue).ToArray();
                if (n.Length == 4 && n.All(x => x != int.MinValue) && n[2] > 0) box.Offers.Add(new(n[0], n[1], n[2], n[3]));
            }
            if (box.Offers.Count > 0) boxes.Add(box);
        }
        return boxes;
    }
    public static string FormatList(IEnumerable<ClaimableBox> boxes) => string.Join('|', boxes);
}

// Random reward containers (v64 RandomRewardManager): command 228 lists the
// unopened containers, command 571 opens the first one.
public static class RandomRewardLogic
{
    public const int ContainerClass = 80, RewardClass = 79, OpenedDelivery = 5;

    static CsvTable Table(string name) => Csv.table("csv_logic/" + name + ".csv")
        ?? throw new InvalidDataException("Missing table " + name);
    static int Number(string value) => int.TryParse(value, out int n) ? n : 0;

    // random_rewards.csv TypeName -> (LogicGemOffer type, drop type); only the
    // currencies this server stores. Others use the row's Fallback, as v64 does.
    static (int Offer, int Drop)? Currency(string type) => type switch
    {
        "Coins" => (1, GatchaDrop.Coins),
        "PowerPoints" => (41, GatchaDrop.PowerPoints),
        "Bling" => (45, GatchaDrop.Blings),
        "Gems" => (16, GatchaDrop.Gems),
        _ => null
    };

    static RandomOffer Offer(CsvTable table, int row, Random random)
    {
        if (Currency(table.value(row, "TypeName")) is { } direct)
        {
            int min = Number(table.value(row, "AmountMin")), max = Math.Max(min, Number(table.value(row, "AmountMax")));
            return min > 0 ? new(row, direct.Offer, random.Next(min, max + 1), direct.Drop) : null;
        }
        int fallback = Number(table.value(row, "FallbackAmount"));
        return Currency(table.value(row, "FallbackTypeName")) is { } f && fallback > 0 ? new(row, f.Offer, fallback, f.Drop) : null;
    }

    // Rolls a container from the TicketsIn<Name> weights of random_rewards.csv.
    public static ClaimableBox Roll(string containerName, Random random)
    {
        var containers = Table("random_reward_containers");
        int container = containers.find(containerName);
        if (container < 0) throw new InvalidDataException("Unknown container " + containerName);
        int draws = Math.Clamp(Number(containers.value(container, "MultiDropCount")), 1, 32);
        var rewards = Table("random_rewards");
        var pool = Enumerable.Range(0, rewards.size())
            .Select(row => (Row: row, Tickets: Number(rewards.value(row, "TicketsIn" + containerName))))
            .Where(r => r.Tickets > 0 && Offer(rewards, r.Row, new Random(0)) != null).ToArray();
        if (pool.Length == 0) throw new InvalidDataException("No rewards for " + containerName);
        int total = pool.Sum(r => r.Tickets);
        var box = new ClaimableBox { Container = container };
        for (int i = 0; i < draws; i++)
        {
            int ticket = random.Next(total);
            var pick = pool.First(r => (ticket -= r.Tickets) < 0);
            box.Offers.Add(Offer(rewards, pick.Row, random));
        }
        return box;
    }

    // 571: opens the first container, applies its drops and returns the delivery.
    public static RewardLogic.Claim Open(ClientAvatar avatar)
    {
        var boxes = avatar.Home.RandomRewards;
        if (boxes.Count == 0) return new(RewardLogic.Status.Rejected, "no unopened container", null, new RandomRewardsMessage(avatar));
        var box = boxes[0];
        boxes.RemoveAt(0);
        var unit = new DeliveryUnit();
        foreach (var offer in box.Offers)
        {
            var drop = new GatchaDrop(offer.DropType, offer.Count);
            drop.Apply(avatar);
            unit.Drops.Add(drop);
        }
        // DeliveryPopupType-like field +0x4c = 5: the opening animation already showed the items (v64 Unk76).
        var message = new DeliveryItemsMessage(avatar) { Field4c = OpenedDelivery };
        message.Units.Add(unit);
        return new(RewardLogic.Status.Claimed, $"opened container {box.Container}: " +
            string.Join(", ", box.Offers.Select(o => $"drop {o.DropType} x{o.Count}")), message, new RandomRewardsMessage(avatar));
    }
}
