using Supercell.Laser.Logic.Home;
using Supercell.Laser.Logic.Home.Rewards;
using MySql.Data.MySqlClient;
using System.Security.Cryptography;
using System.Text;
using static Supercell.Laser.Server.Database.DatabaseConnection;
using static Supercell.Laser.Server.Database.PlayerSerializer;

namespace Supercell.Laser.Server.Database;
public static class PlayerRepository
{
    static string Hash(string s) => Convert.ToHexString(Nonce.Hash(Encoding.UTF8.GetBytes(s), 32)).ToLowerInvariant();
    public static Vec<LeaderboardEntry> GetLeaderboard(int limit)
    {
        using var db = Open();
        using var cmd = Command(db, "SELECT id,name,trophies,thumbnail FROM players WHERE name<>'' ORDER BY trophies DESC,id LIMIT @n", ("@n", limit));
        using var r = cmd.ExecuteReader();
        Vec<LeaderboardEntry> result = new();
        while (r.Read())
            result.Add(new(r.GetUInt64(0), r.GetString(1), r.GetInt32(2), r.GetInt32(3)));
        return result;
    }

    public static ClientAvatar Login(ulong id, string token)
    {
        using var db = Open();
        bool create = id == 0 && (string.IsNullOrEmpty(token) || token == "psinatoken");
        if (!create && (string.IsNullOrEmpty(token) || token.Length > 256 ||
            token.Any(c => c < 33 || c > 126)))
            throw new UnauthorizedAccessException("Invalid login token");
        if (create)
            token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        // A fresh client can supply its own installation token. Once an ID has
        // been issued, authenticate that exact ID/token pair instead of silently
        // creating another account or switching to the owner of a 40-byte token.
        bool register = id == 0 && token.Length is >= 16 and <= 256 && token.All(c => c >= 33 && c <= 126);
        if (register || create)
        {
            var d = Configuration.Instance.Accounts;
            using var insert = Command(db, "INSERT INTO players(token_hash,selected_brawler,unlock_card,trophies,gems,battle_cards) VALUES(@hash,@b,@c,@t,@g,'') ON DUPLICATE KEY UPDATE id=LAST_INSERT_ID(id),last_login_at=CURRENT_TIMESTAMP", ("@hash", Hash(token)), ("@b", d.Brawler), ("@c", d.UnlockCard), ("@t", d.Trophies), ("@g", d.Gems));
            insert.ExecuteNonQuery();
            id = (ulong)insert.LastInsertedId;
        }

        // v70 clients may arrive with locally saved credentials whose ID has
        // not reached this database yet. Preserve that ID on first registration.
        // Let the unique ID/token indexes arbitrate concurrent registrations;
        // a conflict must never overwrite credentials or switch accounts.
        if (!register && !create && id > 0 && id <= int.MaxValue)
        {
            var defaults = Configuration.Instance.Accounts;
            using var restore = Command(db, """
                INSERT INTO players(id,token_hash,selected_brawler,unlock_card,trophies,gems,battle_cards)
                VALUES(@id,@hash,@b,@c,@t,@g,'')
                """, ("@id", id), ("@hash", Hash(token)), ("@b", defaults.Brawler),
                ("@c", defaults.UnlockCard), ("@t", defaults.Trophies), ("@g", defaults.Gems));
            try { restore.ExecuteNonQuery(); }
            catch (MySqlException e) when (e.Number == 1062)
            {
                // A concurrent insert or another account already owns the token.
                // Authenticate the exact requested pair below in either case.
            }
        }

        using var cmd = Command(db, "SELECT * FROM players WHERE token_hash=@hash" + (id == 0 ? "" : " AND id=@id"), ("@hash", Hash(token)), ("@id", id));
        ClientAvatar p;
        using (var r = cmd.ExecuteReader())
        {
            if (!r.Read())
                throw new UnauthorizedAccessException("Invalid login token");
            int N(string n) => Convert.ToInt32(r[n]);
            p = new ClientAvatar
            {
                Home = Resources.CreateHome(),
                Id = Convert.ToUInt64(r["id"]),
                Token = token,
                Name = (string)r["name"],
                Trophies = N("trophies"),
                Gems = N("gems")
            };
            ReadRewards(r, p);
            p.Home.SelectedBrawler = N("selected_brawler");
            p.Home.SelectedBrawlerCard = N("unlock_card");
            p.Home.FavoriteBrawler = N("favorite_brawler");
            p.Home.Thumbnail = N("thumbnail");
            p.Home.Frame = N("frame");
            p.Home.Title = N("title");
            p.Home.SelectedSkins = Decode((string)r["skins"]);
            p.Home.BattleCards = DecodeCards((string)r["battle_cards"]);
            foreach (var (slot, c) in Decode((string)r["team"]))
                if (slot >= 0 && slot < 16)
                {
                    p.Home.Team.resize(Math.Max(p.Home.Team.Count, slot + 1), -1);
                    p.Home.Team[slot] = c;
                }
        }

        using var update = Command(db, "UPDATE players SET last_login_at=CURRENT_TIMESTAMP WHERE id=@id", ("@id", p.Id));
        update.ExecuteNonQuery();
        using (var purchases = Command(db, "SELECT offer_id,purchase_count FROM offer_purchases WHERE player_id=@id", ("@id", p.Id)))
        using (var reader = purchases.ExecuteReader())
            while (reader.Read())
                p.Home.OfferPurchases[reader.GetInt32(0)] = reader.GetInt32(1);
        p.Home.RefreshOffers();
        return p;
    }

    // The result receipt and balance commit together. Repeated delivery cannot
    // award twice, and concurrent sessions cannot overwrite each other's wins.
    public static (int Before, int After) ApplyBattleReward(ulong id, Guid resultId, Func<int, int> change, int passTokens, int passSeason)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        using var balance = Command(db, "SELECT trophies FROM players WHERE id=@id FOR UPDATE", ("@id", id));
        balance.Transaction = transaction;
        object value = balance.ExecuteScalar();
        if (value == null) throw new InvalidOperationException("Battle player no longer exists");
        using var receipt = Command(db, "SELECT trophies_before,trophies_after FROM battle_rewards WHERE result_id=@result AND player_id=@id",
            ("@result", resultId.ToString("N")), ("@id", id));
        receipt.Transaction = transaction;
        using (var reader = receipt.ExecuteReader())
            if (reader.Read()) return (reader.GetInt32(0), reader.GetInt32(1));
        int before = Convert.ToInt32(value);
        int after = (int)Math.Clamp((long)before + change(before), 0, int.MaxValue);
        // Brawl Pass tokens restart with a new season; highest trophies never decrease.
        using var update = Command(db, """
            UPDATE players SET trophies=@t, highest_trophies=GREATEST(highest_trophies,@t),
                pass_tokens=IF(pass_season=@season, pass_tokens, @start) + @tokens,
                pass_free=IF(pass_season=@season, pass_free, ''), pass_premium=IF(pass_season=@season, pass_premium, ''),
                pass_plus=IF(pass_season=@season, pass_plus, ''), pass_season=@season
            WHERE id=@id
            """, ("@t", after), ("@tokens", Math.Max(0, passTokens)), ("@season", passSeason),
            ("@start", Configuration.Instance.Pass.Tokens), ("@id", id));
        update.Transaction = transaction;
        update.ExecuteNonQuery();
        using var insert = Command(db, "INSERT INTO battle_rewards(result_id,player_id,trophies_before,trophies_after) VALUES(@r,@id,@b,@a)",
            ("@r", resultId.ToString("N")), ("@id", id), ("@b", before), ("@a", after));
        insert.Transaction = transaction;
        insert.ExecuteNonQuery();
        transaction.Commit();
        return (before, after);
    }

    const string RewardColumns = "trophies,gems,highest_trophies,coins,power_points,blings,vault_keys,random_rewards,trophy_world_progress,pass_season,pass_tokens,pass_free,pass_premium,pass_plus";

    // Loads wallet, Trophy World and Brawl Pass progress. A new pass season
    // starts with the configured tokens and no claimed tiers.
    static void ReadRewards(System.Data.Common.DbDataReader r, ClientAvatar p)
    {
        int N(string n) => Convert.ToInt32(r[n]);
        p.Trophies = N("trophies");
        p.Gems = N("gems");
        p.HighestTrophies = Math.Max(N("highest_trophies"), p.Trophies);
        p.Coins = N("coins");
        p.PowerPoints = N("power_points");
        p.Blings = N("blings");
        var keys = ((string)r["vault_keys"]).Split(',', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < p.VaultKeys.Length; i++)
            p.VaultKeys[i] = i < keys.Length && int.TryParse(keys[i], out int key) ? Math.Max(0, key) : 0;
        p.Home.RandomRewards = ClaimableBox.ParseList(r["random_rewards"] as string);
        p.Home.TrophyWorldProgress = N("trophy_world_progress");
        if (N("pass_season") == p.Home.PassSeason)
        {
            p.Home.PassTokens = N("pass_tokens");
            PassTrack.Parse((string)r["pass_free"]).CopyTo(p.Home.PassFree);
            PassTrack.Parse((string)r["pass_premium"]).CopyTo(p.Home.PassPremiumTrack);
            PassTrack.Parse((string)r["pass_plus"]).CopyTo(p.Home.PassPlusTrack);
        }
        else
        {
            p.Home.PassTokens = Configuration.Instance.Pass.Tokens;
            p.Home.PassFree.Clear(); p.Home.PassPremiumTrack.Clear(); p.Home.PassPlusTrack.Clear();
        }
    }

    static void SaveRewards(MySqlConnection db, MySqlTransaction transaction, ClientAvatar p)
    {
        using var update = Command(db, """
            UPDATE players SET gems=@gems, highest_trophies=@highest, coins=@coins, power_points=@pp, blings=@blings, vault_keys=@keys, random_rewards=@boxes,
                trophy_world_progress=@world, pass_season=@season, pass_tokens=@tokens,
                pass_free=@free, pass_premium=@premium, pass_plus=@plus
            WHERE id=@id
            """, ("@gems", p.Gems), ("@highest", p.HighestTrophies), ("@coins", p.Coins), ("@pp", p.PowerPoints),
            ("@blings", p.Blings), ("@keys", string.Join(',', p.VaultKeys)), ("@boxes", ClaimableBox.FormatList(p.Home.RandomRewards)), ("@world", p.Home.TrophyWorldProgress), ("@season", p.Home.PassSeason),
            ("@tokens", p.Home.PassTokens), ("@free", p.Home.PassFree.ToString()),
            ("@premium", p.Home.PassPremiumTrack.ToString()), ("@plus", p.Home.PassPlusTrack.ToString()), ("@id", p.Id));
        update.Transaction = transaction;
        update.ExecuteNonQuery();
    }

    static ClientAvatar LockRewards(MySqlConnection db, MySqlTransaction transaction, ClientAvatar avatar)
    {
        using var select = Command(db, $"SELECT {RewardColumns} FROM players WHERE id=@id FOR UPDATE", ("@id", avatar.Id));
        select.Transaction = transaction;
        using var r = select.ExecuteReader();
        if (!r.Read()) throw new InvalidOperationException("Reward player no longer exists");
        var working = new ClientAvatar { Id = avatar.Id, Name = avatar.Name };
        working.Home.PassSeason = avatar.Home.PassSeason;
        working.Home.PassPremium = avatar.Home.PassPremium;
        working.Home.PassPlus = avatar.Home.PassPlus;
        ReadRewards(r, working);
        return working;
    }

    static void CopyRewards(ClientAvatar source, ClientAvatar target)
    {
        target.Trophies = source.Trophies; target.Gems = source.Gems; target.HighestTrophies = source.HighestTrophies;
        target.Coins = source.Coins; target.PowerPoints = source.PowerPoints; target.Blings = source.Blings;
        Array.Copy(source.VaultKeys, target.VaultKeys, target.VaultKeys.Length);
        target.Home.RandomRewards = new List<ClaimableBox>(source.Home.RandomRewards);
        target.Home.TrophyWorldProgress = source.Home.TrophyWorldProgress;
        target.Home.PassTokens = source.Home.PassTokens;
        source.Home.PassFree.CopyTo(target.Home.PassFree);
        source.Home.PassPremiumTrack.CopyTo(target.Home.PassPremiumTrack);
        source.Home.PassPlusTrack.CopyTo(target.Home.PassPlusTrack);
    }

    // Runs a claim against the locked database row, so concurrent sessions of
    // one account cannot claim the same tier twice. Only a successful claim is
    // written; the in-memory avatar always ends up with the stored state.
    public static RewardLogic.Claim ClaimReward(ClientAvatar avatar, Func<ClientAvatar, RewardLogic.Claim> claim)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        var working = LockRewards(db, transaction, avatar);
        var result = claim(working);
        if (result.Status == RewardLogic.Status.Claimed)
        {
            SaveRewards(db, transaction, working);
            transaction.Commit();
        }
        CopyRewards(working, avatar);
        return result;
    }

    public static void SaveName(ulong id, string name) => Execute("UPDATE players SET name=@name WHERE id=@id", ("@name", name), ("@id", id));
    public static void SaveTrophies(ulong id, int trophies) => Execute("UPDATE players SET trophies=@trophies WHERE id=@id", ("@trophies", trophies), ("@id", id));
    public static void SaveProfile(ClientAvatar avatar) =>
        Execute("""
            UPDATE players SET selected_brawler=@b, unlock_card=@c, team=@team,
                favorite_brawler=@favorite, thumbnail=@thumbnail, frame=@frame, title=@title,
                skins=@skins, battle_cards=@cards
            WHERE id=@id
            """,
            ("@b", avatar.Home.SelectedBrawler),
            ("@c", avatar.Home.SelectedBrawlerCard),
            ("@team", string.Join(',', avatar.Home.Team.Select((c, i) => (c, i))
                .Where(x => x.c >= 0).Select(x => $"{x.i}:{x.c}"))),
            ("@favorite", avatar.Home.FavoriteBrawler),
            ("@thumbnail", avatar.Home.Thumbnail),
            ("@frame", avatar.Home.Frame),
            ("@title", avatar.Home.Title),
            ("@skins", Skins(avatar.Home.SelectedSkins)),
            ("@cards", Cards(avatar.Home.BattleCards)),
            ("@id", avatar.Id));

    public static bool PurchaseOffer(ClientAvatar avatar, int offerId)
    {
        using var db = Open();
        using var transaction = db.BeginTransaction();
        // All sessions of the same account serialize wallet changes on this row.
        using var wallet = Command(db, "SELECT gems FROM players WHERE id=@id FOR UPDATE", ("@id", avatar.Id));
        wallet.Transaction = transaction;
        object balance = wallet.ExecuteScalar();
        if (balance == null)
            return false;
        var working = new ClientAvatar { Gems = Convert.ToInt32(balance) };
        working.Home.OfferBundles.Clear();
        foreach (var bundle in avatar.Home.OfferBundles)
            working.Home.OfferBundles.Add(new OfferBundle
            {
                OfferId = bundle.OfferId,
                Title = bundle.Title,
                Cost = bundle.Cost,
                MaxPurchases = bundle.MaxPurchases,
                StartsAt = bundle.StartsAt,
                EndsAt = bundle.EndsAt,
                Items = bundle.Items
            });
        using (var purchases = Command(db, "SELECT offer_id,purchase_count FROM offer_purchases WHERE player_id=@id", ("@id", avatar.Id)))
        {
            purchases.Transaction = transaction;
            using var reader = purchases.ExecuteReader();
            while (reader.Read())
                working.Home.OfferPurchases[reader.GetInt32(0)] = reader.GetInt32(1);
        }

        if (!working.Home.TryPurchase(working, offerId, DateTimeOffset.UtcNow))
        {
            avatar.Gems = working.Gems;
            CopyPurchases(working.Home, avatar.Home);
            return false;
        }

        using (var update = Command(db, "UPDATE players SET gems=@gems WHERE id=@id", ("@gems", working.Gems), ("@id", avatar.Id)))
        {
            update.Transaction = transaction;
            update.ExecuteNonQuery();
        }

        using (var purchase = Command(db, "INSERT INTO offer_purchases(player_id,offer_id,purchase_count) VALUES(@id,@offer,@count) ON DUPLICATE KEY UPDATE purchase_count=@count", ("@id", avatar.Id), ("@offer", offerId), ("@count", working.Home.OfferPurchases[offerId])))
        {
            purchase.Transaction = transaction;
            purchase.ExecuteNonQuery();
        }

        transaction.Commit();
        avatar.Gems = working.Gems;
        CopyPurchases(working.Home, avatar.Home);
        return true;
    }

    private static void CopyPurchases(ClientHome source, ClientHome target)
    {
        target.OfferPurchases.Clear();
        foreach (var (id, count) in source.OfferPurchases)
            target.OfferPurchases[id] = count;
        target.RefreshOffers();
    }
}
