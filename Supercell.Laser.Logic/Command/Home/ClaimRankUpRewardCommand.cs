using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Command.Home;

// 517 LogicClaimRankUpRewardCommand, ported from v64. V70 decoder 0xed20f0:
// reward track, data reference, pass season, tier. V70 rejects track 6 on the
// client (Trophy Road moved to Trophy World, command 664), so only the Brawl
// Pass tracks 9 (premium), 10 (free) and 12 (plus) are accepted.
public sealed class ClaimRankUpRewardCommand : LogicCommand
{
    public override int CommandType => 517;

    public override void Execute(Stream stream, HomeMode home)
    {
        int track = stream.readVInt();
        stream.readDataReference();
        int season = stream.readVInt();
        int tier = stream.readVInt();
        home.Listener.ClaimReward(home.Avatar, $"pass track={track} season={season} tier={tier}",
            avatar => RewardLogic.ClaimPass(avatar, track, season, tier));
    }
}
