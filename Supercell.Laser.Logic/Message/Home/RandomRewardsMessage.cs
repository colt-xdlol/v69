using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Message.Home;

// 24111 with LogicRefreshRandomRewardsCommand (228), ported from v64. V70
// decoder 0xef3168: server command tail, then an optional manager (0x1036ef0)
// in the v64 layout plus two V70 lists at the end. Only the unopened containers are filled.
public sealed class RandomRewardsMessage(ClientAvatar player) : GameMessage
{
    public override int MessageType => 24111;

    public override void Encode()
    {
        Writer w = new(Stream);
        w.vint(228);
        w.vint(-1); // Server command ID.
        w.vint(0); w.vint(0); w.logicLong(player.HighId, player.LowId);
        w.boolean(true);
        w.vint(0); // Slots.
        var boxes = player.Home.RandomRewards;
        w.vint(boxes.Count);
        foreach (var box in boxes)
        {
            w.boolean(true);
            w.dataRef(RandomRewardLogic.ContainerClass, box.Container);
            w.vint(box.Offers.Count);
            foreach (var offer in box.Offers)
            { // LogicGemOffer: type, count, item, skin.
                w.vint(offer.OfferType); w.vint(offer.Count); w.dataRef(0, 0); w.vint(0);
            }
            w.vint(0); // Source type.
            w.vint(0); // Upgrade taps (Starr Drops only).
            w.vint(box.Offers.Count);
            foreach (var offer in box.Offers)
                w.vint(RandomRewardLogic.RewardClass * 1000000 + offer.Row);
        }
        w.int_(1); // LogicRandom seed.
        w.boolean(true); // Daily win track seen.
        w.vint(0); w.vint(0); w.vint(0);
        w.vint(0); // Progress list.
        w.vint(0); // Track length.
        w.vint(0); w.vint(0); w.vint(0); // Progress, reward and reward state lists.
        w.vint(0);
        w.boolean(false);
        w.vint(0); // Trailing slots.
        w.vint(0); // V70: list decoded by 0x1037b48.
        w.vint(0); // V70: third slot list.
    }
}
