using System.Security.Cryptography;
using System.Text.Json;
using Supercell.Laser.Logic.Home.Rewards;

namespace Supercell.Laser.Server.Database;

public static class V69PlayerRepository
{
    static readonly object gate = new();
    static readonly Dictionary<ulong, ClientAvatar> players = new();
    static readonly Dictionary<(ulong, Guid), (int Before, int After)> receipts = new();
    static readonly string directory = Path.GetFullPath(
        Environment.GetEnvironmentVariable("BSA_V69_PLAYER_STORE") ?? "PlayersV69");
    static ulong nextId;

    static V69PlayerRepository()
    {
        Directory.CreateDirectory(directory);
        foreach (var file in Directory.EnumerateFiles(directory, "*.json"))
            if (ulong.TryParse(Path.GetFileNameWithoutExtension(file), out ulong id))
                nextId = Math.Max(nextId, id);
    }

    static string PlayerFile(ulong id) => Path.Combine(directory, $"{id}.json");

    static void Persist(ClientAvatar avatar)
    {
        string path = PlayerFile(avatar.Id);
        string temporary = path + ".tmp";
        using (var file = File.Create(temporary))
        {
            JsonSerializer.Serialize(file, V69PlayerState.Capture(avatar));
            file.Flush(flushToDisk: true);
        }
        File.Move(temporary, path, overwrite: true);
    }

    static void Commit(ClientAvatar avatar, V69PlayerState before)
    {
        try { Persist(avatar); }
        catch
        {
            before.Restore(avatar);
            throw;
        }
    }

    public static ClientAvatar Login(ulong id, string token)
    {
        lock (gate)
        {
            if (id != 0 && players.TryGetValue(id, out var saved))
            {
                if (saved.Token != token) throw new UnauthorizedAccessException("Invalid login token");
                return saved;
            }

            // Accept a cached installation's credentials when migrating from the in-memory server.
            bool restore = id > 0 && id <= int.MaxValue && !string.IsNullOrEmpty(token);
            ulong accountId = restore ? id : ++nextId;
            nextId = Math.Max(nextId, accountId);
            var player = MenuGateway.CreatePlayer(accountId,
                restore ? token : Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            if (File.Exists(PlayerFile(accountId)))
            {
                V69PlayerState state;
                using (var file = File.OpenRead(PlayerFile(accountId)))
                    state = JsonSerializer.Deserialize<V69PlayerState>(file);
                if (state == null || state.Id != id || state.Token != token)
                    throw new UnauthorizedAccessException("Invalid login token");
                bool legacyStart = state.Trophies == 0 && state.HighestTrophies == 0;
                if (legacyStart)
                    state = state with { Trophies = player.Trophies, HighestTrophies = player.HighestTrophies };
                state.Restore(player);
                if (legacyStart) Persist(player);
            }
            else
            {
                Persist(player);
            }
            players.Add(player.Id, player);
            return player;
        }
    }

    public static void SaveName(ulong id, string name)
    {
        lock (gate)
        {
            var avatar = players[id];
            var before = V69PlayerState.Capture(avatar);
            avatar.Name = name;
            Commit(avatar, before);
        }
    }

    public static void SaveProfile(ClientAvatar avatar)
    {
        lock (gate) Persist(avatar);
    }

    public static bool PurchaseOffer(ClientAvatar avatar, int offerId)
    {
        lock (gate)
        {
            var before = V69PlayerState.Capture(avatar);
            if (!avatar.Home.TryPurchase(avatar, offerId, DateTimeOffset.UtcNow)) return false;
            Commit(avatar, before);
            return true;
        }
    }

    public static RewardLogic.Claim ClaimReward(ClientAvatar avatar, Func<ClientAvatar, RewardLogic.Claim> claim)
    {
        lock (gate)
        {
            var before = V69PlayerState.Capture(avatar);
            var result = claim(avatar);
            if (result.Status == RewardLogic.Status.Claimed) Commit(avatar, before);
            return result;
        }
    }

    public static (int Before, int After) ApplyBattleReward(ulong id, Guid resultId,
        Func<int, int> change, int passTokens, int passSeason)
    {
        lock (gate)
        {
            if (receipts.TryGetValue((id, resultId), out var receipt)) return receipt;
            int before = players[id].Trophies;
            var reward = (before, (int)Math.Clamp((long)before + change(before), 0, int.MaxValue));
            receipts.Add((id, resultId), reward);
            // BattleResultService applies the receipt to this session's avatar exactly once.
            return reward;
        }
    }

    public static Vec<LeaderboardEntry> GetLeaderboard(int limit)
    {
        lock (gate) return new(players.Values.OrderByDescending(p => p.Trophies).ThenBy(p => p.Id)
            .Take(limit).Select(p => new LeaderboardEntry(p.Id, p.Name, p.Trophies, p.Home.Thumbnail)));
    }
}

