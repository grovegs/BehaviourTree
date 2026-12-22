namespace GroveGames.BehaviourTree;

public sealed class BehaviourTreeTracer
{
    private readonly List<IBehaviourTree> _trees;
    private int _version;

    public IReadOnlyList<IBehaviourTree> Trees => _trees;
    public int Version => _version;

    public BehaviourTreeTracer()
    {
        _trees = [];
        _version = 0;
    }

    internal void Add(IBehaviourTree tree)
    {
        _trees.Add(tree);
        _version++;
    }

    internal void Remove(IBehaviourTree tree)
    {
        _trees.Remove(tree);
        _version++;
    }
}
