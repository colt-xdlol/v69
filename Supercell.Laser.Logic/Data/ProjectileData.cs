namespace Supercell.Laser.Logic.Data;

public class ProjectileData
{
    public int id = 0;
    public string name = "";
    public string logicName = "";
    public int speed = 0;
    public int radius = 0;
    public int travelType = 0;
    public int triggerMs = 0;
    public int explosionMs = 0;
    public bool piercing = false;
    public bool passesWalls = false;
    public bool bouncing = false;
    public bool fixedXY = false;
    public bool hidden = false;
    public bool supported = false;
    public ProjectileData()
    {
    }

    public ProjectileData(int a0, string a1, string a2, int a3, int a4, int a5, int a6, int a7, bool a8, bool a9, bool a10, bool a11, bool a12, bool a13)
    {
        id = a0;
        name = a1;
        logicName = a2;
        speed = a3;
        radius = a4;
        travelType = a5;
        triggerMs = a6;
        explosionMs = a7;
        piercing = a8;
        passesWalls = a9;
        bouncing = a10;
        fixedXY = a11;
        hidden = a12;
        supported = a13;
    }
}
