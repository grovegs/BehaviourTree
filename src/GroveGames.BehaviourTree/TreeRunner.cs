using GroveGames.BehaviourTree.Nodes;

namespace GroveGames.BehaviourTree;

internal sealed class TreeRunner
{
    private readonly IBehaviourTree _tree;
    private readonly BehaviourNode _root;
    private readonly TreeClock _clock;
    private readonly BehaviourTreeTracer? _tracer;
    private BehaviourNode? _resumedNode;
    private bool _isRunning;
    private bool _isBusy;
    private bool _isStartPending;
    private bool _isStopPending;

    public BehaviourNode Root => _root;
    public bool IsRunning => _isRunning;

    public TreeRunner(IBehaviourTree tree, BehaviourNode root, TreeClock clock, BehaviourTreeTracer? tracer)
    {
        _tree = tree;
        _root = root;
        _clock = clock;
        _tracer = tracer;
        _isRunning = false;
        _isBusy = false;
        _isStartPending = false;
        _isStopPending = false;
    }

    public void Start()
    {
        _isStopPending = _isRunning;
        _isStartPending = true;
        ApplyPendingChange();
    }

    public void Tick(float deltaTime)
    {
        if (_isBusy)
        {
            throw new InvalidOperationException($"{_tree.Name} cannot be ticked from inside one of its own nodes.");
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
        }
        catch
        {
            InterruptFailedRun();
            throw;
        }

        _isBusy = false;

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
        if (_root.IsRunning)
        {
            _resumedNode ??= _root.GetResumedNode();
            var state = _resumedNode.InvokeTick(deltaTime);

            if (state != NodeState.Running)
            {
                _resumedNode = null;
                _root.CompleteResumed(state, deltaTime);
            }

            return;
        }

        _root.Run(deltaTime);
    }

    private void InterruptFailedRun()
    {
        _resumedNode = null;

        try
        {
            _root.Interrupt();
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
        _root.ResetBranch();
        _isRunning = true;
        _tracer?.Add(_tree);
    }

    private void Halt()
    {
        if (!_isRunning)
        {
            return;
        }

        _isRunning = false;
        _resumedNode = null;
        _tracer?.Remove(_tree);
        _root.Interrupt();
    }
}
