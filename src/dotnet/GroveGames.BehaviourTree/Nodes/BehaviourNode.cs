using System.Collections.Concurrent;
using System.Reflection;

namespace GroveGames.BehaviourTree.Nodes;

public abstract class BehaviourNode<TContext> : INode
{
    private const string TypeNameSuffix = "Node";

    private static readonly ConcurrentDictionary<Type, NodeHooks> s_hooks = new();

    private BehaviourNode<TContext>[] _children;
    private BehaviourNode<TContext>? _parent;
    private TreeClock? _clock;
    private string _name;
    private NodeState _state;
    private int _run;
    private int _parentRun;
    private NodeHooks _hooks;
    private NodeHooks _branchHooks;
    private bool _mayHaveRunningChild;
    private bool _isPlainLeaf;

    public string Name => _name;
    public NodeState State => IsInCurrentRun() ? _state : NodeState.None;
    public int ChildCount => _children.Length;
    internal int RunNumber => _run;
    internal bool IsRunning => _state == NodeState.Running;
    protected double Time => _clock!.Time;

    protected BehaviourNode()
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
        _hooks = GetHooks();
        _branchHooks = _hooks;
        _isPlainLeaf = _children.Length == 0 && (_hooks & ~NodeHooks.Reset) == NodeHooks.None;
    }

    internal void SetChildren(BehaviourNode<TContext>[] children)
    {
        _children = children;
        _isPlainLeaf &= children.Length == 0;

        for (var i = 0; i < children.Length; i++)
        {
            children[i]._parent = this;
            _branchHooks |= children[i]._branchHooks;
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

    internal BehaviourNode<TContext> GetChildNode(int index)
    {
        return _children[index];
    }

    internal NodeState Run(TContext context, float deltaTime)
    {
        if (_state != NodeState.Running)
        {
            Begin(context);
        }

        return Continue(context, deltaTime);
    }

    private void Begin(TContext context)
    {
        _state = NodeState.Running;
        _run++;

        if ((_hooks & NodeHooks.Enter) != NodeHooks.None)
        {
            Enter(context);
        }
    }

    private NodeState Continue(TContext context, float deltaTime)
    {
        return Complete(Tick(context, deltaTime), context);
    }

    internal NodeState Complete(NodeState state, TContext context)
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
                Finish(context);
            }
        }

        return state;
    }

    internal NodeState RunChild(int index, TContext context, float deltaTime)
    {
        _mayHaveRunningChild = true;
        return RunActiveChild(index, context, deltaTime);
    }

    internal NodeState RunActiveChild(int index, TContext context, float deltaTime)
    {
        var child = _children[index];

        if (child._isPlainLeaf)
        {
            var state = child.Tick(context, deltaTime);

            if (state == NodeState.None)
            {
                child.ThrowNoResult();
            }

            child._parentRun = _run;
            child._state = state;
            return state;
        }

        if (child._state != NodeState.Running)
        {
            child._parentRun = _run;
            child.Begin(context);
        }

        return child.Continue(context, deltaTime);
    }

    internal NodeState RunOnlyChild(int index, TContext context, float deltaTime)
    {
        var state = RunChild(index, context, deltaTime);

        if (state != NodeState.Running)
        {
            _mayHaveRunningChild = false;
        }

        return state;
    }

    internal virtual StartCheck CheckStart(TContext context)
    {
        return StartCheck.Unknown;
    }

    internal virtual BehaviourNode<TContext> GetResumedNode()
    {
        return this;
    }

    internal NodeState TickResumed(TContext context, float deltaTime)
    {
        return Tick(context, deltaTime);
    }

    internal virtual NodeState CompleteResumed(NodeState state, TContext context, float deltaTime)
    {
        return Complete(state, context);
    }

    internal void Interrupt(TContext context)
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
            AbortAndExit(context);
            return;
        }

        try
        {
            InterruptChildren(context, 0);
        }
        finally
        {
            AbortAndExit(context);
        }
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
            Reset();
        }

        for (var i = 0; i < _children.Length; i++)
        {
            _children[i].ResetBranch();
        }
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

    private void Finish(TContext context)
    {
        if (_mayHaveRunningChild)
        {
            _mayHaveRunningChild = false;
            InterruptChildrenAndExit(context);
            return;
        }

        Exit(context);
    }

    private NodeHooks GetHooks()
    {
        var type = GetType();

        if (s_hooks.TryGetValue(type, out var hooks))
        {
            return hooks;
        }

        hooks |= IsOverridden(((Action<TContext>)Enter).Method) ? NodeHooks.Enter : NodeHooks.None;
        hooks |= IsOverridden(((Action<TContext>)Abort).Method) ? NodeHooks.Abort : NodeHooks.None;
        hooks |= IsOverridden(((Action<TContext>)Exit).Method) ? NodeHooks.Exit : NodeHooks.None;
        hooks |= IsOverridden(((Action)Reset).Method) ? NodeHooks.Reset : NodeHooks.None;
        s_hooks[type] = hooks;
        return hooks;
    }

    private static bool IsOverridden(MethodInfo method)
    {
        return method.DeclaringType != typeof(BehaviourNode<TContext>);
    }

    private void ThrowNoResult()
    {
        throw new InvalidOperationException($"{_name} returned {nameof(NodeState)}.{nameof(NodeState.None)} from {nameof(Tick)}. Return {nameof(NodeState.Running)}, {nameof(NodeState.Success)} or {nameof(NodeState.Failure)}.");
    }

    private void AbortAndExit(TContext context)
    {
        if ((_hooks & NodeHooks.Abort) == NodeHooks.None)
        {
            if ((_hooks & NodeHooks.Exit) != NodeHooks.None)
            {
                Exit(context);
            }

            return;
        }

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
                var child = _children[index];

                if (child._state == NodeState.Running)
                {
                    child.Interrupt(context);
                }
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
