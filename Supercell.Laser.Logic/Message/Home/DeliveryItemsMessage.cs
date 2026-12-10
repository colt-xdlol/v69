using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Logic.Message.Home;

// 24111 AvailableServerCommand with LogicGiveDeliveryItemsCommand (203), ported
// from v64. V70 decoder 0xeed9dc; field offsets are unchanged from v64 up to
// ClaimMode (+0x70), followed by a new VInt (+0x74) and flag (+0x78).
// The client marks the reward as claimed from RewardTrack/RewardForRank:
// ClaimMode 0 for pass tracks (rank = tier + 2), ClaimMode 2 for Trophy World.
public sealed class DeliveryItemsMessage(ClientAvatar player) : GameMessage
{
    public const int ClaimRankUp = 0, ClaimTrophyWorld = 2;

    public override int MessageType => 24111;
    public List<DeliveryUnit> Units { get; } = new();
    public int RewardTrack { get; init; }
    public int RewardForRank { get; init; }
    public int PassSeason { get; init; }
    public int ClaimMode { get; init; }
    public int Field4c { get; init; }

    public override void Encode()
    {
        Writer w = new(Stream);
        w.vint(203);
        w.vint(0); // Delivery popup type.
        w.vint(Units.Count);
        foreach (var unit in Units)
            unit.Encode(w);
        w.boolean(false); // Forced drops.
        w.vint(RewardTrack);
        w.vint(RewardForRank);
        w.vint(PassSeason);
        w.vint(Field4c); // +0x4c: 5 after a random reward opening (v64 Unk76).
        w.boolean(false);
        w.boolean(false);
        w.dataRef(0, 0);
        w.vint(-1);
        w.vint(-1);
        w.vint(0);
        w.boolean(false);
        w.boolean(false);
        w.vint(ClaimMode);
        w.vint(0); // V70 +0x74.
        w.boolean(false); // V70 +0x78.
        w.vint(-1); // Server command ID, as v64.
        w.vint(0); // Tick when given.
        w.vint(0); // Execute tick.
        w.logicLong(player.HighId, player.LowId);
    }
}
