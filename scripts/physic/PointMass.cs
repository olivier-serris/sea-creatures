using Godot;

public class PointMass
{
    // Constraints (sticks, angle limits, collisions) move points directly.
    public Vector2 Position { get; set; }

    // Read-only from outside: sticks need to read them.
    public bool Pinned => _pinned;
    public float Mass => _mass;
    public float Decay => _decay;
    public Vector2 LastPosition => _lastPosition;

    private readonly bool _pinned;
    private readonly float _mass;
    private readonly float _decay;
    private Vector2 _lastPosition;
    private Vector2 _acceleration = Vector2.Zero; // accumulated by AddForce, cleared after Update


    public PointMass(Vector2 position, bool pinned = false, float mass = 1f, float decay = 0f)
    {
        Position = position;
        _lastPosition = position;
        _pinned = pinned;
        _mass = mass;
        _decay = decay;
    }

    public void AddForce(Vector2 force)
    {
        _acceleration += force / _mass;
    }

    // Move the point.
    public void Teleport(Vector2 position)
    {
        Position = position;
        _lastPosition = position;
    }

    public void Update(float delta)
    {
        if (_pinned)
        {
            _lastPosition = Position;
            _acceleration = Vector2.Zero;
            return;
        }
        Vector2 displacement = Position - _lastPosition;
        _lastPosition = Position;
        Position += displacement * Mathf.Exp(-_decay * delta) + _acceleration * delta * delta;
        _acceleration = Vector2.Zero;
    }
}
