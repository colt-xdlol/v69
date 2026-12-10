namespace Supercell.Laser.Titan.Collections;
public class Vec<T> : List<T>
{
    public Vec()
    {
    }

    public Vec(IEnumerable<T> items) : base(items)
    {
    }

    public Vec(int count, T value)
    {
        for (int i = 0; i < count; i++)
            Add(value);
    }

    public void resize(int n, T value = default)
    {
        if (n < Count)
            RemoveRange(n, Count - n);
        while (Count < n)
            Add(value);
    }
}
