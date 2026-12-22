#if TOOLS
using Godot;

using GodotCollections = Godot.Collections;

namespace GroveGames.BehaviourTree.Godot;

[Tool]
public sealed partial class BehaviourTreeDebuggerPanel : Control
{
    private const string NoTreeText = "Current Tree: None";

    private BehaviourTreeGraph _graph;
    private Label _currentTreeLabel;
    private ulong _currentTreeId;

    public void Initialize()
    {
        Name = "Behaviour Tree Debugger";
        SetAnchorsPreset(LayoutPreset.FullRect);

        _graph = new BehaviourTreeGraph();
        _graph.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_graph);

        _currentTreeLabel = new Label
        {
            Size = new Vector2(100f, 200f),
            Text = NoTreeText,
            Name = "CurrentTreeLabel"
        };
        _currentTreeLabel.SetAnchorsPreset(LayoutPreset.TopLeft);
        _currentTreeLabel.OffsetTop = 75;
        AddChild(_currentTreeLabel);

        var button = new Button
        {
            Size = new Vector2(150f, 50f),
            Text = "Clear",
        };
        button.Pressed += Clear;
        button.SetAnchorsPreset(LayoutPreset.TopLeft);
        button.OffsetTop = 150;
        AddChild(button);
    }

    public bool Receive(string message, GodotCollections.Array data)
    {
        switch (message)
        {
            case "BehaviourTree:Tree":
                _currentTreeId = data[1].AsUInt64();
                _currentTreeLabel.Text = $"Current Tree: {data[0].AsString()}";
                return true;

            case "BehaviourTree:Names":
                _graph.SetNames(data[0].AsGodotDictionary<int, string>());
                return true;

            case "BehaviourTree:Nodes":
                _graph.Initialize(data[0].AsGodotDictionary<int, GodotCollections.Array<int>>());
                return true;

            case "BehaviourTree:Status":
                if (data[1].AsUInt64() == _currentTreeId)
                {
                    _graph.UpdateStatus(data[0].AsGodotDictionary<int, int>());
                }

                return true;

            default:
                return false;
        }
    }

    private void Clear()
    {
        _graph.ClearGraph();
        _currentTreeLabel.Text = NoTreeText;
    }
}
#endif
