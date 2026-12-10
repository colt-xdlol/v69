namespace Supercell.Laser.Logic.Battle;
public static partial class BattleSimulation
{
    public static void handleInputs(Duel d)
    {
        foreach (var input in d.inputs)
        {
            d.handled = input.index; // Acknowledge only at the simulation tick.
            var h = d.heroes[0];
            if (input.type == 9 && input.pin >= 0)
            {
                d.pin = input.pin;
                d.pinTick = d.tick;
            }

            if (h.hp <= 0 || h.chargeTicks > 0 || d.resetAt >= 0 || d.winner >= 0)
                continue;
            if (input.type == 0 || input.type == 1)
                fire(d, 0, input, input.type == 1);
            if (input.type == 13)
                h.attackAngle = BattleMath.angle(input.x * 150 / 100, input.y);
            if (input.type == 2)
            {
                h.targetX = clampi(input.x, 0, d.width * tile - 1);
                h.targetY = clampi(input.y, 0, d.height * tile - 1);
                h.moving = input.stick > 0;
                h.angle = BattleMath.normalize(input.angle);
                h.attackAngle = h.angle;
            }
        }

        d.inputs.clear();
    }
}
