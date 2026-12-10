using System.Buffers.Binary;
using System.Security.Cryptography;
using Supercell.Laser.Logic.Battle.Arena;

namespace Supercell.Laser.Server.Logic.Game;

// online_battle.py transport/lifecycle adapted to the server's connection-owned
// TCP writer. Battle threads never mutate Pepper nonces or write TCP directly.
public static class ArenaBattles
{
    sealed class Peer
    {
        public long Id, LastUdp;
        public Connection Connection;
        public ArenaBattle Battle;
        public ArenaHero Hero;
        public IPEndPoint Endpoint;
        public bool Closed, ResultSent;
        public int UdpFrames, TcpFrames;
    }
    sealed record PendingResult(Guid Id, ArenaBattle Battle, ArenaHero Hero, int Outcome, bool Rated);
    static readonly System.Collections.Concurrent.ConcurrentDictionary<Connection,
        System.Collections.Concurrent.ConcurrentQueue<PendingResult>> pending = new();
    static readonly object gate = new();
    static readonly Dictionary<long, Peer> peers = new();
    static readonly List<ArenaBattle> battles = new();
    static Socket udp;
    static bool running;

    public static bool Supports(int location) => Csv.location(location)?.mode is "Bounty" or "Showdown";
    public static void Start(Socket socket)
    {
        lock (gate)
        {
            if (running) return;
            udp = socket; running = true;
            new Thread(Loop) { IsBackground = true, Name = "V69 arena" }.Start();
        }
    }
    static void Loop()
    {
        long next = Environment.TickCount64;
        while (true)
        {
            next += 50;
            TickOnce();
            int delay = (int)(next - Environment.TickCount64);
            if (delay > 0) Thread.Sleep(delay);
            if (Environment.TickCount64 - next > 500) next = Environment.TickCount64;
        }
    }
    public static bool Begin(IReadOnlyList<(Connection Connection, ClientAvatar Avatar)> players, int location)
    {
        lock (gate)
        {
            if (!running || players.Count == 0 || players.Select(p => p.Avatar.Id).Distinct().Count() != players.Count) return false;
            int capacity = ArenaData.Capacity(location);
            if (players.Count > capacity || players.Any(p => Playing(p.Avatar.Id))) return false;
            foreach (var p in players) Leave(p.Connection);
            int teams = ArenaData.Mode(location).Number("TeamCount");
            var heroes = new List<ArenaHero>();
            for (int i = 0; i < capacity; i++)
                heroes.Add(i < players.Count ? ArenaHero.Create(i, i % teams, (long)players[i].Avatar.Id, players[i].Avatar.Name, true,
                    players[i].Avatar.Home.SelectedBrawler,
                    players[i].Avatar.Home.SelectedSkins.GetValueOrDefault(players[i].Avatar.Home.SelectedBrawler, -1)) :
                    ArenaHero.Create(i, i % teams, -(i + 1), "Bot " + (i + 1), characterId: Configuration.Instance.Battle.BotBrawler));
            var config = Configuration.Instance.Battle;
            var battle = new ArenaBattle(location, heroes, ArenaBattle.ClockSeconds(location) ?? config.ArenaSeconds, config.LoadingSeconds);
            // Encode every loading packet before registering a battle, so failed
            // resource validation cannot leave a half-created online match.
            var loading = players.Select((p, i) => new ArenaLoadingMessage(battle, heroes[i], p.Avatar)).ToArray();
            foreach (var message in loading) message.GetPayload();
            for (int i = 0; i < players.Count; i++)
            {
                long id;
                do { id = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)) & long.MaxValue; }
                while (id == 0 || peers.ContainsKey(id));
                var peer = new Peer { Id = id, Connection = players[i].Connection, Battle = battle, Hero = heroes[i] };
                peers.Add(id, peer);
                peer.Connection.Enqueue(loading[i]);
                SendInfo(peer);
            }
            battles.Add(battle);
            Logger.Info($"V69 arena created: mode={battle.Variation}, location={location}, humans={players.Count}, bots={capacity - players.Count}");
            return true;
        }
    }
    static Peer Find(ulong player) => peers.Values.FirstOrDefault(p => (ulong)p.Hero.Account == player && !p.Closed);
    public static bool Playing(ulong player)
    {
        lock (gate) return Find(player) is { Battle.Finished: false, ResultSent: false };
    }
    public static void Leave(Connection connection)
    {
        lock (gate)
            foreach (var peer in peers.Values.Where(p => p.Connection == connection).ToArray())
            {
                peer.Closed = true; connection.ClearVision();
                if (!peer.Battle.Finished) peer.Battle.Disconnect(peer.Hero);
                peers.Remove(peer.Id);
            }
    }
    static void SendInfo(Peer peer)
    {
        peer.Endpoint = null; peer.LastUdp = 0;
        string address = BattleUdpAddress.For(peer.Connection);
        // Log the session key so a later "Battle UDP datagram" line can be matched:
        // equal session => the client reached us; different session => wrong key;
        // no datagram at all => the client's UDP never arrived.
        Logger.Info($"V69 arena UDP endpoint: player={peer.Hero.Account}, address={address}, port={Configuration.Instance.Network.UdpPort}, session={peer.Id:X16}");
        peer.Connection.Enqueue(new UdpConnectionInfoMessage(Configuration.Instance.Network.UdpPort, address, peer.Id));
    }
    public static bool SendConnectionInfo(Connection connection, ulong player)
    {
        lock (gate)
        {
            var peer = Find(player);
            if (peer == null || peer.Connection != connection || peer.Battle.Finished || peer.ResultSent) return false;
            SendInfo(peer); return true;
        }
    }
    public static bool Input(Connection connection, byte[] payload)
    {
        IReadOnlyList<ArenaInput> inputs;
        try { inputs = ArenaInput.Decode(payload); }
        catch (InvalidDataException e)
        {
            if (connection.ReceivedBattlePackets <= 3)
                Logger.Warning($"Rejected V69 battle input: bytes={payload.Length}, {e.Message}");
            return false;
        }
        lock (gate)
        {
            var peer = peers.Values.FirstOrDefault(p => p.Connection == connection && !p.Closed && !p.Battle.Finished && !p.ResultSent);
            if (peer == null) return false;
            peer.Battle.AddInputs(peer.Hero, inputs); return true;
        }
    }
    public static bool HandleUdp(byte[] data, IPEndPoint endpoint)
    {
        if (data.Length < 10 || data.Length > 8192) return false;
        long id = BinaryPrimitives.ReadInt64BigEndian(data);
        lock (gate)
        {
            if (!peers.TryGetValue(id, out var peer)) return false; // May be a legacy duel.
            if (peer.Closed || peer.Battle.Finished || peer.ResultSent) return true;
            // Emulators and mobile NAT can use different source addresses for TCP
            // and UDP. The random session ID identifies the battle; once UDP is
            // bound, only that exact endpoint may send further packets.
            if (peer.Endpoint != null && !peer.Endpoint.Equals(endpoint))
            {
                Logger.Warning($"V69 arena UDP source changed: player={peer.Hero.Account}, udp={endpoint}, bound={peer.Endpoint}");
                return true;
            }
            // Any datagram carrying a valid session ID binds the transport, exactly
            // like the legacy duel path in Battles.ReceivePacket. A ten-byte probe
            // binds without marking the hero ready; a 10555 packet binds and readies.
            // Previously only those two exact shapes bound the endpoint, so a hello
            // that was neither, or an input with trailing bytes / a decode failure,
            // was dropped without binding. The server then never sent a UDP frame and
            // the client stayed on the loading screen at 100% until the load timeout.
            if (peer.Endpoint == null) Logger.Info($"V69 arena UDP connected: player={peer.Hero.Account}, source={endpoint}");
            peer.Endpoint = endpoint; peer.LastUdp = Environment.TickCount64;
            if (data.Length > 10)
            {
                try
                {
                    var r = new Stream(data[10..]);
                    int message = r.readVInt(), length = r.readVInt();
                    int offset = 10 + r.offset;
                    // Parse inputs best-effort; a failure here must never undo the bind.
                    if (message == 10555 && length is >= 9 and <= 8192 && offset + length <= data.Length)
                        Input(peer.Connection, data[offset..(offset + length)]);
                }
                catch (Exception e) when (e is EndOfStreamException or InvalidDataException or SocketException or ObjectDisposedException) { }
            }
            return true;
        }
    }
    public static void TickOnce()
    {
        lock (gate)
            foreach (var battle in battles.ToArray())
            {
                var recipients = peers.Values.Where(p => p.Battle == battle && !p.Closed).ToArray();
                try
                {
                    bool started = battle.Started;
                    battle.Step();
                    if (!started && battle.Started) Logger.Info($"V69 arena started after {battle.WaitTicks / 20.0:F2}s loading");
                    if (battle.Finished)
                    {
                        foreach (var peer in recipients) SendResult(peer);
                        battles.Remove(battle);
                        Logger.Info($"V69 arena ended: tick={battle.Tick}, started={battle.Started}, winner={battle.Winner}");
                        continue;
                    }
                    foreach (var peer in recipients)
                    {
                        if (peer.ResultSent) continue;
                        if (battle.Variation == 6 && peer.Hero.Hp <= 0)
                        {
                            SendResult(peer);
                            continue;
                        }
                        var message = new ArenaVisionMessage(battle.VisionTick, ArenaEncoding.Frame(battle, peer.Hero), peer.Hero.LastInput);
                        bool sent = false;
                        if (udp != null && peer.Endpoint != null && Environment.TickCount64 - peer.LastUdp <= 2000)
                        {
                            byte[] datagram = UDPGateway.Encode(peer.Id, message);
                            if (datagram.Length <= 0x578)
                            {
                                try { udp.SendTo(datagram, peer.Endpoint); sent = true; }
                                catch (SocketException) { }
                            }
                        }
                        if (sent) { peer.Connection.ClearVision(); peer.UdpFrames++; }
                        else { peer.Connection.EnqueueVision(message); peer.TcpFrames++; }
                    }
                }
                catch (Exception e)
                {
                    Logger.Error(e, "V69 arena failed");
                    battle.Finished = true;
                    foreach (var peer in recipients) SendResult(peer, false);
                    battles.Remove(battle);
                }
            }
    }

    // Called by the TCP owner, so database work never blocks the arena tick and
    // the account balance is updated before home or the result is sent.
    public static void CompleteResults(Connection connection, ClientAvatar avatar)
    {
        if (!pending.TryGetValue(connection, out var queue)) return;
        while (queue.TryPeek(out var result))
        {
            int before = avatar.Trophies, delta = 0;
            if (result.Rated)
            {
                bool? won = result.Outcome == 2 ? null : result.Outcome == 0;
                int rank = result.Battle.Variation == 6 ? result.Outcome : 0;
                int tokens = BattleResultService.PassTokens(won, rank);
                var reward = V69PlayerRepository.ApplyBattleReward(avatar.Id, result.Id,
                    trophies => BattleResultService.TrophyChange(trophies, won, rank), tokens, avatar.Home.PassSeason);
                before = reward.Before;
                BattleResultService.ApplyToAvatar(avatar, reward, tokens);
                delta = reward.After - reward.Before;
            }
            byte[] payload;
            lock (gate)
                payload = new ArenaEndMessage(result.Battle, result.Hero)
                {
                    Outcome = result.Outcome, TrophiesBefore = before,
                    TrophyChange = delta, Rated = result.Rated
                }.GetPayload();
            queue.TryDequeue(out _);
            connection.FlushOutgoing();
            connection.Send(23456, payload);
            OnlineRooms.Instance.Refresh(connection);
        }
    }

    public static void ForgetResults(Connection connection) => pending.TryRemove(connection, out _);

    static void SendResult(Peer peer, bool successful = true)
    {
        if (peer.ResultSent || peer.Closed) return;
        peer.Connection.ClearVision();
        int outcome = peer.Battle.Variation == 6 ?
            (peer.Hero.Rank != 0 ? peer.Hero.Rank : peer.Battle.Heroes.Count(h => h.Hp > peer.Hero.Hp) + 1) :
            peer.Battle.Winner == null ? 2 : peer.Battle.Winner == peer.Hero.Team ? 0 : 1;
        bool rated = successful && peer.Battle.Started &&
            (peer.Battle.Variation != 6 || outcome is >= 1 and <= 10);
        pending.GetOrAdd(peer.Connection, _ => new()).Enqueue(
            new PendingResult(Guid.NewGuid(), peer.Battle, peer.Hero, outcome, rated));
        peer.ResultSent = true;
        peer.Endpoint = null;
        Logger.Info($"V69 battle result: player={peer.Hero.Account}, mode={peer.Battle.Variation}, winner={peer.Battle.Winner}, rank={peer.Hero.Rank}, frames udp={peer.UdpFrames} tcp={peer.TcpFrames}, lastInput={peer.Hero.LastInput}");
    }
}
