namespace GroveGames.BehaviourTree.Collections;

internal static class BlackboardSlot
{
    private static readonly Lock s_lock = new();
    private static readonly Dictionary<(Type ValueType, string Name), int> s_slots = [];

    public static int GetOrAdd(Type valueType, string name)
    {
        using (s_lock.EnterScope())
        {
            if (!s_slots.TryGetValue((valueType, name), out var slot))
            {
                slot = s_slots.Count + 1;
                s_slots.Add((valueType, name), slot);
            }

            return slot;
        }
    }
}
