using Godot;

using GroveGames.BehaviourTree.Nodes;

using GodotCollections = Godot.Collections;

namespace GroveGames.BehaviourTree.Godot;

public sealed partial class BehaviourTreeDebugger : Node
{
    private const double StatusInterval = 0.1d;

    private readonly GodotCollections.Dictionary<int, int> _states;
    private IBehaviourTree _tree;
    private double _elapsedTime;
    private bool _isShown;

    [Export]
    private bool IsShown
    {
        get => _isShown;
        set
        {
            _isShown = value;

            if (value)
            {
                Show();
            }
        }
    }

    public BehaviourTreeDebugger()
    {
        _states = [];
        _elapsedTime = 0d;
        _isShown = false;
    }

    public void SetTree(IBehaviourTree tree)
    {
        if (tree == null)
        {
            GD.PushError("The behaviour tree to debug cannot be null.");
            return;
        }

        _tree = tree;
        _states.Clear();
        _isShown = true;
        Show();
    }

    public override void _Process(double delta)
    {
        if (!_isShown || _tree == null || !EngineDebugger.IsActive())
        {
            return;
        }

        _elapsedTime += delta;

        if (_elapsedTime < StatusInterval)
        {
            return;
        }

        _elapsedTime = 0d;
        SendStates();
    }

    private void Show()
    {
        if (_tree == null || !EngineDebugger.IsActive())
        {
            return;
        }

        var names = new GodotCollections.Dictionary<int, string>();
        var children = new GodotCollections.Dictionary<int, GodotCollections.Array<int>>();
        var nextId = 0;
        AddNode(_tree.Root, names, children, ref nextId);
        EngineDebugger.SendMessage("BehaviourTree:Tree", [_tree.Name, GetInstanceId()]);
        EngineDebugger.SendMessage("BehaviourTree:Names", [names]);
        EngineDebugger.SendMessage("BehaviourTree:Nodes", [children]);
        SendStates();
    }

    private void SendStates()
    {
        var nextId = 0;
        AddState(_tree.Root, true, ref nextId);
        EngineDebugger.SendMessage("BehaviourTree:Status", [_states, GetInstanceId()]);
    }

    private static int AddNode(INode node, GodotCollections.Dictionary<int, string> names, GodotCollections.Dictionary<int, GodotCollections.Array<int>> children, ref int nextId)
    {
        var id = nextId++;
        var childIds = new GodotCollections.Array<int>();
        names[id] = node.Name;
        children[id] = childIds;

        for (var i = 0; i < node.ChildCount; i++)
        {
            childIds.Add(AddNode(node.GetChild(i), names, children, ref nextId));
        }

        return id;
    }

    private void AddState(INode node, bool isReached, ref int nextId)
    {
        var state = isReached ? node.State : NodeState.None;
        _states[nextId++] = (int)state;

        for (var i = 0; i < node.ChildCount; i++)
        {
            AddState(node.GetChild(i), state != NodeState.None, ref nextId);
        }
    }
}
