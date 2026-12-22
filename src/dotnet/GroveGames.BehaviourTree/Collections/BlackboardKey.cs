namespace GroveGames.BehaviourTree.Collections;

public readonly struct BlackboardKey<T> : IEquatable<BlackboardKey<T>>
{
    private readonly string _name;
    private readonly int _slot;

    public string Name => _name;
    internal int Slot => _slot;

    public BlackboardKey(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        _name = name;
        _slot = BlackboardSlot.GetOrAdd(typeof(T), name);
    }

    public bool Equals(BlackboardKey<T> other)
    {
        return _slot == other._slot;
    }

    public override bool Equals(object? obj)
    {
        return obj is BlackboardKey<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _slot;
    }

    public override string ToString()
    {
        return _name;
    }

    public static bool operator ==(BlackboardKey<T> left, BlackboardKey<T> right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(BlackboardKey<T> left, BlackboardKey<T> right)
    {
        return !left.Equals(right);
    }
}
