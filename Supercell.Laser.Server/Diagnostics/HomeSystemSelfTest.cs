namespace Supercell.Laser.Server.Diagnostics;
public static class HomeSystemSelfTest
{
    public static void Run(Action<bool, string> assert)
    {
        var first = new ClientAvatar
        {
            Gems = 100
        };
        var second = new ClientAvatar
        {
            Gems = 100
        };
        var now = DateTimeOffset.UtcNow;
        assert(first.Home.TryPurchase(first, 1, now), "First gift purchase");
        assert(first.Gems == 1100, "Gift reward");
        assert(!first.Home.TryPurchase(first, 1, now), "Reject duplicate gift");
        assert(first.Gems == 1100 && first.Home.OfferPurchases[1] == 1, "Duplicate does not change balance");
        assert(!second.Home.OfferBundles[0].Purchased && second.Home.OfferPurchases.Count == 0, "Shop is per account");
        assert(second.Home.TryPurchase(second, 1, now), "Other player can claim gift");
        assert(!first.Home.TryPurchase(first, 999, now), "Reject unknown offer");
        assert(second.Home.TryPurchase(second, 2, now) && second.Gems == 11100 && !second.Home.TryPurchase(second, 2, now),
            "Free 10000 gems offer, once per account");
        first.Home.OfferBundles.Add(new OfferBundle { OfferId = 102, Cost = 1200, Items = new[] { new LogicGemOffer(ShopItem.Gems, 1500) } });
        assert(!first.Home.TryPurchase(first, 102, now), "Reject unaffordable offer");
        first.Home.OfferBundles.Add(new OfferBundle { OfferId = 103, Cost = 100, MaxPurchases = 2, Items = new[] { new LogicGemOffer(ShopItem.Gems, 150), new LogicGemOffer(ShopItem.Gems, 50) } });
        assert(first.Home.TryPurchase(first, 103, now) && first.Gems == 1200, "Bundle price and rewards");
        assert(first.Home.TryPurchase(first, 103, now) && !first.Home.TryPurchase(first, 103, now), "Finite purchase limit");
        first.Home.GenerateOffers();
        assert(!first.Home.TryPurchase(first, 1, now), "Regeneration preserves claimed state");
        first.Home.OfferBundles.Add(new OfferBundle { OfferId = 104, EndsAt = now, Items = new[] { new LogicGemOffer(ShopItem.Gems, 10) } });
        assert(!first.Home.TryPurchase(first, 104, now), "Reject expired offer");
        first.Home.OfferBundles.Add(new OfferBundle { OfferId = 105, StartsAt = now.AddDays(1), Items = new[] { new LogicGemOffer(ShopItem.Gems, 10) } });
        assert(!first.Home.TryPurchase(first, 105, now), "Reject future offer");
        var overflow = new ClientAvatar
        {
            Gems = int.MaxValue
        };
        assert(!overflow.Home.TryPurchase(overflow, 1, now) && overflow.Gems == int.MaxValue && overflow.Home.OfferPurchases.Count == 0, "Overflow leaves state unchanged");
        var listener = new RecordingListener();
        var home = new HomeMode(new ClientAvatar(), listener);
        var command = CommandFactory.Create(505);
        var input = new Stream();
        input.writeDataReference(Csv.Class.thumbnail, 3);
        command.Execute(new Stream(input.buffer.ToArray()), home);
        assert(home.Avatar.Home.Thumbnail == 3 && listener.Saves == 1, "Command uses listener for persistence");
        var purchase = new Stream();
        for (int i = 0; i < 4; i++)
            purchase.writeVInt(i == 0 ? 1 : 0);
        CommandFactory.Create(515).Execute(new Stream(purchase.buffer.ToArray()), home);
        assert(listener.OfferId == 0, "Shop seen command (515) does not purchase");
        var buy = new Stream();
        buy.writeVInt(0); // Offer index 0: offer ID 1.
        buy.writeDataReference(0, 0); buy.writeDataReference(0, 0); buy.writeVInt(0);
        buy.writeDataReference(0, 0); buy.writeVInt(0); buy.writeDataReference(0, 0);
        CommandFactory.Create(519).Execute(new Stream(buy.buffer.ToArray()), home);
        assert(listener.OfferId == 1 && listener.Sent.Count == 1, "Purchase command (519) delegates to listener and delivers");
        var wireMessage = new MatchmakingStatusMessage(3, 1, 2);
        byte[] frame = UDPGateway.Encode(123456789, wireMessage);
        assert(System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(frame) == 123456789, "UDP session header");
        var frameReader = new Stream(frame) { offset = 8 };
        assert(frameReader.readShort() == 0 && frameReader.readVInt() == wireMessage.MessageType, "UDP message header");
        int bodyLength = frameReader.readVInt();
        assert(bodyLength == frame.Length - frameReader.offset &&
            frame[frameReader.offset..].SequenceEqual(wireMessage.GetPayload()), "UDP payload has no extra length prefix");

        var rules = new BattleRules
        {
            PowerLevel = 0,
            TickMs = 25
        };
        var standard = BattleSimulation.makeHero(0, -1, 0, 0, new BattleRules());
        var custom = BattleSimulation.makeHero(0, -1, 0, 0, rules);
        assert(standard.hp == custom.hp * 2 && custom.Rules.TickMs == 25, "Simulation rules are independent");
    }

    private sealed class RecordingListener : IHomeGameListener
    {
        public int Saves;
        public int OfferId;
        public void AvatarChanged(ClientAvatar avatar) => Saves++;
        public bool PurchaseOffer(ClientAvatar avatar, int offerId)
        {
            OfferId = offerId;
            return true;
        }

        public List<Supercell.Laser.Logic.Home.Rewards.RewardLogic.Claim> Claims { get; } = new();
        public List<Supercell.Laser.Logic.Message.GameMessage> Sent { get; } = new();
        public void Send(Supercell.Laser.Logic.Message.GameMessage message) => Sent.Add(message);
        public void ClaimReward(ClientAvatar avatar, string description,
            Func<ClientAvatar, Supercell.Laser.Logic.Home.Rewards.RewardLogic.Claim> claim) => Claims.Add(claim(avatar));

        public void Info(string message)
        {
        }

        public void Warning(string message)
        {
        }
    }
}
