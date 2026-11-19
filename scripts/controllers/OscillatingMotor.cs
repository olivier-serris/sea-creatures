using Godot;

/// <summary>
/// The tentacle's former motor, as a controller for one Tentacle: a PD controller pulls its first free
/// point towards a target angle swinging as a sine, and the bending forces are applied at full strength.
/// Holding Space pauses both, as before.
/// </summary>
public partial class OscillatingMotor : Node
{
    [Export] public Tentacle Tentacle { get; set; }
    [Export] public bool SwingsUpFirst { get; set; } = true;  // swings up or down first
    [Export] public float Period { get; set; } = 2f;          // seconds for a full swing
    [Export] public float AngleDeg { get; set; } = 45f;       // max rotation each side

    private float _kp = 32f;
    private float _kd = 2f * Mathf.Sqrt(32f);
    [Export]
    public float Kp
    {
        get => _kp;
        set
        {
            _kp = value;
            _kd = 2f * Mathf.Sqrt(_kp); // critical damping
        }
    }

    private Vector2 _lastError = Vector2.Zero;
    private double _time = 0;

    public override void _Ready()
    {
        // Run before the tentacle's own _PhysicsProcess so the forces are used in the same frame.
        ProcessPhysicsPriority = int.MinValue;
        _time = SwingsUpFirst ? Period / 2 : 0;
        if (Tentacle == null)
        {
            GD.PushError($"[OscillatingMotor] {Name}: Tentacle must be set");
            SetPhysicsProcess(false);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        bool paused = Input.IsKeyPressed(Key.Space);
        Tentacle.Bending = paused ? 0f : 1f; // held by the tentacle, applied after this force
        if (paused || Tentacle.PointCount < 2)
            return;
        MoveTail(delta);
    }

    private void MoveTail(double delta)
    {
        _time += delta;
        float i = (float)(_time / Period % 1.0);

        // Point 0 is the attach point (the tentacle's position), point 1 the first free point.
        float baseAngle = Tentacle.OutwardDir.Angle();
        Vector2 heading = Vector2.FromAngle(baseAngle + Mathf.DegToRad(AngleDeg) * Mathf.Sin(Mathf.Tau * i));
        Vector2 target = Tentacle.GlobalPosition + heading * Tentacle.SegLength;
        Vector2 error = target - Tentacle.GetPointPosition(1);
        Vector2 errorRate = (error - _lastError) / (float)delta;

        Vector2 force = error * _kp + errorRate * _kd;
        Tentacle.AddForceToPoint(1, force);
        _lastError = error;
    }
}
