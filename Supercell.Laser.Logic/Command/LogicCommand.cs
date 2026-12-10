namespace Supercell.Laser.Logic.Command;
public abstract class LogicCommand
{
    public abstract int CommandType
    {
        get;
    }

    public abstract void Execute(Stream stream, HomeMode home);
}
