namespace Supercell.Laser.Logic.Data;

public class SkillData
{
    public string name = "";
    public string behavior = "";
    public Vec<int> projectiles = new();
    public int range = 0;
    public int damage = 0;
    public int bullets = 0;
    public int spread = 0;
    public int cooldownMs = 0;
    public int activeMs = 0;
    public int castMs = 0;
    public int betweenMs = 0;
    public int rechargeMs = 0;
    public int maxCharge = 0;
    public int chargeSpeed = 0;
    public bool immediate = false;
    public bool twoGuns = false;
    public SkillData()
    {
    }

    public SkillData(string a0, string a1, Vec<int> a2, int a3, int a4, int a5, int a6, int a7, int a8, int a9, int a10, int a11, int a12, int a13, bool a14, bool a15)
    {
        name = a0;
        behavior = a1;
        projectiles = a2;
        range = a3;
        damage = a4;
        bullets = a5;
        spread = a6;
        cooldownMs = a7;
        activeMs = a8;
        castMs = a9;
        betweenMs = a10;
        rechargeMs = a11;
        maxCharge = a12;
        chargeSpeed = a13;
        immediate = a14;
        twoGuns = a15;
    }
}
