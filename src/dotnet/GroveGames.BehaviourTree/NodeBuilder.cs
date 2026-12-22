using GroveGames.BehaviourTree.Nodes;
using GroveGames.BehaviourTree.Nodes.Composites;
using GroveGames.BehaviourTree.Nodes.Decorators;
using GroveGames.BehaviourTree.Nodes.Leaves;

namespace GroveGames.BehaviourTree;

public sealed class NodeBuilder<TContext>
{
    private readonly TContext _context;
    private readonly IServiceProvider? _services;
    private readonly TreeClock _clock;
    private readonly List<BehaviourNode<TContext>> _nodes;

    public TContext Context => _context;

    internal NodeBuilder(TContext context, IServiceProvider? services, TreeClock clock)
    {
        _context = context;
        _services = services;
        _clock = clock;
        _nodes = [];
    }

    public TService GetService<TService>() where TService : notnull
    {
        return _services?.GetService(typeof(TService)) is TService service ? service : throw new InvalidOperationException($"A node needs {typeof(TService)}, but the tree's factory has no such service.");
    }

    public NodeBuilder<TContext> Add(BehaviourNode<TContext> node, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (node is Composite<TContext> or Decorator<TContext>)
        {
            throw new ArgumentException($"{node.GetType().Name} takes child nodes. Pass a build function that adds them.", nameof(node));
        }

        node.Attach(_clock, name);
        _nodes.Add(node);
        return this;
    }

    public NodeBuilder<TContext> Add(Composite<TContext> node, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(build);

        node.Attach(_clock, name);
        node.SetChildren([.. BuildChildren(build)._nodes]);
        _nodes.Add(node);
        return this;
    }

    public NodeBuilder<TContext> Add(Decorator<TContext> node, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(build);

        node.Attach(_clock, name);
        node.SetChildren([BuildChildren(build).GetSingleNode(node.Name)]);
        _nodes.Add(node);
        return this;
    }

    public NodeBuilder<TContext> Selector(Action<NodeBuilder<TContext>> build)
    {
        return Add(new SelectorNode<TContext>(), build);
    }

    public NodeBuilder<TContext> Selector(string name, Action<NodeBuilder<TContext>> build)
    {
        return Add(new SelectorNode<TContext>(), build, name);
    }

    public NodeBuilder<TContext> PrioritySelector(Action<NodeBuilder<TContext>> build)
    {
        return Add(new PrioritySelectorNode<TContext>(), build);
    }

    public NodeBuilder<TContext> PrioritySelector(string name, Action<NodeBuilder<TContext>> build)
    {
        return Add(new PrioritySelectorNode<TContext>(), build, name);
    }

    public NodeBuilder<TContext> Sequence(Action<NodeBuilder<TContext>> build)
    {
        return Add(new SequenceNode<TContext>(), build);
    }

    public NodeBuilder<TContext> Sequence(string name, Action<NodeBuilder<TContext>> build)
    {
        return Add(new SequenceNode<TContext>(), build, name);
    }

    public NodeBuilder<TContext> Parallel(ParallelPolicy policy, Action<NodeBuilder<TContext>> build)
    {
        return Add(new ParallelNode<TContext>(policy), build);
    }

    public NodeBuilder<TContext> Parallel(string name, ParallelPolicy policy, Action<NodeBuilder<TContext>> build)
    {
        return Add(new ParallelNode<TContext>(policy), build, name);
    }

    public NodeBuilder<TContext> Condition(Func<TContext, bool> condition, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Add(new ConditionNode<TContext>(condition), name);
    }

    public NodeBuilder<TContext> Conditional(Func<TContext, bool> condition, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Add(new ConditionalNode<TContext>(condition), build, name);
    }

    public NodeBuilder<TContext> Abort(Func<TContext, bool> condition, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Add(new AbortNode<TContext>(condition), build, name);
    }

    public NodeBuilder<TContext> Reset(Func<TContext, bool> condition, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return Add(new ResetNode<TContext>(condition), build, name);
    }

    public NodeBuilder<TContext> Cooldown(float duration, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return Add(new CooldownNode<TContext>(duration), build, name);
    }

    public NodeBuilder<TContext> Delayer(float duration, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return Add(new DelayerNode<TContext>(duration), build, name);
    }

    public NodeBuilder<TContext> Repeater(RepeatMode mode, Action<NodeBuilder<TContext>> build, int maxCount = -1, string? name = null)
    {
        return Add(new RepeaterNode<TContext>(mode, maxCount), build, name);
    }

    public NodeBuilder<TContext> Inverter(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return Add(new InverterNode<TContext>(), build, name);
    }

    public NodeBuilder<TContext> Succeeder(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return Add(new SucceederNode<TContext>(), build, name);
    }

    public NodeBuilder<TContext> Failer(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return Add(new FailerNode<TContext>(), build, name);
    }

    public NodeBuilder<TContext> SuccessOnce(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return Add(new SuccessOnceNode<TContext>(), build, name);
    }

    internal BehaviourNode<TContext> GetSingleNode(string parentName)
    {
        return _nodes.Count == 1 ? _nodes[0] : throw new InvalidOperationException($"{parentName} takes exactly one child node, but {_nodes.Count} were added.");
    }

    private NodeBuilder<TContext> BuildChildren(Action<NodeBuilder<TContext>> build)
    {
        var children = new NodeBuilder<TContext>(_context, _services, _clock);
        build(children);
        return children;
    }
}
