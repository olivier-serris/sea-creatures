using Godot;
using System;

[Tool, GlobalClass]
public partial class Tentacle : Node2D
{

    [ExportGroup("Body")]
    [Export]
    private RigidBody2D _body;
    [ExportGroup("Tentacle")]
    private int _nSegments = 6;
    [Export]
    public int NSegments
    {
        get => _nSegments;
        set
        {
            _nSegments = value;
            Rebuild();
        }
    }
    [Export]
    private int _segLength = 64;
    [Export]
    private float _mass = 0.1f;
    [Export]
    private float _decay = 8f;
    [Export]
    private float _bendingSpringK = 10f;
    [Export]
    private float _waterPushForce = 20f;
    // Caps how fast (1/s) the drag may change the body's velocity.
    // The drag reacts to the body with a delay, so above this rate it overcorrects and blows up.
    [Export]
    private float _maxDragRate = 8f;
    // The points live in world space, so the tentacle trails behind the body.
    private PointMass[] _points = null;
    private Stick[] _sticks = null;

    // Outward direction: from the body center through the attach point (this node).
    public Vector2 OutwardDir => (GlobalPosition - _body.GlobalPosition).Normalized();

    // For controllers. Point 0 is the attach point (pinned), point 1 the first free point.
    public int SegLength => _segLength;
    public int PointCount => _points?.Length ?? 0;
    public Vector2 GetPointPosition(int i) => _points[i].Position; // global
    // The force acts during the next physics step only (no effect on point 0: pinned).
    public void AddForceToPoint(int i, Vector2 force) => VerletPhysic.AddForce(_points[i], force);


    public void Rebuild()
    {
        Clear();
        // In a tool script the setters can run on load, before _body is assigned
        // and before the node is in the tree (global positions need the tree).
        if (_body == null || !IsInsideTree())
            return;
        _points = new PointMass[_nSegments];
        _sticks = new Stick[_nSegments - 1];

        Vector2 root = GlobalPosition;
        Vector2 dir = OutwardDir;
        for (int i = 0; i < _nSegments; i++)
        {
            Vector2 position = root + dir * _segLength * i;
            _points[i] = new PointMass(position, i == 0, _mass, _decay);
            if (i > 0)
            {
                _sticks[i - 1] = new Stick(_points[i - 1], _points[i], _segLength);
            }
        }
        VerletPhysic.Add(_points, _sticks);
        QueueRedraw();
    }

    private void Clear()
    {
        if (_sticks != null)
            VerletPhysic.Remove(_points, _sticks);
        _points = null;
        _sticks = null;
    }

    [ExportGroup("Motor")]
    // Force pushing the first free point at action ±1.
    [Export]
    private float _maxForce = 500f;

    // Sets the tentacle from code (e.g. Dipus), then rebuilds it straight.
    public void Configure(RigidBody2D body, int nSegments, int segLength, float mass, float decay,
        float bendingSpringK, float waterPushForce, float maxDragRate, float maxForce)
    {
        _body = body;
        _nSegments = nSegments;
        _segLength = segLength;
        _mass = mass;
        _decay = decay;
        _bendingSpringK = bendingSpringK;
        _waterPushForce = waterPushForce;
        _maxDragRate = maxDragRate;
        _maxForce = maxForce;
        Rebuild();
    }

    // Angle (rad, in [-π, π]) of each segment from the straight continuation of its parent segment
    // (the first segment: from the outward direction). NSegments - 1 values, all 0 when straight.
    public float[] GetJointAngles()
    {
        var angles = new float[Math.Max(_nSegments - 1, 0)];
        if (_points == null)
            return angles;
        Vector2 parent = OutwardDir;
        for (int i = 0; i < angles.Length; i++)
        {
            Vector2 segment = _points[i + 1].Position - _points[i].Position;
            angles[i] = parent.AngleTo(segment);
            parent = segment;
        }
        return angles;
    }

    // Angular velocity (rad/s) of each joint: how fast GetJointAngles changes. NSegments - 1 values.
    public float[] GetJointAngularVelocities()
    {
        var rates = new float[Math.Max(_nSegments - 1, 0)];
        if (_points == null)
            return rates;
        float dt = (float)GetPhysicsProcessDeltaTime();
        // The attach point (pinned: no velocity of its own) moves with the body: v + ω × r.
        Vector2 r = GlobalPosition - _body.GlobalPosition;
        Vector2 startVelocity = _body.LinearVelocity + _body.AngularVelocity * new Vector2(-r.Y, r.X);
        // The first joint is measured from the outward direction, which turns with the body.
        float parentRate = _body.AngularVelocity;
        for (int i = 0; i < rates.Length; i++)
        {
            PointMass end = _points[i + 1];
            Vector2 endVelocity = (end.Position - end.LastPosition) / dt;
            Vector2 segment = end.Position - _points[i].Position;
            float segmentRate = segment.Cross(endVelocity - startVelocity) / segment.LengthSquared();
            rates[i] = segmentRate - parentRate;
            parentRate = segmentRate;
            startVelocity = endVelocity;
        }
        return rates;
    }

    // Controls, held: applied at every physics step until changed (e.g. by Dipus.ApplyAction).
    // Push in [-1, 1]: pushes the first free point around the attach point, tangent to the circle it
    // moves on. The sign sets the direction (+: clockwise on screen), the size the force (times _maxForce).
    public float Push { get; set; } = 0f;
    // Bending in [0, 1]: scales the bending springs (_bendingSpringK). 0: no bending force.
    public float Bending { get; set; } = 0f;

    private void ApplyPushForce()
    {
        if (Push == 0f || _points.Length < 2)
            return;
        // _points[0] is the attach point, _points[1] the first free point.
        Vector2 radius = _points[1].Position - _points[0].Position;
        Vector2 tangent = radius.Rotated(Mathf.Pi / 2f).Normalized();
        VerletPhysic.AddForce(_points[1], tangent * Mathf.Clamp(Push, -1f, 1f) * _maxForce);
    }

    // Pull each point towards the straight continuation of its parent segment, with the spring
    // force times Bending.
    private void ApplyBendingForces()
    {
        float k = _bendingSpringK * Mathf.Clamp(Bending, 0f, 1f);
        if (k == 0f)
            return;
        for (int i = 1; i < _points.Length; i++)
        {
            // The first link has no parent segment: its rest direction is the tentacle's outward direction.
            Vector2 parentHeading;
            if (i == 1)
                parentHeading = OutwardDir * _segLength;
            else
                parentHeading = _points[i - 1].Position - _points[i - 2].Position;
            Vector2 restTarget = _points[i - 1].Position + parentHeading;
            Vector2 force = (restTarget - _points[i].Position) * k;
            VerletPhysic.AddForce(_points[i], force);
        }
    }

    // Drag coefficient of one stick, capped so that all the sticks
    // of all the tentacles on this body together stay under _maxDragRate.
    private float DragCoefficient(Vector2 offset)
    {
        float k = _waterPushForce * _segLength;

        int tentacles = 0;
        foreach (Node child in _body.GetChildren())
            if (child is Tentacle)
                tentacles++;

        // How easily the body moves when pushed at the attach point (mass and inertia Godot uses).
        var state = PhysicsServer2D.BodyGetDirectState(_body.GetRid());
        float invMeff = state.InverseMass + offset.LengthSquared() * state.InverseInertia;
        float kMax = _maxDragRate / (_sticks.Length * Mathf.Max(tentacles, 1) * invMeff);
        return Mathf.Min(k, kMax);
    }

    // Water resists each segment moving sideways through it;
    // the reaction pushes the body where the tentacle is attached.
    public void ApplyWaterDragForces(double delta)
    {
        // ApplyForce wants a global force and a global offset from the body's origin.
        Vector2 offset = GlobalPosition - _body.GlobalPosition;
        float k = DragCoefficient(offset);
        foreach (Stick s in _sticks)
        {
            PointMass start = s.A;
            PointMass end = s.B;
            Vector2 velBegin = start.Position - start.LastPosition;
            Vector2 velEnd = end.Position - end.LastPosition;
            Vector2 velSeg = (velBegin + velEnd) / 2f / (float)delta;
            Vector2 normal = -(end.Position - start.Position + end.LastPosition - start.LastPosition).Orthogonal().Normalized();
            float dragStrength = velSeg.Dot(normal);
            Vector2 force = -k * dragStrength * normal;
            _body.ApplyForce(force, offset);
        }
    }

    // Not _Ready, which does not run again when the node is removed from the tree then added back.
    public override void _EnterTree() => Rebuild();
    public override void _ExitTree() => Clear();

    // VerletPhysic then moves the points and applies the sticks, in the same frame.
    public override void _PhysicsProcess(double delta)
    {
        if (Engine.IsEditorHint())
            return;

        if (_points == null)
            return;
        _points[0].Position = GlobalPosition;
        ApplyPushForce();
        ApplyBendingForces();
        ApplyWaterDragForces(delta);
        QueueRedraw();
    }


    public override void _Draw()
    {
        if (_sticks == null || _points == null)
            return;
        // Point positions are global; drawing is in this node's local space.
        Transform2D toLocal = GetGlobalTransform().AffineInverse();
        // DrawMultiline draws one segment per pair: [A0, B0, A1, B1, ...]
        var lines = new Vector2[_sticks.Length * 2];
        for (int i = 0; i < _sticks.Length; i++)
        {
            if (_sticks[i] == null)
                continue;
            lines[2 * i] = toLocal * _sticks[i].A.Position;
            lines[2 * i + 1] = toLocal * _sticks[i].B.Position;
        }
        DrawMultiline(lines, Colors.White);
        foreach (PointMass p in _points)
        {
            DrawCircle(toLocal * p.Position, 1, Colors.Black);
        }
    }








}
