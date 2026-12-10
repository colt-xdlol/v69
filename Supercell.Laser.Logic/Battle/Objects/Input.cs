namespace Supercell.Laser.Logic.Battle.Objects;
public class Input
{
    public int index = 0;
    public int type = 0;
    public int x = 0;
    public int y = 0;
    public int pin = -1;
    public int angle = 0;
    public int stick = 0;
    public bool automatic = false;
    public Input()
    {
    }

    public Input(int a0, int a1, int a2, int a3, int a4, int a5, int a6, bool a7)
    {
        index = a0;
        type = a1;
        x = a2;
        y = a3;
        pin = a4;
        angle = a5;
        stick = a6;
        automatic = a7;
    }
}
