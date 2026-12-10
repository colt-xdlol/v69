namespace Supercell.Laser.Server.Settings;
public sealed class EventSettings
{
    public int Duration { get; init; } = 86400;
    public int MatchmakingTime { get; init; } = 10;
    public IReadOnlyList<EventSlot> Slots
    {
        get; init;
    } = new EventSlot[]
    {
        new(1, "Bounty", 6),
        new(2, "Showdown", 10),
        new(3, "TagTeam", 2)
    };
}
