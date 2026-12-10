namespace Supercell.Laser.Logic.Battle.Objects;
public class Shot
{
    public int id = 0;
    public int data = 0;
    public int owner = 0;
    public int x = 0;
    public int y = 0;
    public int startX = 0;
    public int startY = 0;
    public int angle = 0;
    public int remaining = 0;
    public int damage = 0;
    public int state = 0;
    public int ended = 0;
    public bool hit = false;
    public bool super = false;
    public int due = 0;
    public int age = 0;
    public int range = 1;
    public int progress = 0;
    public int offsetX = 0;
    public int offsetY = 0;
    public int z = 0;
    public Shot()
    {
    }

    public Shot(int a0, int a1, int a2, int a3, int a4, int a5, int a6, int a7, int a8, int a9, int a10, int a11, bool a12, bool a13, int a14, int a15, int a16, int a17, int a18, int a19, int a20)
    {
        id = a0;
        data = a1;
        owner = a2;
        x = a3;
        y = a4;
        startX = a5;
        startY = a6;
        angle = a7;
        remaining = a8;
        damage = a9;
        state = a10;
        ended = a11;
        hit = a12;
        super = a13;
        due = a14;
        age = a15;
        range = a16;
        progress = a17;
        offsetX = a18;
        offsetY = a19;
        z = a20;
    }
}
