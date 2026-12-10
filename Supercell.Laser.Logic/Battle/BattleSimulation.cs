namespace Supercell.Laser.Logic.Battle;
public static partial class BattleSimulation
{
    public const int tile = 300;
    public const int objectBase = 1000000;
    public static int clampi(int v, int lo, int hi) => Math.Clamp(v, lo, hi);
    public static int floorDiv(int a, int b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    public static int ticks(int ms, BattleRules rules) => (ms + rules.TickMs - 1) / rules.TickMs;
}
