using Godot;

/// <summary>
/// Left click sets the Dipus's goal; draws it (green when reached).
/// </summary>
public partial class ClickToSetGoal : Node2D
{
    [Export] public Dipus Agent { get; set; }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Agent != null && e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
            Agent.Goal = GetGlobalMousePosition();
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (Agent == null || !Agent.IsNodeReady())
            return;
        var color = Agent.IsGoalReached ? new Color(0.2f, 0.8f, 0.3f) : new Color(0.9f, 0.9f, 0.9f);
        DrawCircle(ToLocal(Agent.Goal), Agent.GoalRadius, color, false);
    }
}
