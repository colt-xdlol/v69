namespace Supercell.Laser.Titan.Collections;
public static class Compat
{
    public static int size<T>(this ICollection<T> x) => x.Count;
    public static int size(this string x) => x.Length;
    public static bool empty<T>(this ICollection<T> x) => x.Count == 0;
    public static bool empty(this string x) => string.IsNullOrEmpty(x);
    public static void push_back<T>(this ICollection<T> x, T v) => x.Add(v);
    public static void emplace_back<A, B>(this List<(A, B)> x, A a, B b) => x.Add((a, b));
    public static T back<T>(this IList<T> x) => x[^1];
    public static void clear<T>(this ICollection<T> x) => x.Clear();
}
