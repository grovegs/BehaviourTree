using System.Collections.Concurrent;
using System.Reflection;

namespace GroveGames.BehaviourTree.Nodes;

public abstract class BehaviourNode<TContext> : BehaviourNode
{
    private static readonly ConcurrentDictionary<Type, NodeHooks> s_hooks = new();

    private TContext _context;

    protected BehaviourNode()
    {
        _context = default!;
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

    protected virtual void Reset(TContext context)
    {
    }

    internal void SetContext(TContext context)
    {
        _context = context;
    }

    internal sealed override void InvokeEnter()
    {
        Enter(_context);
    }

    internal sealed override NodeState InvokeTick(float deltaTime)
    {
        return Tick(_context, deltaTime);
    }

    internal sealed override void InvokeAbort()
    {
        Abort(_context);
    }

    internal sealed override void InvokeExit()
    {
        Exit(_context);
    }

    internal sealed override void InvokeReset()
    {
        Reset(_context);
    }

    internal sealed override NodeHooks GetHooks()
    {
        var type = GetType();

        if (s_hooks.TryGetValue(type, out var hooks))
        {
            return hooks;
        }

        hooks |= IsOverridden(((Action<TContext>)Enter).Method) ? NodeHooks.Enter : NodeHooks.None;
        hooks |= IsOverridden(((Action<TContext>)Abort).Method) ? NodeHooks.Abort : NodeHooks.None;
        hooks |= IsOverridden(((Action<TContext>)Exit).Method) ? NodeHooks.Exit : NodeHooks.None;
        hooks |= IsOverridden(((Action<TContext>)Reset).Method) ? NodeHooks.Reset : NodeHooks.None;
        s_hooks[type] = hooks;
        return hooks;
    }

    private static bool IsOverridden(MethodInfo method)
    {
        return method.DeclaringType != typeof(BehaviourNode<TContext>);
    }
}
