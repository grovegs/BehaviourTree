#if TOOLS
using Godot;

using GodotCollections = Godot.Collections;

namespace GroveGames.BehaviourTree.Godot;

[Tool]
public sealed partial class BehaviourTreeDebuggerPlugin : EditorDebuggerPlugin
{
    private GodotCollections.Dictionary<int, BehaviourTreeDebuggerPanel> _panels;

    public BehaviourTreeDebuggerPlugin()
    {
        _panels = [];
    }

    public override bool _HasCapture(string capture)
    {
        return capture == "BehaviourTree";
    }

    public override bool _Capture(string message, GodotCollections.Array data, int sessionId)
    {
        return _panels.TryGetValue(sessionId, out var panel) && panel.Receive(message, data);
    }

    public override void _SetupSession(int sessionId)
    {
        var panel = new BehaviourTreeDebuggerPanel();
        panel.Initialize();
        _panels[sessionId] = panel;
        GetSession(sessionId).AddSessionTab(panel);
    }
}
#endif
