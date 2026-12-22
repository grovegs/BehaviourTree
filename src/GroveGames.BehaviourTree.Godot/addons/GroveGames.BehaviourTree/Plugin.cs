#if TOOLS
using Godot;

namespace GroveGames.BehaviourTree.Godot;

[Tool]
public partial class Plugin : EditorPlugin
{
    private BehaviourTreeDebuggerPlugin _window;

    public override void _EnterTree()
    {
        _window = new BehaviourTreeDebuggerPlugin();
        AddDebuggerPlugin(_window);
    }

    public override void _ExitTree()
    {
        RemoveDebuggerPlugin(_window);
    }
}
#endif
