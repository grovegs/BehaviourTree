namespace GroveGames.BehaviourTree;

public sealed class BehaviourTreeTracer
{
    private readonly List<IBehaviourTree> _trees;

    public IReadOnlyList<IBehaviourTree> Trees => _trees;

    public BehaviourTreeTracer()
    {
        _trees = [];
    }

    internal void Add(IBehaviourTree tree)
    {
        _trees.Add(tree);
    }

    internal void Remove(IBehaviourTree tree)
    {
        _trees.Remove(tree);
    }
}
