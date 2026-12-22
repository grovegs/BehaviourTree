namespace GroveGames.BehaviourTree.Nodes;

[Flags]
internal enum NodeHooks : byte
{
    None = 0,
    Enter = 1,
    Abort = 2,
    Exit = 4,
    Reset = 8,
}
