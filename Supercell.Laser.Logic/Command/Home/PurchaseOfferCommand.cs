using Supercell.Laser.Logic.Home.Rewards;
using Supercell.Laser.Logic.Message.Home;

namespace Supercell.Laser.Logic.Command.Home;

// V69 LogicPurchaseOfferCommand (519), decoder 0xdbc2dc.
public sealed class PurchaseOfferCommand : LogicCommand
{
    public override int CommandType => 519;

    public override void Execute(Stream stream, HomeMode home)
    {
        int index = stream.readVInt();
        stream.readDataReference(); stream.readDataReference();
        stream.readVInt();
        stream.readDataReference();
        stream.readVInt();
        stream.readDataReference();

        var bundles = home.Home.OfferBundles;
        if (index < 0 || index >= bundles.Count)
        {
            home.Listener.Send(new OwnHomeDataMessage(home.Avatar));
            home.Listener.Warning($"Offer purchase with invalid index {index}, player={home.Avatar.Id}");
            return;
        }

        var bundle = bundles[index];
        if (!home.Listener.PurchaseOffer(home.Avatar, bundle.OfferId))
        {
            home.Listener.Send(new OwnHomeDataMessage(home.Avatar));
            home.Listener.Warning($"Offer {bundle.OfferId} purchase rejected, player={home.Avatar.Id}");
            return;
        }

        if (bundle.Items.Any(item => item.Type is ShopItem.Brawler or ShopItem.Skin))
        {
            home.Listener.Send(new OwnHomeDataMessage(home.Avatar));
        }
        else
        {
            var unit = new DeliveryUnit();
            foreach (var item in bundle.Items)
                if (item.DropType != 0)
                    unit.Drops.Add(new GatchaDrop(item.DropType, item.Count));
            var delivery = new DeliveryItemsMessage(home.Avatar);
            delivery.Units.Add(unit);
            home.Listener.Send(delivery);
        }
        if (bundle.Items.Any(item => item.Type == ShopItem.MegaBox))
            home.Listener.Send(new RandomRewardsMessage(home.Avatar));
        home.Listener.Info($"Offer {bundle.OfferId} purchased, player={home.Avatar.Id}");
    }
}
