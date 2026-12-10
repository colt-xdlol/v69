namespace Supercell.Laser.Titan.Collections;
public class Map<K, V> : SortedDictionary<K, V>
{
    public Entry<V> find(K k) => TryGetValue(k, out var v) ? new(v) : null;
    public Entry<V> end() => null;
}
