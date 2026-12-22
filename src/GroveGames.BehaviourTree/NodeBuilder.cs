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

    public BehaviourNode Add(BehaviourNode<TContext> node, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (node is Composite<TContext> or Decorator<TContext>)
        {
            throw new ArgumentException($"{node.GetType().Name} takes child nodes. Pass them after the node.", nameof(node));
        }

        node.SetContext(_context);
        return AddNode(node, name);
    }

    public BehaviourNode Add(Composite<TContext> node, params BehaviourNode[] children)
    {
        CheckComposite(node, children);
        node.SetContext(_context);
        return AddComposite(node, children);
    }

    public BehaviourNode Add(Composite<TContext> node, string? name, params BehaviourNode[] children)
    {
        CheckComposite(node, children);
        node.SetContext(_context);
        return AddComposite(node, children, name);
    }

    public BehaviourNode Add(Decorator<TContext> node, BehaviourNode child, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(node);

        node.SetContext(_context);
        return AddDecorator(node, child, name);
    }

    public BehaviourNode Selector(params BehaviourNode[] children)
    {
        return AddComposite(new SelectorNode(), children);
    }

    public BehaviourNode Selector(string name, params BehaviourNode[] children)
    {
        return AddComposite(new SelectorNode(), children, name);
    }

    public BehaviourNode PrioritySelector(params BehaviourNode[] children)
    {
        return AddComposite(new PrioritySelectorNode(), children);
    }

    public BehaviourNode PrioritySelector(string name, params BehaviourNode[] children)
    {
        return AddComposite(new PrioritySelectorNode(), children, name);
    }

    public BehaviourNode Sequence(params BehaviourNode[] children)
    {
        return AddComposite(new SequenceNode(), children);
    }

    public BehaviourNode Sequence(string name, params BehaviourNode[] children)
    {
        return AddComposite(new SequenceNode(), children, name);
    }

    public BehaviourNode Parallel(ParallelPolicy policy, params BehaviourNode[] children)
    {
        return AddComposite(new ParallelNode(policy), children);
    }

    public BehaviourNode Parallel(string name, ParallelPolicy policy, params BehaviourNode[] children)
    {
        return AddComposite(new ParallelNode(policy), children, name);
    }

    public BehaviourNode Condition(Func<TContext, bool> condition, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddNode(new ConditionNode<TContext>(_context, condition), name);
    }

    public BehaviourNode While(Func<TContext, bool> condition, BehaviourNode child, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddDecorator(new WhileNode<TContext>(_context, condition), child, name);
    }

    public BehaviourNode Until(Func<TContext, bool> condition, BehaviourNode child, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddDecorator(new UntilNode<TContext>(_context, condition), child, name);
    }

    public BehaviourNode ResetWhen(Func<TContext, bool> condition, BehaviourNode child, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        return AddDecorator(new ResetWhenNode<TContext>(_context, condition), child, name);
    }

    public BehaviourNode Cooldown(float duration, BehaviourNode child, string? name = null)
    {
        return AddDecorator(new CooldownNode(duration), child, name);
    }

    public BehaviourNode Delay(float duration, BehaviourNode child, string? name = null)
    {
        return AddDecorator(new DelayNode(duration), child, name);
    }

    public BehaviourNode Repeat(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new RepeatNode(RepeatMode.Infinite), child, name);
    }

    public BehaviourNode Repeat(int count, BehaviourNode child, string? name = null)
    {
        return AddDecorator(new RepeatNode(count), child, name);
    }

    public BehaviourNode RepeatUntilSuccess(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new RepeatNode(RepeatMode.UntilSuccess), child, name);
    }

    public BehaviourNode RepeatUntilFailure(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new RepeatNode(RepeatMode.UntilFailure), child, name);
    }

    public BehaviourNode Invert(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new InvertNode(), child, name);
    }

    public BehaviourNode AlwaysSucceed(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new AlwaysSucceedNode(), child, name);
    }

    public BehaviourNode AlwaysFail(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new AlwaysFailNode(), child, name);
    }

    public BehaviourNode SuccessOnce(BehaviourNode child, string? name = null)
    {
        return AddDecorator(new SuccessOnceNode(), child, name);
    }

    internal BehaviourNode CheckRoot(BehaviourNode? root, string treeName)
    {
        if (root is null || !_nodes.Contains(root))
        {
            throw new InvalidOperationException($"{treeName} must return a node of its own {nameof(NodeBuilder<TContext>)} from Build.");
        }

        foreach (var node in _nodes)
        {
            if (node != root && !node.HasParent)
            {
                throw new InvalidOperationException($"{node.Name} was added in {treeName}, but it is not under the node that Build returns.");
            }
        }

        return root;
    }

    private static void CheckComposite(Composite<TContext> node, BehaviourNode[] children)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(children);

        if (children.Length == 0)
        {
            throw new ArgumentException($"{node.GetType().Name} takes child nodes. Pass them after the node.", nameof(children));
        }
    }

    private BehaviourNode AddComposite(BehaviourNode node, BehaviourNode[] children, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(children);

        AddNode(node, name);
        node.SetChildren([.. children]);
        return node;
    }

    private BehaviourNode AddDecorator(BehaviourNode node, BehaviourNode child, string? name)
    {
        ArgumentNullException.ThrowIfNull(child);

        AddNode(node, name);
        node.SetChildren([child]);
        return node;
    }

    private BehaviourNode AddNode(BehaviourNode node, string? name)
    {
        node.Attach(_clock, name);
        _nodes.Add(node);
        return node;
    }
}
