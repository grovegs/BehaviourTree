namespace GroveGames.BehaviourTree.Nodes;

public abstract class BehaviourNode<TContext> : INode
{
    private const string TypeNameSuffix = "Node";

    private BehaviourNode<TContext>[] _children;
    private TreeClock? _clock;
    private string _name;
    private NodeState _state;

    public string Name => _name;
    public NodeState State => _state;
    public int ChildCount => _children.Length;
    protected double Time => _clock!.Time;

    protected BehaviourNode()
    {
        _children = [];
        _name = string.Empty;
        _state = NodeState.None;
    }

    public INode GetChild(int index)
    {
        return _children[index];
    }

    protected virtual void Enter(TContext context)
    {
    }

    protected abstract NodeState Tick(TContext context, float deltaTime);

    protected virtual void Abort(TContext context)
    {
    }

    protected virtual void Exit(TContext context)
    {
    }

    protected virtual void Reset()
    {
    }

    internal void Attach(TreeClock clock, string? name)
    {
        if (_clock is not null)
        {
            throw new InvalidOperationException($"{GetType().Name} is already part of a tree. Create a new node for each place in a tree.");
        }

        _clock = clock;
        _name = name ?? GetDefaultName(GetType());
    }

    internal void SetChildren(BehaviourNode<TContext>[] children)
    {
        _children = children;
    }

    internal BehaviourNode<TContext> GetChildNode(int index)
    {
        return _children[index];
    }

    internal NodeState Run(TContext context, float deltaTime)
    {
        if (_state != NodeState.Running)
        {
            ClearChildStates();
            _state = NodeState.Running;
            Enter(context);
        }

        var state = Tick(context, deltaTime);

        if (state == NodeState.Running)
        {
            return state;
        }

        if (state == NodeState.None)
        {
            ThrowNoResult();
        }

        _state = state;

        if (IsAnyChildRunning())
        {
            InterruptChildrenAndExit(context);
            return state;
        }

        Exit(context);
        return state;
    }

    internal void Interrupt(TContext context)
    {
        if (_state != NodeState.Running)
        {
            return;
        }

        _state = NodeState.None;

        try
        {
            if (IsAnyChildRunning())
            {
                InterruptChildren(context, 0);
            }
        }
        finally
        {
            AbortAndExit(context);
        }
    }

    internal void ResetBranch()
    {
        _state = NodeState.None;
        Reset();

        for (var i = 0; i < _children.Length; i++)
        {
            _children[i].ResetBranch();
        }
    }

    private void ThrowNoResult()
    {
        throw new InvalidOperationException($"{_name} returned {nameof(NodeState)}.{nameof(NodeState.None)} from {nameof(Tick)}. Return {nameof(NodeState.Running)}, {nameof(NodeState.Success)} or {nameof(NodeState.Failure)}.");
    }

    private void ClearChildStates()
    {
        var children = _children;

        for (var i = 0; i < children.Length; i++)
        {
            children[i]._state = NodeState.None;
        }
    }

    private bool IsAnyChildRunning()
    {
        var children = _children;

        for (var i = 0; i < children.Length; i++)
        {
            if (children[i]._state == NodeState.Running)
            {
                return true;
            }
        }

        return false;
    }

    private void AbortAndExit(TContext context)
    {
        try
        {
            Abort(context);
        }
        finally
        {
            Exit(context);
        }
    }

    private void InterruptChildrenAndExit(TContext context)
    {
        try
        {
            InterruptChildren(context, 0);
        }
        finally
        {
            Exit(context);
        }
    }

    private void InterruptChildren(TContext context, int startIndex)
    {
        var index = startIndex;

        try
        {
            for (; index < _children.Length; index++)
            {
                _children[index].Interrupt(context);
            }
        }
        finally
        {
            if (index < _children.Length)
            {
                InterruptChildren(context, index + 1);
            }
        }
    }

    private static string GetDefaultName(Type type)
    {
        var name = type.Name;
        var arityIndex = name.IndexOf('`');

        if (arityIndex >= 0)
        {
            name = name[..arityIndex];
        }

        return name.Length > TypeNameSuffix.Length && name.EndsWith(TypeNameSuffix, StringComparison.Ordinal) ? name[..^TypeNameSuffix.Length] : name;
    }
}
