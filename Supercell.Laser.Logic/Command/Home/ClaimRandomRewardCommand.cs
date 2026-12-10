using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Command.Home;

// 571 LogicClaimRandomRewardCommand, ported from v64: the client finished the
// opening animation of the first unopened container. V70 decoder 0xed1ec4.
public sealed class ClaimRandomRewardCommand : LogicCommand
{
    public override int CommandType => 571;

    public override void Execute(Stream stream, HomeMode home)
    {
        int context = stream.readVInt();
        home.Listener.ClaimReward(home.Avatar, $"random reward open context={context}", RandomRewardLogic.Open);
    }
}
