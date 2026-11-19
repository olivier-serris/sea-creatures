using Godot;

using GodotGymnasium;

/// <summary>
/// Controls a Dipus with the keyboard, at full force only: each tentacle's motor is +1, -1 or 0.
/// +1 pushes a tentacle away from the body's x axis, -1 towards it. With the default keys and the
/// creature in its start orientation (facing left, Tentacle2 above, Tentacle1 below), each key moves
/// its tentacle's tip the way it points: W/S the upper tentacle, Up/Down the lower one.
/// Bending: full on both tentacles while any of these keys is pressed, none otherwise.
/// Disabled during training.
/// </summary>
public partial class KeyboardController : Node
{
    [Export] public Dipus Agent { get; set; }

    [ExportGroup("Tentacle1 (lower)", "Tentacle1")]
    [Export] public Key Tentacle1Plus { get; set; } = Key.Down;
    [Export] public Key Tentacle1Minus { get; set; } = Key.Up;

    [ExportGroup("Tentacle2 (upper)", "Tentacle2")]
    [Export] public Key Tentacle2Plus { get; set; } = Key.W;
    [Export] public Key Tentacle2Minus { get; set; } = Key.S;

    public override void _Ready()
    {
        // Run before the tentacles' own _PhysicsProcess so the force is used in the same frame.
        ProcessPhysicsPriority = int.MinValue;
        if (GetTree().CurrentScene is GymBridge)
        {
            SetPhysicsProcess(false); // training: actions come from Python
            return;
        }
        if (Agent == null)
        {
            GD.PushError($"[KeyboardController] {Name}: Agent must be set");
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        bool anyKey = Input.IsKeyPressed(Tentacle1Plus) || Input.IsKeyPressed(Tentacle1Minus)
                   || Input.IsKeyPressed(Tentacle2Plus) || Input.IsKeyPressed(Tentacle2Minus);
        float bending = anyKey ? 1f : 0f;
        Agent.ApplyAction([Axis(Tentacle1Minus, Tentacle1Plus), Axis(Tentacle2Minus, Tentacle2Plus), bending, bending]);
    }

    // -1, 0 or +1 (both keys: 0).
    private static float Axis(Key minus, Key plus) =>
        (Input.IsKeyPressed(plus) ? 1f : 0f) - (Input.IsKeyPressed(minus) ? 1f : 0f);
}
