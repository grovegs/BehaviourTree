using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree;

public abstract class BehaviourTree<TContext> : IBehaviourTree
{
    private TContext _context;
    private TreeRunner? _runner;

    public virtual string Name => GetType().Name;
    public TContext Context => _context;
    public bool IsRunning => _runner is not null && _runner.IsRunning;
    public INode Root => GetRunner().Root;

    protected BehaviourTree()
    {
        _context = default!;
    }

    protected abstract void Build(NodeBuilder<TContext> root);

    public void Start()
    {
        GetRunner().Start();
    }

    public void Tick(float deltaTime)
    {
        _runner?.Tick(deltaTime);
    }

    public void Stop()
    {
        _runner?.Stop();
    }

    internal void Initialize(TContext context, IServiceProvider? services, BehaviourTreeTracer? tracer)
    {
        _context = context;
        var clock = new TreeClock();
        var builder = new NodeBuilder<TContext>(context, services, clock);
        Build(builder);
        _runner = new TreeRunner(this, builder.GetSingleNode(Name), clock, tracer);
    }

    private TreeRunner GetRunner()
    {
        return _runner ?? throw new InvalidOperationException($"{GetType().Name} has no nodes yet. Create trees with {nameof(IBehaviourTreeFactory)}.{nameof(IBehaviourTreeFactory.Create)}.");
    }
}
