namespace Supercell.Laser.Server.Logic.Game;

// Shared per-event queues, adapted from matchmaking_queue.py. Each connection
// still drives its own timer; one update atomically selects the whole match.
public sealed class Matchmaking(Connection conn) : IDisposable
{
    static readonly object gate = new();
    static readonly List<Matchmaking> queued = new();
    int slot = -1;
    int location = -1;
    long joined, next;
    ClientAvatar player;
    public bool searching() { lock (gate) return slot >= 0; }
    public int msUntilTick() { lock (gate) return (int)Math.Max(0, next - Environment.TickCount64); }
    public void start(int eventSlot, ClientAvatar who)
    {
        lock (gate)
        {
            Leave();
            var e = Configuration.Instance.Events.Slots.FirstOrDefault(e => e.Slot == eventSlot);
            if (e == null || Battles.playing(who.Id)) return;
            player = who; location = Csv.firstLocation(e.Mode);
            if (location < 0 || !ArenaBattles.Supports(location) && e.Mode != Configuration.Instance.Battle.Mode)
                return;
            ArenaBattles.Leave(conn);
            slot = eventSlot; joined = Environment.TickCount64; next = joined + 500;
            conn.Searching = true; queued.Add(this);
            Status();
        }
    }
    public void cancel()
    {
        lock (gate) Leave();
        conn.Enqueue(new MatchmakingCancelledMessage());
    }
    public void tick()
    {
        lock (gate)
        {
            long now = Environment.TickCount64;
            if (slot < 0 || now < next) return;
            next = now + 500;
            var group = queued.Where(q => q.slot == slot && q.location == location).ToArray();
            bool arena = ArenaBattles.Supports(location);
            int capacity = arena ? Supercell.Laser.Logic.Battle.Arena.ArenaData.Capacity(location) : 1;
            if ((now - group[0].joined) < Configuration.Instance.Events.MatchmakingTime * 1000L && group.Length < capacity)
            { foreach (var entry in group) { entry.next = now + 500; entry.Status(); } return; }
            // Legacy duels remain individual; Bounty/Showdown share one arena.
            if (!arena && now - joined < Configuration.Instance.Events.MatchmakingTime * 1000L) { Status(); return; }
            var selected = group.Take(capacity).ToArray();
            int selectedLocation = location;
            foreach (var entry in selected) entry.Leave();
            bool accepted = false;
            try
            {
                accepted = arena ? ArenaBattles.Begin(selected.Select(q => (q.Connection, q.player)).ToArray(), selectedLocation) :
                    Battles.begin(selected[0].Connection, selected[0].player, selectedLocation);
            }
            catch (Exception e) { Logger.Error(e, "Match creation failed"); }
            if (!accepted) foreach (var entry in selected) entry.Connection.Enqueue(new MatchmakingCancelledMessage());
        }
    }
    Connection Connection => conn;
    void Leave()
    {
        queued.Remove(this); slot = -1; conn.Searching = false;
    }
    void Status()
    {
        var group = queued.Where(q => q.slot == slot && q.location == location).ToArray();
        int remaining = Math.Max(0, (int)Math.Ceiling(Configuration.Instance.Events.MatchmakingTime -
            (Environment.TickCount64 - group[0].joined) / 1000.0));
        int needed = Configuration.Instance.Events.Slots.First(e => e.Slot == slot).Players;
        conn.Enqueue(new MatchmakingStatusMessage(remaining, group.Length, needed));
    }
    public void Dispose() { lock (gate) Leave(); }
}
