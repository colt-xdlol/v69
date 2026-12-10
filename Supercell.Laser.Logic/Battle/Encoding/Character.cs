namespace Supercell.Laser.Logic.Battle.Encoding;
public static partial class BattleEncoding
{
    public static void character(BitWriter b, Hero h, int index, bool own)
    {
        b.boolean(h.skin >= 0);
        if (h.skin >= 0)
            b.positiveVInt((uint)(h.skin), 4);
        b.positiveInt(clampi(h.x, 0, 65535), 16);
        b.positiveInt(clampi(h.y, 0, 65535), 16);
        b.oftenZero(0, 4); // Z.
        b.positiveVInt((uint)(index), 3); // ClientAvatar index, team in the high nibble.
        b.positiveInt(0, 2);
        b.positiveInt(10, 4); // Visibility.
        b.boolean(false);
        b.boolean(false);
        b.boolean(false);
        b.oftenZero(0, 3);
        b.boolean(false);
        b.boolean(false);
        if (own)
        {
            b.boolean(false); // 87: controls removed.
            b.boolean(true); // 88: authoritative facing (V55 forced_angle).
            b.boolean(false); // 89: steering.
        }

        b.positiveInt(h.attackAngle, 9);
        b.positiveInt(h.angle, 9);
        b.positiveInt(h.walking ? 1 : h.attackTick < 3 ? 2 : 0, 3); // State: 0 idle, 1 walking.
        b.boolean(false);
        b.intValue(Math.Min(63, h.attackTick), 6); // Ticks since the last attack.
        for (int i = 0; i < 4; ++i)
            b.boolean(false);
        b.oftenZero(0, 4);
        b.oftenZero(0, 4);
        for (int i = 0; i < 12; ++i)
            b.boolean(false);
        b.oftenZero(0, 3);
        b.boolean(false);
        b.oftenZero(0, 3);
        b.positiveVInt((uint)(h.hp), 5);
        b.positiveVInt((uint)(h.maxHp), 5); // Max HP.
        if (h.hp <= 0)
        { // Death fields.
            b.intValue(0, 6);
            b.boolean(false);
            b.intValue(0, 6);
        }

        b.boolean(false);
        b.oftenZero(0, 3);
        b.oftenZero(0, 3);
        b.boolean(false); // 137.
        if (h.hp <= 0)
            b.boolean(false); // 138: present only for a dead character.
        b.boolean(false); // 139.
        b.positiveInt(0, 7);
        b.boolean(false);
        b.oftenZero(0, 3);
        b.boolean(false);
        if (own)
            b.boolean(false);
        for (int i = 0; i < 7; ++i)
            b.boolean(false);
        b.positiveInt(0, 2);
        for (int i = 0; i < 7; ++i)
            b.boolean(false);
        if (own)
            b.boolean(false);
        b.oftenZero(0, 3); // 248.
        // 257: one flag per skill slot, then Skill.decode (0xffadd4) for weapon and super.
        for (int i = 0; i < 4; ++i)
        {
            // Only the weapon slot of the own hero: other slots can be empty on the client (crash 0xffae20).
            int id = i == 0 && own ? h.weapon : -1;
            var sk = id >= 0 ? Csv.skill(id) : null;
            b.boolean(sk != null);
            if (sk == null)
                continue;
            b.oftenZero(0, 3); // 494: active time / 50 ms.
            b.oftenZero(0, 3); // 495: max active time / 50 ms.
            b.boolean(false); // 496.
            b.boolean(false); // 497.
            b.oftenZero(i == 0 ? (uint)(h.cooldown * h.Rules.TickMs / 50) : 0, 3); // 498: cooldown / 50 ms.
            b.boolean(false); // 499.
            if (sk.maxCharge >= 1) // 500: ammo, 1000 per shot.
                b.positiveInt(clampi(i == 0 ? h.ammo : 0, 0, 4095), 12);
            b.positiveInt(id, 10); // 501: skill row, replaces the client skill data (read in duels).
            b.boolean(false); // 503.
            b.boolean(false); // 504.
        }

        b.positiveInt(0, 2); // 258.
        b.boolean(false);
        b.boolean(false); // 259,260.
        if (h.hp > 0)
        {
            b.boolean(false);
            b.boolean(false);
        } // 268,269: alive only.

        b.boolean(false);
        b.boolean(false); // 274,276.
        b.positiveInt(0, 16); // 277.
        b.oftenZero(0, 5);
        b.positiveInt(0, 2);
        b.boolean(false);
        b.oftenZero(0, 3);
    }
}
