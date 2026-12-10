namespace Supercell.Laser.Logic.Battle.Encoding;
public static partial class BattleEncoding
{
    public static void projectile(BitWriter b, Shot p)
    {
        var data = Csv.projectile(p.data);
        if (data.fixedXY)
        {
            b.intValue(p.x, 16);
            b.intValue(p.y, 16);
        }
        else
        {
            b.positiveInt(p.x, 16);
            b.positiveInt(p.y, 16);
        }

        b.oftenZero(p.z, 4);
        b.positiveVInt(p.owner | (p.owner << 4), 3);
        b.positiveInt(0, 2);
        b.boolean(false); // 524,525 (base status data).
        b.boolean(false);
        b.boolean(false); // 47.
        b.positiveInt(p.state, 3); // 474.
        b.boolean(false); // 475: bounce tile.
        b.boolean(false); // 479.
        b.positiveInt(p.progress, 10); // 486: scale/distance delta.
        b.boolean(false); // 487: secondary delta.
        if (!data.hidden)
            b.positiveInt(p.angle, 9); // 490.
        b.boolean(p.age == 1); // 491: launch data only on the first frame.
        if (p.age == 1 && data.fixedXY)
        {
            b.intValue(p.startX, 16);
            b.intValue(p.startY, 16);
        }
        else if (p.age == 1)
        {
            b.positiveVInt(p.startX, 4);
            b.positiveVInt(p.startY, 4);
        }

        b.positiveInt(0, 5); // 493.
        b.boolean(false); // 505: status effects.
    }
}
