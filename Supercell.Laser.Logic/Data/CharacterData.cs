namespace Supercell.Laser.Logic.Data;

public class CharacterData
{
    public int id = 0;
    public string name = "";
    public string type = "";
    public bool disabled = false;
    public bool lockedForChronos = false;
    public int hitpoints = 0;
    public int speed = 0;
    public int projectileZ = 0;
    public int collisionRadius = 0;
    public int twoWeaponOffset = 0;
    public int weapon = 0;
    public int ultimate = 0;
    public CharacterData()
    {
    }

    public CharacterData(int a0, string a1, string a2, bool a3, bool a4, int a5, int a6, int a7, int a8, int a9, int a10, int a11)
    {
        id = a0;
        name = a1;
        type = a2;
        disabled = a3;
        lockedForChronos = a4;
        hitpoints = a5;
        speed = a6;
        projectileZ = a7;
        collisionRadius = a8;
        twoWeaponOffset = a9;
        weapon = a10;
        ultimate = a11;
    }
}
