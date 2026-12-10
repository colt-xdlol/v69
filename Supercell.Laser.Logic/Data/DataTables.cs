namespace Supercell.Laser.Logic.Data;
public static class DataTables
{
    static Dictionary<string, CsvTable> files = new();
    static Dictionary<int, CsvTable> classes = new();
    static Vec<CharacterData> characterRows = new();
    static Vec<SkillData> skillRows = new();
    static Vec<ProjectileData> projectileRows = new();
    static Vec<CardData> cardRows = new();
    static Vec<BrawlerData> brawlerRows = new();
    static Vec<SkinData> skinRows = new();
    static Vec<CosmeticData> thumbnailRows = new();
    static Vec<CosmeticData> titleRows = new();
    static Vec<CosmeticData> frameRows = new();
    static Vec<LocationData> locationRows = new();
    static Vec<MapData> mapRows = new();
    static Vec<VariationData> variationRows = new();
    public static class Class
    {
        public const int projectile = 6;
        public const int skill = 20;
        public const int location = 15;
        public const int character = 16;
        public const int card = 23;
        public const int thumbnail = 28;
        public const int emote = 52;
        public const int skin = 29;
        public const int title = 76;
        public const int frame = 85;
    }

    public static CsvTable table(string name) => files.GetValueOrDefault(name);
    public static CsvTable table(int id) => classes.GetValueOrDefault(id);
    static CsvTable require(string name) => table("csv_logic/" + name + ".csv") ?? throw new InvalidDataException(name);
    static int number(string s) => int.TryParse(s, out int n) ? n : 0;
    public static void load(string assets)
    {
        if (files.Count != 0)
            return;
        foreach (var (file, id) in new (string, int)[]
        {
            ("csv_logic/accessories.csv", 50),
            ("csv_logic/actions.csv", 128),
            ("csv_logic/ad_placements.csv", 84),
            ("csv_logic/alliance_badges.csv", 8),
            ("csv_logic/alliance_league_modes.csv", 63),
            ("csv_logic/alliance_league_ranks.csv", 64),
            ("csv_logic/alliance_roles.csv", 25),
            ("csv_logic/area_effects_logic.csv", 150),
            ("csv_logic/area_effects_skin.csv", 17),
            ("csv_logic/battle_feats.csv", 78),
            ("csv_logic/boss_quiz.csv", 153),
            ("csv_logic/boss_quiz_odd.csv", 156),
            ("csv_logic/bosses.csv", 22),
            ("csv_logic/bp_tail_reward_choices.csv", 130),
            ("csv_logic/brawler_box_rewards.csv", 116),
            ("csv_logic/brawler_early_access.csv", 118),
            ("csv_logic/brawler_rarities.csv", 151),
            ("csv_logic/brawler_trophy_reward_types.csv", 134),
            ("csv_logic/brawler_trophy_rewards.csv", 135),
            ("csv_logic/buddies.csv", 122),
            ("csv_logic/buddy_shop.csv", 126),
            ("csv_logic/campaign.csv", 21),
            ("csv_logic/cards.csv", 23),
            ("csv_logic/carryables.csv", 60),
            ("csv_logic/catalog_collections.csv", 77),
            ("csv_logic/challenges.csv", 49),
            ("csv_logic/characters.csv", 16),
            ("csv_logic/chronos_asset_ids.csv", 98),
            ("csv_logic/class_archetypes.csv", 90),
            ("csv_logic/club_piggy_levels.csv", 82),
            ("csv_logic/club_piggy_types.csv", -1),
            ("csv_logic/club_piggy_wins.csv", 81),
            ("csv_logic/collab_game_modes.csv", 102),
            ("csv_logic/collabs.csv", 89),
            ("csv_logic/companion_triggers.csv", 152),
            ("csv_logic/competitive_pass_tiers.csv", 103),
            ("csv_logic/components_logic.csv", 113),
            ("csv_logic/conditions.csv", 127),
            ("csv_logic/contest_types.csv", 109),
            ("csv_logic/daily_win_track.csv", 121),
            ("csv_logic/daily_win_track_type.csv", 123),
            ("csv_logic/drop_rates.csv", 149),
            ("csv_logic/emote_bundles.csv", 53),
            ("csv_logic/emote_pools.csv", -1),
            ("csv_logic/emotes.csv", 52),
            ("csv_logic/enumerated_id_lists.csv", 83),
            ("csv_logic/event_modifiers.csv", 111),
            ("csv_logic/event_slots.csv", 93),
            ("csv_logic/game_mode_variations.csv", 48),
            ("csv_logic/gear_boosts.csv", 62),
            ("csv_logic/gear_levels.csv", 61),
            ("csv_logic/gear_rarities.csv", 71),
            ("csv_logic/globals.csv", 3),
            ("csv_logic/intro_flows.csv", 95),
            ("csv_logic/items_logic.csv", 154),
            ("csv_logic/items_skin.csv", 18),
            ("csv_logic/locales.csv", 1),
            ("csv_logic/location_themes.csv", 47),
            ("csv_logic/locations.csv", 15),
            ("csv_logic/map_spawn_points.csv", 157),
            ("csv_logic/map_templates.csv", 55),
            ("csv_logic/maps.csv", 19),
            ("csv_logic/mastery_hero_confs.csv", 74),
            ("csv_logic/mastery_levels.csv", 73),
            ("csv_logic/mastery_points.csv", 75),
            ("csv_logic/mastery_reward_types.csv", -1),
            ("csv_logic/mega_showdown_events.csv", 158),
            ("csv_logic/messages.csv", 40),
            ("csv_logic/milestones.csv", 39),
            ("csv_logic/name_colors.csv", 43),
            ("csv_logic/night_market_bundles.csv", -1),
            ("csv_logic/night_market_items.csv", 92),
            ("csv_logic/player_frames.csv", 85),
            ("csv_logic/player_map_environments.csv", 54),
            ("csv_logic/player_thumbnail_pools.csv", -1),
            ("csv_logic/player_thumbnails.csv", 28),
            ("csv_logic/player_titles.csv", 76),
            ("csv_logic/pricepoints.csv", 104),
            ("csv_logic/progression_skin_details.csv", 105),
            ("csv_logic/projectiles_logic.csv", 125),
            ("csv_logic/projectiles_skin.csv", -1),
            ("csv_logic/random_reward_containers.csv", 80),
            ("csv_logic/random_rewards.csv", 79),
            ("csv_logic/ranked_locations.csv", 59),
            ("csv_logic/ranked_ranks.csv", 58),
            ("csv_logic/ranked_season_rank_rewards.csv", 162),
            ("csv_logic/ranked_star_rewards.csv", 88),
            ("csv_logic/record_levels.csv", 34),
            ("csv_logic/records.csv", 33),
            ("csv_logic/regions.csv", 14),
            ("csv_logic/resources.csv", 5),
            ("csv_logic/roguelite_cards.csv", 119),
            ("csv_logic/roguelite_decks.csv", 120),
            ("csv_logic/roguelite_skill_families.csv", 140),
            ("csv_logic/seasonal_skin_sections.csv", 56),
            ("csv_logic/shop_minor_reward_pools.csv", 148),
            ("csv_logic/shop_panel_layouts.csv", 69),
            ("csv_logic/shop_style_sets.csv", 70),
            ("csv_logic/shop_tabs.csv", 139),
            ("csv_logic/skills.csv", 20),
            ("csv_logic/skin_albums.csv", 110),
            ("csv_logic/skin_campaigns.csv", 57),
            ("csv_logic/skin_confs.csv", 44),
            ("csv_logic/skin_pools.csv", 142),
            ("csv_logic/skin_rarities.csv", 86),
            ("csv_logic/skins.csv", 29),
            ("csv_logic/spray_pools.csv", 145),
            ("csv_logic/sprays.csv", 68),
            ("csv_logic/status_effects_logic.csv", 87),
            ("csv_logic/status_effects_skin.csv", 117),
            ("csv_logic/string_replacement.csv", 106),
            ("csv_logic/swarm_exp_levels.csv", 141),
            ("csv_logic/themes.csv", 41),
            ("csv_logic/tiles.csv", 27),
            ("csv_logic/time_spawn_stages_setup.csv", 132),
            ("csv_logic/time_spawns.csv", 131),
            ("csv_logic/total_prestige_rewards.csv", 136),
            ("csv_logic/traits.csv", 108),
            ("csv_logic/transform_hero_confs.csv", -1),
            ("csv_logic/trophy_season_reward_levels.csv", -1),
            ("csv_logic/trophy_world_milestones.csv", -1),
            ("csv_logic/trophy_world_parts.csv", -1),
            ("csv_logic/trophy_worlds.csv", 114),
            ("csv_logic/vault_products.csv", 129),
            ("csv_logic/visual_offer_groupings.csv", 101),
            ("csv_client/animations.csv", 24),
            ("csv_client/availability_window.csv", 100),
            ("csv_client/billing_packages.csv", 2),
            ("csv_client/bp_purchase_popup.csv", 65),
            ("csv_client/buddy_offsets.csv", 147),
            ("csv_client/client_globals.csv", 9),
            ("csv_client/color_gradients.csv", 46),
            ("csv_client/companion_emotion_visuals.csv", 155),
            ("csv_client/components_client.csv", 115),
            ("csv_client/credits.csv", 13),
            ("csv_client/effects_sc_refs.csv", -1),
            ("csv_client/faces.csv", 30),
            ("csv_client/fame_tiers.csv", 72),
            ("csv_client/health_bars.csv", 11),
            ("csv_client/hints.csv", 36),
            ("csv_client/local_notifications.csv", 51),
            ("csv_client/location_features.csv", 66),
            ("csv_client/login_calendar_items.csv", 67),
            ("csv_client/music.csv", 12),
            ("csv_client/oddity_shop_reactions.csv", 143),
            ("csv_client/particle_emitters_sc_refs.csv", -1),
            ("csv_client/ranked_role_suggestions.csv", 159),
            ("csv_client/shop_items.csv", 45),
            ("csv_client/skill_info_stats.csv", 161),
            ("csv_client/skills_skin.csv", 160),
            ("csv_client/sounds.csv", 4),
            ("csv_client/special_rush_event_texts.csv", 133),
            ("csv_client/tutorial.csv", 26)
        }

        )
        {
            var t = new CsvTable(file, id);
            t.load(Path.Combine(assets, file));
            files.Add(file, t);
            if (id >= 0)
                classes.TryAdd(id, t);
        }

        build();
    }

    static Vec<int> Projectiles(CsvTable t, int i, CsvTable render) => new(t.values(i, "Projectiles").SelectMany(s => s.Split(';')).Select(render.find).Where(i => i >= 0));
    static Vec<CosmeticData> items(CsvTable t) => new(Enumerable.Range(0, t.size()).Select(i => new CosmeticData(i, t.name(i), t.flag(i, "Disabled"))));
    static void build()
    {
        var chars = require("characters");
        var skills = require("skills");
        for (int i = 0; i < chars.size(); i++)
            characterRows.Add(new(i, chars.name(i), chars.value(i, "Type"), chars.flag(i, "Disabled"), chars.flag(i, "LockedForChronos"), number(chars.value(i, "Hitpoints")), number(chars.value(i, "Speed")), number(chars.value(i, "ProjectileStartZ")), number(chars.value(i, "CollisionRadius")), number(chars.value(i, "TwoWeaponAttackEffectOffset")), skills.find(chars.value(i, "WeaponSkill")), skills.find(chars.value(i, "UltimateSkill"))));
        var render = require("projectiles_skin");
        var logic = require("projectiles_logic");
        for (int i = 0; i < render.size(); i++)
        {
            int row = logic.find(render.value(i, "LogicProjectile"));
            int n(string k) => number(logic.value(row, k));
            bool f(string k) => logic.flag(row, k);
            bool supported = row >= 0 && !f("Indirect") && !f("IsBouncing") && n("PreExplosionTimeMs") == 0 && n("TriggerWithDelayMs") == 0 && n("TravelType") == 0 && logic.value(row, "OnAllyHitActions") == "" && logic.value(row, "OnEnemyHitActions") == "" && logic.value(row, "OnTargetReachedActions") == "";
            projectileRows.Add(new(i, render.name(i), render.value(i, "LogicProjectile"), n("Speed"), n("Radius"), n("TravelType"), n("TriggerWithDelayMs"), n("PreExplosionTimeMs"), f("PiercesCharacters"), f("PassesEnvironment") || f("PiercesEnvironment"), f("IsBouncing"), f("IgnoreLevelBorder"), render.value(i, "Rendering") == "Hide", supported));
        }

        for (int i = 0; i < skills.size(); i++)
        {
            int n(string k) => number(skills.value(i, k));
            skillRows.Add(new(skills.name(i), skills.value(i, "BehaviorType"), Projectiles(skills, i, render), n("CastingRange") * 100, n("Damage"), n("NumBulletsInOneAttack"), n("Spread"), n("Cooldown"), n("ActiveTime"), n("CastingTime"), n("MsBetweenAttacks"), n("RechargeTime"), n("MaxCharge"), n("ChargeSpeed"), skills.flag(i, "ExecuteFirstAttackImmediately"), skills.flag(i, "TwoGuns")));
        }

        var cards = require("cards");
        Dictionary<string, int> unlock = new();
        for (int i = 0; i < cards.size(); i++)
        {
            cardRows.Add(new(i, cards.name(i), cards.value(i, "Target")));
            if (cards.name(i).EndsWith("_unlock"))
                unlock.TryAdd(cards.value(i, "Target"), i);
        }

        foreach (var c in characterRows)
            if (c.type == "Hero" && !c.disabled && !c.lockedForChronos && unlock.TryGetValue(c.name, out int card))
                brawlerRows.Add(new(c.id, card));
        var confs = require("skin_confs");
        var skins = require("skins");
        for (int i = 0; i < skins.size(); i++)
        {
            int conf = confs.find(skins.value(i, "Conf"));
            int character = characterRows.FindIndex(c => c.name == confs.value(conf, "Character"));
            // ObtainType 9: progression skins (per-level Colt/Dynamike skins). Their level
            // state is not sent to the client, which crashes loading them in battle.
            bool progression = skins.value(i, "ObtainType") == "9";
            skinRows.Add(new(Projectiles(confs, conf, render), i, skins.name(i), character, skins.flag(i, "Disabled") || progression));
        }

        thumbnailRows = items(require("player_thumbnails"));
        titleRows = items(require("player_titles"));
        frameRows = items(require("player_frames"));
        var locs = require("locations");
        for (int i = 0; i < locs.size(); i++)
            locationRows.Add(new(i, locs.name(i), locs.value(i, "GameModeVariation"), locs.value(i, "Map"), locs.flag(i, "Disabled")));
        var maps = require("maps");
        for (int i = 0; i < maps.size(); i++)
        {
            var rows = maps.values(i, "Data");
            mapRows.Add(new(maps.name(i), rows.Count == 0 ? 0 : rows[0].Length, rows.Count, rows));
        }

        var modes = require("game_mode_variations");
        for (int i = 0; i < modes.size(); i++)
            variationRows.Add(new(number(modes.value(i, "Variation")), modes.name(i), number(modes.value(i, "NumberOfRounds")), number(modes.value(i, "TeamSize")), number(modes.value(i, "TeamCount"))));
    }

    public static Vec<CharacterData> characters() => characterRows;
    public static Vec<CardData> cards() => cardRows;
    public static Vec<BrawlerData> brawlers() => brawlerRows;
    public static Vec<SkinData> skins() => skinRows;
    public static Vec<CosmeticData> thumbnails() => thumbnailRows;
    public static Vec<CosmeticData> titles() => titleRows;
    public static Vec<CosmeticData> frames() => frameRows;
    public static Vec<LocationData> locations() => locationRows;
    public static SkillData skill(int i) => i < 0 || i >= skillRows.Count ? null : skillRows[i];
    public static ProjectileData projectile(int i) => i < 0 || i >= projectileRows.Count ? null : projectileRows[i];
    public static BrawlerData brawler(int i) => brawlerRows.Find(b => b.character == i);
    public static int skinCharacter(int i) => i < 0 || i >= skinRows.Count ? -1 : skinRows[i].character;
    public static LocationData location(int i) => i < 0 || i >= locationRows.Count ? null : locationRows[i];
    public static MapData map(string n) => mapRows.Find(m => m.name == n);
    public static VariationData variation(string n) => variationRows.Find(v => v.name == n);
    public static int firstLocation(string mode) => locationRows.Find(l => !l.disabled && l.mode == mode)?.id ?? -1;
}
