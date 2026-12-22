using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree;

public abstract class BehaviourTree<TContext> : IBehaviourTree
{
    private readonly TreeClock _clock;
    private TContext _context;
    private BehaviourNode<TContext>? _root;
    private BehaviourNode<TContext>? _resumedNode;
    private BehaviourTreeTracer? _tracer;
    private bool _isRunning;
    private bool _isBusy;
    private bool _isStartPending;
    private bool _isStopPending;

    public virtual string Name => GetType().Name;
    public TContext Context => _context;
    public bool IsRunning => _isRunning;
    public INode Root => GetRoot();

    protected BehaviourTree()
    {
        _clock = new TreeClock();
        _context = default!;
        _isRunning = false;
        _isBusy = false;
        _isStartPending = false;
        _isStopPending = false;
    }

    protected abstract void Build(NodeBuilder<TContext> root);

    public void Start()
    {
        GetRoot();
        _isStopPending = _isRunning;
        _isStartPending = true;
        ApplyPendingChange();
    }

    public void Tick(float deltaTime)
    {
        if (_isBusy)
        {
            throw new InvalidOperationException($"{Name} cannot be ticked from inside one of its own nodes.");
        }

        if (!_isRunning)
        {
            return;
        }

        _isBusy = true;

        try
        {
            _clock.Advance(deltaTime);
            RunRoot(deltaTime);
            _isBusy = false;
        }
        finally
        {
            if (_isBusy)
            {
                InterruptFailedRun();
            }
        }

        if (_isStopPending)
        {
            ApplyPendingChange();
        }
    }

    public void Stop()
    {
        _isStopPending = true;
        _isStartPending = false;
        ApplyPendingChange();
    }

    internal void Initialize(TContext context, IServiceProvider? services, BehaviourTreeTracer? tracer)
    {
        _context = context;
        _tracer = tracer;
        var builder = new NodeBuilder<TContext>(context, services, _clock);
        Build(builder);
        _root = builder.GetSingleNode(Name);
    }

    private BehaviourNode<TContext> GetRoot()
    {
        return _root ?? throw new InvalidOperationException($"{GetType().Name} has no nodes yet. Create trees with {nameof(IBehaviourTreeFactory)}.{nameof(IBehaviourTreeFactory.Create)}.");
    }

    private void ApplyPendingChange()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;

        try
        {
            while (_isStopPending || _isStartPending)
            {
                if (_isStopPending)
                {
                    _isStopPending = false;
                    Halt();
                    continue;
                }

                _isStartPending = false;
                Begin();
            }
        }
        finally
        {
            _isBusy = false;

            if (_isStopPending || _isStartPending)
            {
                ApplyPendingChange();
            }
        }
    }

    private void RunRoot(float deltaTime)
    {
        if (_root!.IsRunning)
        {
            _resumedNode ??= _root.GetResumedNode();
            var state = _resumedNode.TickResumed(_context, deltaTime);

            if (state != NodeState.Running)
            {
                _resumedNode = null;
                _root.CompleteResumed(state, _context, deltaTime);
            }

            return;
        }

        _root.Run(_context, deltaTime);
    }

    private void InterruptFailedRun()
    {
        _resumedNode = null;

        try
        {
            _root!.Interrupt(_context);
        }
        finally
        {
            _isBusy = false;

            if (_isStopPending)
            {
                ApplyPendingChange();
            }
        }
    }

    private void Begin()
    {
        _clock.Restart();
        _root!.ResetBranch();
        _isRunning = true;
        _tracer?.Add(this);
    }

    private void Halt()
    {
        if (!_isRunning)
        {
            return;
        }

        _isRunning = false;
        _resumedNode = null;
        _tracer?.Remove(this);
        _root!.Interrupt(_context);
    }
}
