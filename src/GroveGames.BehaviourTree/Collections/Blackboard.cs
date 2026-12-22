namespace GroveGames.BehaviourTree.Collections;

public sealed class Blackboard : IBlackboard
{
    private abstract class Entry
    {
        public abstract void Clear();
    }

    private sealed class Entry<T> : Entry
    {
        private T _value;
        private bool _hasValue;

        public Entry()
        {
            _value = default!;
            _hasValue = false;
        }

        public void SetValue(T value)
        {
            _value = value;
            _hasValue = true;
        }

        public bool TryGetValue(out T value)
        {
            value = _value;
            return _hasValue;
        }

        public override void Clear()
        {
            _value = default!;
            _hasValue = false;
        }
    }

    private Entry?[] _entries;

    public Blackboard()
    {
        _entries = [];
    }

    public void SetValue<T>(BlackboardKey<T> key, T value)
    {
        var slot = key.Slot;
        var entries = _entries;

        if (slot < entries.Length && entries[slot] is Entry<T> entry)
        {
            entry.SetValue(value);
            return;
        }

        AddEntry(key, value);
    }

    public bool TryGetValue<T>(BlackboardKey<T> key, out T value)
    {
        var slot = key.Slot;
        var entries = _entries;

        if (slot < entries.Length && entries[slot] is Entry<T> entry)
        {
            return entry.TryGetValue(out value);
        }

        value = default!;
        return false;
    }

    public void DeleteValue<T>(BlackboardKey<T> key)
    {
        var slot = key.Slot;

        if (slot < _entries.Length)
        {
            _entries[slot]?.Clear();
        }
    }

    public void Clear()
    {
        foreach (var entry in _entries)
        {
            entry?.Clear();
        }
    }

    private void AddEntry<T>(BlackboardKey<T> key, T value)
    {
        if (key.Slot == 0)
        {
            throw new ArgumentException($"The key has no name. Create it with new {nameof(BlackboardKey<T>)}(name).", nameof(key));
        }

        if (key.Slot >= _entries.Length)
        {
            Array.Resize(ref _entries, Math.Max(key.Slot + 1, _entries.Length * 2));
        }

        var entry = new Entry<T>();
        entry.SetValue(value);
        _entries[key.Slot] = entry;
    }
}
