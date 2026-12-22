using System.Collections.Generic;

using Godot;

using GroveGames.BehaviourTree.Collections;

namespace GroveGames.BehaviourTree;

#pragma warning disable GD0302
public sealed class VariantBlackboard : IBlackboard
{
    private readonly Dictionary<string, Variant> _values;

    public VariantBlackboard()
    {
        _values = [];
    }

    public void SetValue<T>(BlackboardKey<T> key, T value)
    {
        _values[key.Name] = Variant.From(value);
    }

    public bool TryGetValue<T>(BlackboardKey<T> key, out T value)
    {
        if (_values.TryGetValue(key.Name, out var variant))
        {
            value = variant.As<T>();
            return true;
        }

        value = default;
        return false;
    }

    public void DeleteValue<T>(BlackboardKey<T> key)
    {
        _values.Remove(key.Name);
    }

    public void Clear()
    {
        _values.Clear();
    }
}
#pragma warning restore GD0302
