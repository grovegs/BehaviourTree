using System.Runtime.CompilerServices;

namespace GroveGames.BehaviourTree.Nodes;

public abstract class BehaviourNode : INode
{
    private const string TypeNameSuffix = "Node";

    private BehaviourNode[] _children;
    private BehaviourNode? _parent;
    private TreeClock? _clock;
    private string _name;
    private NodeState _state;
    private int _run;
    private int _parentRun;
    private NodeHooks _hooks;
    private NodeHooks _branchHooks;
    private bool _mayHaveRunningChild;
    private bool _isPlainLeaf;
    private bool _hasOnlyConditions;

    public string Name => _name;
    public NodeState State => IsInCurrentRun() ? _state : NodeState.None;
    public int ChildCount => _children.Length;
    internal BehaviourNode[] Children => _children;
    internal int RunNumber => _run;
    internal bool HasOnlyConditions => _hasOnlyConditions;
    internal virtual bool IsCondition => false;
    internal bool HasParent => _parent is not null;
    internal bool IsRunning => _state == NodeState.Running;
    protected double Time => _clock!.Time;

    private protected BehaviourNode()
    {
        _children = [];
        _name = string.Empty;
        _state = NodeState.None;
        _run = 0;
        _parentRun = 0;
        _hooks = NodeHooks.None;
        _branchHooks = NodeHooks.None;
        _mayHaveRunningChild = false;
        _isPlainLeaf = false;
        _hasOnlyConditions = false;
    }

    public INode GetChild(int index)
    {
        return _children[index];
    }

    internal virtual void InvokeEnter()
    {
    }

    internal abstract NodeState InvokeTick(float deltaTime);

    internal virtual void InvokeAbort()
    {
    }

    internal virtual void InvokeExit()
    {
    }

    internal virtual void InvokeReset()
    {
    }

    internal virtual NodeHooks GetHooks()
    {
        return NodeHooks.None;
    }

    internal void Attach(TreeClock clock, string? name)
    {
        if (_clock is not null)
        {
            throw new InvalidOperationException($"{GetType().Name} is already part of a tree. Create a new node for each place in a tree.");
        }

        _clock = clock;
        _name = name ?? GetDefaultName(GetType());
        _hooks = GetHooks();
        _branchHooks = _hooks;
        _isPlainLeaf = _children.Length == 0 && (_hooks & ~NodeHooks.Reset) == NodeHooks.None;
    }

    internal void SetChildren(BehaviourNode[] children)
    {
        foreach (var child in children)
        {
            ArgumentNullException.ThrowIfNull(child);
            child.SetParent(this);
        }

        _children = children;
        _isPlainLeaf &= children.Length == 0;
        _hasOnlyConditions = children.Length > 0;

        for (var i = 0; i < children.Length; i++)
        {
            _branchHooks |= children[i]._branchHooks;
            _hasOnlyConditions &= children[i].IsCondition;
        }
    }

    internal bool IsChildRunning(int index)
    {
        return index < _children.Length && _children[index]._state == NodeState.Running;
    }

    internal NodeState GetStateOfChild(int index)
    {
        var child = _children[index];
        return child._parentRun == _run ? child._state : NodeState.None;
    }

    internal BehaviourNode GetChildNode(int index)
    {
        return _children[index];
    }

    internal NodeState Run(float deltaTime)
    {
        if (_state != NodeState.Running)
        {
            Begin();
        }

        return Continue(deltaTime);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Begin()
    {
        _state = NodeState.Running;
        _run++;

        if ((_hooks & NodeHooks.Enter) != NodeHooks.None)
        {
            InvokeEnter();
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private NodeState Continue(float deltaTime)
    {
        return Complete(InvokeTick(deltaTime));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal NodeState Complete(NodeState state)
    {
        if (state != NodeState.Running)
        {
            if (state == NodeState.None)
            {
                ThrowNoResult();
            }

            _state = state;

            if (_mayHaveRunningChild || (_hooks & NodeHooks.Exit) != NodeHooks.None)
            {
                Finish();
            }
        }

        return state;
    }

    internal NodeState RunChild(int index, float deltaTime)
    {
        _mayHaveRunningChild = true;
        return RunActiveChild(_children[index], deltaTime);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal NodeState RunActiveChild(BehaviourNode child, float deltaTime)
    {
        if (child._isPlainLeaf)
        {
            child._parentRun = _run;
            child._state = NodeState.Running;
            var state = child.InvokeTick(deltaTime);

            if (state == NodeState.None)
            {
                child.ThrowNoResult();
            }

            child._state = state;
            return state;
        }

        if (child._state != NodeState.Running)
        {
            child._parentRun = _run;
            child.Begin();
        }

        return child.Continue(deltaTime);
    }

    internal NodeState RunOnlyChild(int index, float deltaTime)
    {
        var state = RunChild(index, deltaTime);

        if (state != NodeState.Running)
        {
            _mayHaveRunningChild = false;
        }

        return state;
    }

    internal virtual StartCheck CheckStart()
    {
        return StartCheck.Unknown;
    }

    internal StartCheck CheckAnyStart()
    {
        var result = StartCheck.Blocked;

        for (var i = 0; i < ChildCount; i++)
        {
            var check = GetChildNode(i).CheckStart();

            if (check == StartCheck.Ready)
            {
                return StartCheck.Ready;
            }

            if (check == StartCheck.Unknown)
            {
                result = StartCheck.Unknown;
            }
        }

        return result;
    }

    internal virtual BehaviourNode GetResumedNode()
    {
        return this;
    }

    internal virtual NodeState CompleteResumed(NodeState state, float deltaTime)
    {
        return Complete(state);
    }

    internal void Interrupt()
    {
        if (_state != NodeState.Running)
        {
            return;
        }

        if ((_branchHooks & (NodeHooks.Abort | NodeHooks.Exit)) == NodeHooks.None)
        {
            ClearRunningStates();
            return;
        }

        _state = NodeState.None;
        _mayHaveRunningChild = false;

        if (_children.Length == 0)
        {
            AbortAndExit();
            return;
        }

        try
        {
            InterruptChildren(0);
        }
        catch
        {
            AbortAndExit();
            throw;
        }

        AbortAndExit();
    }

    internal void ResetBranch()
    {
        _state = NodeState.None;
        _run++;

        if ((_branchHooks & NodeHooks.Reset) == NodeHooks.None)
        {
            return;
        }

        if ((_hooks & NodeHooks.Reset) != NodeHooks.None)
        {
            InvokeReset();
        }

        for (var i = 0; i < _children.Length; i++)
        {
            _children[i].ResetBranch();
        }
    }

    internal void ResetChildBranch(int index)
    {
        try
        {
            _children[index].Interrupt();
        }
        finally
        {
            _children[index].ResetBranch();
        }
    }

    private void SetParent(BehaviourNode parent)
    {
        if (_clock is null)
        {
            throw new InvalidOperationException($"{GetType().Name} under {parent._name} is not part of the tree yet. Pass it to the builder's Add first.");
        }

        if (_clock != parent._clock)
        {
            throw new InvalidOperationException($"{_name} under {parent._name} belongs to another tree. Create a new node for each place in a tree.");
        }

        if (parent == this)
        {
            throw new InvalidOperationException($"{_name} cannot be its own child.");
        }

        if (_parent is not null)
        {
            throw new InvalidOperationException($"{_name} is under both {_parent._name} and {parent._name}. Create a new node for each place in a tree.");
        }

        _parent = parent;
    }

    private void ClearRunningStates()
    {
        _state = NodeState.None;
        _mayHaveRunningChild = false;
        var children = _children;

        for (var i = 0; i < children.Length; i++)
        {
            if (children[i]._state == NodeState.Running)
            {
                children[i].ClearRunningStates();
            }
        }
    }

    private bool IsInCurrentRun()
    {
        return _parent is null || (_parentRun == _parent._run && _parent.IsInCurrentRun());
    }

    private void Finish()
    {
        if (_mayHaveRunningChild)
        {
            _mayHaveRunningChild = false;
            InterruptChildrenAndExit();
            return;
        }

        InvokeExit();
    }

    private void ThrowNoResult()
    {
        throw new InvalidOperationException($"{_name} returned {nameof(NodeState)}.{nameof(NodeState.None)} from Tick. Return {nameof(NodeState.Running)}, {nameof(NodeState.Success)} or {nameof(NodeState.Failure)}.");
    }

    private void AbortAndExit()
    {
        if ((_hooks & NodeHooks.Abort) == NodeHooks.None)
        {
            if ((_hooks & NodeHooks.Exit) != NodeHooks.None)
            {
                InvokeExit();
            }

            return;
        }

        try
        {
            InvokeAbort();
        }
        catch
        {
            InvokeExit();
            throw;
        }

        InvokeExit();
    }

    private void InterruptChildrenAndExit()
    {
        try
        {
            InterruptChildren(0);
        }
        catch
        {
            InvokeExit();
            throw;
        }

        InvokeExit();
    }

    private void InterruptChildren(int startIndex)
    {
        var index = startIndex;

        try
        {
            for (; index < _children.Length; index++)
            {
                var child = _children[index];

                if (child._state == NodeState.Running)
                {
                    child.Interrupt();
                }
            }
        }
        finally
        {
            if (index < _children.Length)
            {
                InterruptChildren(index + 1);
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
