using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Command.Home;

// 664 LogicClaimTrophyWorldRewardCommand, ported from v64. V70 decoder
// 0xed36b4: picked character (class 16) and the milestone index.
public sealed class ClaimTrophyWorldRewardCommand : LogicCommand
{
    public override int CommandType => 664;

    public override void Execute(Stream stream, HomeMode home)
    {
        stream.readDataReference();
        int index = stream.readVInt();
        home.Listener.ClaimReward(home.Avatar, $"trophy world index={index}",
            avatar => RewardLogic.ClaimTrophyWorld(avatar, index));
    }
}
