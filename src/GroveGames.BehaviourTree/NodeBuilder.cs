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
    private readonly List<BehaviourNode> _nodes;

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

        node.SetContext(_context);
        return AddLeaf(node, name);
    }

    public NodeBuilder<TContext> Add(Composite<TContext> node, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(build);

        node.SetContext(_context);
        return AddComposite(node, build, name);
    }

    public NodeBuilder<TContext> Add(Decorator<TContext> node, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(build);

        node.SetContext(_context);
        return AddDecorator(node, build, name);
    }

    public NodeBuilder<TContext> Selector(Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new SelectorNode(), build);
    }

    public NodeBuilder<TContext> Selector(string name, Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new SelectorNode(), build, name);
    }

    public NodeBuilder<TContext> PrioritySelector(Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new PrioritySelectorNode(), build);
    }

    public NodeBuilder<TContext> PrioritySelector(string name, Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new PrioritySelectorNode(), build, name);
    }

    public NodeBuilder<TContext> Sequence(Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new SequenceNode(), build);
    }

    public NodeBuilder<TContext> Sequence(string name, Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new SequenceNode(), build, name);
    }

    public NodeBuilder<TContext> Parallel(ParallelPolicy policy, Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new ParallelNode(policy), build);
    }

    public NodeBuilder<TContext> Parallel(string name, ParallelPolicy policy, Action<NodeBuilder<TContext>> build)
    {
        return AddComposite(new ParallelNode(policy), build, name);
    }

    public NodeBuilder<TContext> Condition(Func<TContext, bool> condition, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddLeaf(new ConditionNode<TContext>(_context, condition), name);
    }

    public NodeBuilder<TContext> Conditional(Func<TContext, bool> condition, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddDecorator(new ConditionalNode<TContext>(_context, condition), build, name);
    }

    public NodeBuilder<TContext> Abort(Func<TContext, bool> condition, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddDecorator(new AbortNode<TContext>(_context, condition), build, name);
    }

    public NodeBuilder<TContext> Reset(Func<TContext, bool> condition, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddDecorator(new ResetNode<TContext>(_context, condition), build, name);
    }

    public NodeBuilder<TContext> Cooldown(float duration, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return AddDecorator(new CooldownNode(duration), build, name);
    }

    public NodeBuilder<TContext> Delayer(float duration, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return AddDecorator(new DelayerNode(duration), build, name);
    }

    public NodeBuilder<TContext> Repeater(RepeatMode mode, Action<NodeBuilder<TContext>> build, int maxCount = -1, string? name = null)
    {
        return AddDecorator(new RepeaterNode(mode, maxCount), build, name);
    }

    public NodeBuilder<TContext> Inverter(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return AddDecorator(new InverterNode(), build, name);
    }

    public NodeBuilder<TContext> Succeeder(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return AddDecorator(new SucceederNode(), build, name);
    }

    public NodeBuilder<TContext> Failer(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return AddDecorator(new FailerNode(), build, name);
    }

    public NodeBuilder<TContext> SuccessOnce(Action<NodeBuilder<TContext>> build, string? name = null)
    {
        return AddDecorator(new SuccessOnceNode(), build, name);
    }

    internal BehaviourNode GetSingleNode(string parentName)
    {
        return _nodes.Count == 1 ? _nodes[0] : throw new InvalidOperationException($"{parentName} takes exactly one child node, but {_nodes.Count} were added.");
    }

    private NodeBuilder<TContext> AddLeaf(BehaviourNode node, string? name)
    {
        node.Attach(_clock, name);
        _nodes.Add(node);
        return this;
    }

    private NodeBuilder<TContext> AddComposite(BehaviourNode node, Action<NodeBuilder<TContext>> build, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(build);

        node.Attach(_clock, name);
        node.SetChildren([.. BuildChildren(build)._nodes]);
        _nodes.Add(node);
        return this;
    }

    private NodeBuilder<TContext> AddDecorator(BehaviourNode node, Action<NodeBuilder<TContext>> build, string? name)
    {
        ArgumentNullException.ThrowIfNull(build);

        node.Attach(_clock, name);
        node.SetChildren([BuildChildren(build).GetSingleNode(node.Name)]);
        _nodes.Add(node);
        return this;
    }

    private NodeBuilder<TContext> BuildChildren(Action<NodeBuilder<TContext>> build)
    {
        var children = new NodeBuilder<TContext>(_context, _services, _clock);
        build(children);
        return children;
    }
}
