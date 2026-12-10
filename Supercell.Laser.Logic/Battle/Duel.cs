namespace Supercell.Laser.Logic.Battle;
public class Duel
{
    public BattleRules Rules { get; init; } = new();

    public ulong player;
    public int tick;
    public int handled = -1;
    public int received = -1;
    public int variation;
    public int rounds;
    public int width;
    public int height;
    public int pin = -1;
    public int pinTick;
    public int nextObject = 2;
    public int round;
    public int roundStart;
    public int resetAt = -1;
    public int winner = -1;
    public int killedBy = -1;
    public int killedPlayer = -1;
    public int killTick = -1;
    public MapData map;
    public Vec<Input> inputs = new();
    public Vec<Shot> shots = new();
    public Vec<int>[] teams =
    {
        new(),
        new()
    };
    public Map<int, int> skins = new();
    public int[] currentHero = new int[2];
    public int[] spawnX = new int[2];
    public int[] spawnY = new int[2];
    public Vec<int> roundWinners = new();
    public Hero[] heroes =
    {
        new(),
        new()
    };
    public Result result = new();
}
