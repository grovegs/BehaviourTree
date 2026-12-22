namespace GroveGames.BehaviourTree;

public sealed class BehaviourTreeFactory : IBehaviourTreeFactory
{
    private readonly IServiceProvider? _services;
    private readonly BehaviourTreeTracer? _tracer;

    public BehaviourTreeFactory(IServiceProvider? services = null, BehaviourTreeTracer? tracer = null)
    {
        _services = services;
        _tracer = tracer;
    }

    public TTree Create<TTree, TContext>(TContext context) where TTree : BehaviourTree<TContext>, new()
    {
        var tree = new TTree();
        tree.Initialize(context, _services, _tracer);
        return tree;
    }
}
