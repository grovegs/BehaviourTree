using Godot;

public partial class Main : Node2D
{
    [Export] private PackedScene testScene;

    public override void _Ready()
    {
        AddChild(testScene.Instantiate());
    }
}
