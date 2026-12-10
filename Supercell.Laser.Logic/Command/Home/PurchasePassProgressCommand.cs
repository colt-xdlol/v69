using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Command.Home;

// 536 LogicPurchaseBrawlPassProgressCommand, ported from v64. V70 decoder
// 0xed8100 reads the pass season. The client applies the purchase itself and
// expects no reply, so the server only mirrors it in the stored state.
public sealed class PurchasePassProgressCommand : LogicCommand
{
    public override int CommandType => 536;

    public override void Execute(Stream stream, HomeMode home)
    {
        int season = stream.readVInt();
        home.Listener.ClaimReward(home.Avatar, $"pass tier purchase season={season}",
            avatar => RewardLogic.PurchasePassTier(avatar, season));
    }
}
