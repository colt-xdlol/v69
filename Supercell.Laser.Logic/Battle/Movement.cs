namespace Supercell.Laser.Logic.Battle;
public static partial class BattleSimulation
{
    // Tile codes with BlocksMovement in tiles.csv.
    static readonly Lazy<string> blockingCodes = new(() =>
    {
        var t = Csv.table("csv_logic/tiles.csv");
        if (t == null)
            return "";
        return string.Concat(Enumerable.Range(0, t.size()).Where(i => t.value(i, "TileCode").Length == 1 && t.value(i, "TileCode") != "-" && t.flag(i, "BlocksMovement")).Select(i => t.value(i, "TileCode")));
    });
    public static bool blocks(char code) => blockingCodes.Value.Contains(code);
    // V55 movementBlockedWithProfile: a blocking tile is a rectangle grown by the clearance,
    // and only its inside blocks, so the hero can slide along the exact boundary.
    public static bool blocked(Duel d, int x, int y)
    {
        if (d.map == null)
            return false;
        int c = d.Rules.HeroRadius;
        for (int ty = floorDiv(y - c, tile); ty <= floorDiv(y + c, tile); ++ty)
        {
            for (int tx = floorDiv(x - c, tile); tx <= floorDiv(x + c, tile); ++tx)
            {
                bool solid = tx < 0 || ty < 0 || tx >= d.map.width || ty >= d.map.height;
                if (!solid)
                {
                    var line = d.map.rows[(int)(ty)];
                    solid = (int)(tx) < line.size() && blocks(line[(int)(tx)]);
                }

                if (!solid)
                    continue;
                if (x > tx * tile - c && x < (tx + 1) * tile + c && y > ty * tile - c && y < (ty + 1) * tile + c)
                    return true;
            }
        }

        return false;
    }

    public static bool solidPoint(Duel d, int x, int y)
    {
        int tx = floorDiv(x, tile), ty = floorDiv(y, tile);
        return d.map == null || tx < 0 || ty < 0 || tx >= d.width || ty >= d.height || blocks(d.map.rows[ty][tx]);
    }

    public static bool slide(Duel d, Hero h, int nx, int ny)
    {
        if (!blocked(d, nx, ny))
        {
            h.x = nx;
            h.y = ny;
            return true;
        }

        long dx = nx - h.x, dy = ny - h.y;
        bool canX = dx != 0 && !blocked(d, nx, h.y);
        bool canY = dy != 0 && !blocked(d, h.x, ny);
        if (canX && (!canY || dx * dx >= dy * dy))
            h.x = nx;
        else if (canY)
            h.y = ny;
        else
            return false;
        return true;
    }

    // V55 Character move: speed / 20 per tick towards the joystick point, stop on arrival.
    // A wall keeps the point, so a held stick resumes as soon as a step is possible.
    public static void step(Duel d, Hero h)
    {
        h.walking = false;
        if (!h.moving)
            return;
        int speed = h.speed * d.Rules.TickMs / 1000;
        long dx = h.targetX - h.x, dy = h.targetY - h.y;
        if (speed <= 0 || dx * dx + dy * dy <= (long)(speed) * speed)
        {
            if (!blocked(d, h.targetX, h.targetY))
            {
                h.x = h.targetX;
                h.y = h.targetY;
            }

            h.moving = false;
            return;
        }

        var nx = h.x + (BattleMath.cos(h.angle) * h.speed / 1024) * d.Rules.TickMs / 1000;
        var ny = h.y + (BattleMath.sin(h.angle) * h.speed / 1024) * d.Rules.TickMs / 1000;
        h.walking = slide(d, h, nx, ny);
        h.x = clampi(h.x, 101, d.width * tile - 102);
        h.y = clampi(h.y, 101, d.height * tile - 102);
    }
}
