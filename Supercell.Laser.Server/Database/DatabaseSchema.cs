using MySql.Data.MySqlClient;

namespace Supercell.Laser.Server.Database;
public static class DatabaseSchema
{
    public static void Initialize()
    {
        DatabaseConnection.Execute("""
            CREATE TABLE IF NOT EXISTS players (
                id BIGINT UNSIGNED NOT NULL AUTO_INCREMENT PRIMARY KEY,
                token_hash CHAR(64) CHARACTER SET ascii COLLATE ascii_bin NOT NULL UNIQUE,
                name VARCHAR(60) CHARACTER SET utf8mb4 NOT NULL DEFAULT '',
                selected_brawler INT NOT NULL CHECK (selected_brawler >= 0),
                unlock_card INT NOT NULL CHECK (unlock_card >= 0),
                trophies INT NOT NULL CHECK (trophies >= 0),
                favorite_brawler INT NOT NULL DEFAULT -1,
                thumbnail INT NOT NULL DEFAULT 0,
                frame INT NOT NULL DEFAULT -1,
                title INT NOT NULL DEFAULT -1,
                skins VARCHAR(8192) CHARACTER SET ascii NOT NULL DEFAULT '',
                battle_cards TEXT CHARACTER SET ascii NOT NULL,
                team VARCHAR(256) CHARACTER SET ascii NOT NULL DEFAULT '',
                gems INT NOT NULL DEFAULT 0,
                created_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
                last_login_at TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
            ) ENGINE=InnoDB
            """);
        // MySQL does not support MariaDB's ADD COLUMN IF NOT EXISTS syntax.
        // Inspect the schema first so existing player data is left intact.
        using var db = DatabaseConnection.Open();
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var query = DatabaseConnection.Command(db, "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME='players'"))
        using (var reader = query.ExecuteReader())
            while (reader.Read())
                columns.Add(reader.GetString(0));
        (string name, string definition)[] additions =
        {
            ("favorite_brawler", "INT NOT NULL DEFAULT -1"),
            ("thumbnail", "INT NOT NULL DEFAULT 0"),
            ("frame", "INT NOT NULL DEFAULT -1"),
            ("title", "INT NOT NULL DEFAULT -1"),
            ("skins", "VARCHAR(8192) CHARACTER SET ascii NOT NULL DEFAULT ''"),
            ("battle_cards", "TEXT CHARACTER SET ascii NOT NULL"),
            ("team", "VARCHAR(256) CHARACTER SET ascii NOT NULL DEFAULT ''"),
            ("gems", "INT NOT NULL DEFAULT " + Configuration.Instance.Accounts.Gems),
            // Rewards ported from v64: wallet, Trophy World and Brawl Pass progress.
            ("highest_trophies", "INT NOT NULL DEFAULT 0"),
            ("coins", "INT NOT NULL DEFAULT 0"),
            ("power_points", "INT NOT NULL DEFAULT 0"),
            ("blings", "INT NOT NULL DEFAULT 0"),
            ("vault_keys", "VARCHAR(64) CHARACTER SET ascii NOT NULL DEFAULT ''"),
            ("random_rewards", "TEXT CHARACTER SET ascii NULL"),
            ("trophy_world_progress", "INT NOT NULL DEFAULT 0"),
            ("pass_season", "INT NOT NULL DEFAULT 0"),
            ("pass_tokens", "INT NOT NULL DEFAULT 0"),
            ("pass_free", "VARCHAR(64) CHARACTER SET ascii NOT NULL DEFAULT ''"),
            ("pass_premium", "VARCHAR(64) CHARACTER SET ascii NOT NULL DEFAULT ''"),
            ("pass_plus", "VARCHAR(64) CHARACTER SET ascii NOT NULL DEFAULT ''")
        };
        foreach (var (name, definition) in additions)
        {
            if (columns.Contains(name))
                continue;
            using var alter = DatabaseConnection.Command(db, $"ALTER TABLE players ADD COLUMN `{name}` {definition}");
            try
            {
                alter.ExecuteNonQuery();
            }
            catch (MySqlException e) when (e.Number == 1060)
            {
                // Another server instance may have added the column in the meantime.
            }
        }

        DatabaseConnection.Execute("""
            CREATE TABLE IF NOT EXISTS battle_rewards (
                result_id CHAR(32) CHARACTER SET ascii COLLATE ascii_bin PRIMARY KEY,
                player_id BIGINT UNSIGNED NOT NULL,
                trophies_before INT NOT NULL,
                trophies_after INT NOT NULL
            ) ENGINE=InnoDB
            """);
        DatabaseConnection.Execute("CREATE TABLE IF NOT EXISTS offer_purchases (player_id BIGINT UNSIGNED NOT NULL, offer_id INT NOT NULL, purchase_count INT NOT NULL, PRIMARY KEY (player_id, offer_id)) ENGINE=InnoDB");
    }
}
