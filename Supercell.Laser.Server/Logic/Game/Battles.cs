using System.Security.Cryptography;

namespace Supercell.Laser.Server.Logic.Game;
public static class Battles
{
    static readonly object gate = new();
    static Dictionary<long, BattleSession> duels = new();
    static Dictionary<ulong, Result> results = new();
    static Socket udp;
    public static void start()
    {
        var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            s.Bind(new IPEndPoint(IPAddress.Any, Configuration.Instance.Network.UdpPort));
            // SIO_UDP_CONNRESET: without it an ICMP port-unreachable (a common reply
            // while a peer is switching to UDP) makes ReceiveFrom throw WSAECONNRESET
            // on Windows, silently swallowing later datagrams. Matches GromCore.
            if (OperatingSystem.IsWindows())
            {
                const int SioUdpConnReset = -1744830452;
                try { s.IOControl(SioUdpConnReset, new byte[] { 0, 0, 0, 0 }, null); }
                catch (SocketException) { }
            }
            udp = s;
            ArenaBattles.Start(s);
            new Thread(Loop)
            {
                IsBackground = true,
                Name = "Battle"
            }.Start();
        }
        catch (SocketException e)
        {
            s.Dispose();
            Logger.Error(e, "Cannot bind UDP socket; battles disabled");
        }
    }

    static int datagramsLogged;
    static void ReceivePacket()
    {
        byte[] b = new byte[8192];
        EndPoint from = new IPEndPoint(IPAddress.Any, 0);
        int n = udp.ReceiveFrom(b, ref from);
        // Bounded diagnostic: any UDP reaching the battle port proves the socket,
        // the OS and the NAT/firewall path work. If this never prints, the client
        // is not able to send UDP to the advertised endpoint.
        if (Interlocked.Increment(ref datagramsLogged) <= 20)
        {
            long seen = n >= 8 ? System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(b) : 0;
            Logger.Info($"Battle UDP datagram: from={from}, bytes={n}, session={seen:X16}");
        }
        if (n < 10)
            return;
        if (ArenaBattles.HandleUdp(b[..n], (IPEndPoint)from)) return;
        long session = System.Buffers.Binary.BinaryPrimitives.ReadInt64BigEndian(b);
        try
        {
            var r = new Stream(b[10..n]);
            int id = r.readVInt(), len = r.readVInt();
            if (len < 0 || len > n - 10 - r.offset)
                return;
            lock (gate)
            {
                if (!duels.TryGetValue(session, out var d))
                    return;
                if (!d.hasPeer) Logger.Info($"Battle UDP connected: player={d.player}");
                d.peer = (IPEndPoint)from;
                d.hasPeer = true;
                d.lastPacket = Environment.TickCount64;
                if (id == 10555)
                    ClientInputDecoder.Decode(d, b[(10 + r.offset)..(10 + r.offset + len)]);
            }
        }
        catch (Exception e) when (e is EndOfStreamException or InvalidDataException)
        {
        }
    }

    static void Loop()
    {
        long next = Environment.TickCount64;
        while (true)
        {
            try
            {
                long wait = next - Environment.TickCount64;
                if (wait > 0)
                {
                    if (udp.Poll((int)Math.Min(wait, 1000) * 1000, SelectMode.SelectRead))
                        ReceivePacket();
                    continue;
                }

                next += Configuration.Instance.Battle.Rules.TickMs;
                lock (gate)
                {
                    foreach (var pair in duels.ToArray())
                    {
                        var d = pair.Value;
                        if (Environment.TickCount64 - d.lastPacket > Configuration.Instance.Battle.IdleSeconds * 1000L)
                        {
                            Logger.Warning($"Battle timed out: player={d.player}, udpConnected={d.hasPeer}");
                            duels.Remove(pair.Key);
                            continue;
                        }

                        if (!d.hasPeer)
                            continue;
                        advanceRound(d);
                        handleInputs(d);
                        combat(d);
                        var h = d.heroes[0];
                        if (h.chargeTicks > 0)
                            charge(d, h);
                        else if (h.hp > 0)
                            step(d, h);
                        d.tick++;
                        if (d.winner >= 0 && !d.reported)
                        {
                            results[d.player] = d.result;
                            d.reported = true;
                        }

                        UDPGateway.Send(udp, d.peer, pair.Key, new VisionUpdateMessage(d));
                    }
                }
            }
            catch (Exception e)
            {
                Logger.Error(e, "Battle loop failed");
            }
        }
    }

    public static bool begin(Connection conn, ClientAvatar player, int location)
    {
        if (ArenaBattles.Supports(location)) return ArenaBattles.Begin(new[] { (conn, player) }, location);
        var loc = Csv.location(location);
        if (udp == null || loc == null || loc.mode != Configuration.Instance.Battle.Mode)
            return false;
        var map = Csv.map(loc.map);
        var mode = Csv.variation(loc.mode);
        if (map == null || mode == null)
            return false;
        spawn(map, '1', out int x, out int y);
        spawn(map, '2', out int bx, out int by);
        Vec<int> team = new(player.Home.Team.Count == 0 ? new[] { player.Home.SelectedBrawler } : player.Home.Team);
        for (int i = 0; i < team.Count; i++)
            if (team[i] < 0)
                team[i] = player.Home.SelectedBrawler;
        team.resize(mode.teamSize > 0 ? 3 : 1, player.Home.SelectedBrawler);
        var d = new BattleSession
        {
            Rules = Configuration.Instance.Battle.Rules,
            player = player.Id,
            variation = mode.id,
            rounds = mode.rounds,
            width = map.width,
            height = map.height,
            map = map,
            skins = new()
        };
        foreach (var (k, v) in player.Home.SelectedSkins)
            d.skins[k] = v;
        d.teams[0] = team;
        d.teams[1] = new(team.Count, Configuration.Instance.Battle.BotBrawler);
        d.spawnX = new[]
        {
            x,
            bx
        };
        d.spawnY = new[]
        {
            y,
            by
        };
        d.heroes[0] = makeHero(team[0], player.Home.SelectedSkins.GetValueOrDefault(team[0], -1), x, y, d.Rules);
        d.heroes[1] = makeHero(Configuration.Instance.Battle.BotBrawler, -1, bx, by, d.Rules);
        d.heroes[1].angle = d.heroes[1].attackAngle = 90;
        long session;
        lock (gate)
        {
            do
            {
                session = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)) & long.MaxValue;
            }
            while (duels.ContainsKey(session));
            foreach (var k in duels.Where(p => p.Value.player == player.Id).Select(p => p.Key).ToArray())
                duels.Remove(k);
            results.Remove(player.Id);
            duels.Add(session, d);
        }

        conn.Send(new StartLoadingMessage(player, d.teams[0], d.teams[1], mode.id, location, d.Rules));
        SendConnectionInfo(conn, player.Id);
        Logger.Info($"Battle started: player={player.Id}, mode={loc.mode}, location={location}, heroes={team.Count}");
        return true;
    }

    public static bool SendConnectionInfo(Connection connection, ulong playerId)
    {
        if (ArenaBattles.SendConnectionInfo(connection, playerId)) return true;
        long session;
        lock (gate)
        {
            var active = duels.FirstOrDefault(pair => pair.Value.player == playerId && pair.Value.winner < 0);
            if (active.Value == null) return false;
            session = active.Key;
        }
        connection.Send(new UdpConnectionInfoMessage(Configuration.Instance.Network.UdpPort,
            BattleUdpAddress.For(connection), session));
        return true;
    }

    public static bool playing(ulong player)
    {
        if (ArenaBattles.Playing(player)) return true;
        lock (gate)
            return results.ContainsKey(player) || duels.Values.Any(d => d.player == player && d.winner < 0);
    }

    public static bool finished(ulong player, out Result result)
    {
        lock (gate)
            return results.Remove(player, out result);
    }
}
