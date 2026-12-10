namespace Supercell.Laser.Logic.Battle.Objects;
public class Hero
{
    public BattleRules Rules { get; init; } = new();

    public int character = 0;
    public int skin = -1;
    public int x = 0;
    public int y = 0;
    public int targetX = 0;
    public int targetY = 0;
    public bool moving = false;
    public bool walking = false;
    public int angle = 90;
    public int attackAngle = 90;
    public int hp = 1;
    public int maxHp = 1;
    public int weapon = -1;
    public int ultimate = -1;
    public int ammo = 0;
    public int cooldown = 0;
    public int attackTick = 63;
    public int attackSequence = 0;
    public int superCharge = 0;
    public int chargeTicks = 0;
    public int chargeSpeed = 0;
    public int chargeDamage = 0;
    public bool chargeHit = false;
    public int speed = 0;
    public Hero()
    {
    }

    public Hero(int a0, int a1, int a2, int a3, int a4, int a5, bool a6, bool a7, int a8, int a9, int a10, int a11, int a12, int a13, int a14, int a15, int a16, int a17, int a18, int a19, int a20, int a21, bool a22, int a23)
    {
        character = a0;
        skin = a1;
        x = a2;
        y = a3;
        targetX = a4;
        targetY = a5;
        moving = a6;
        walking = a7;
        angle = a8;
        attackAngle = a9;
        hp = a10;
        maxHp = a11;
        weapon = a12;
        ultimate = a13;
        ammo = a14;
        cooldown = a15;
        attackTick = a16;
        attackSequence = a17;
        superCharge = a18;
        chargeTicks = a19;
        chargeSpeed = a20;
        chargeDamage = a21;
        chargeHit = a22;
        speed = a23;
    }
}
