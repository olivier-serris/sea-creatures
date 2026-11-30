using System;
using System.Collections.Generic;
using Godot;

using GodotGymnasium;

/// <summary>
/// A circle body with two tentacles, mirrored about the body's x axis, swimming by swinging them.
/// When ready, builds its creature as a child (a CircleBody with two Tentacles), at the position and
/// rotation of the parent Node2D (or at the origin). Defaults: the values of Dipus.tscn.
///
/// Action (Box, 4, each in [-1, 1]): [motor 1, motor 2, bending 1, bending 2].
/// - motor i: a force pushing tentacle i's first free point around its attach point, tangent to that
///   circle: the sign sets the direction, the size the force (times MotorMaxForce). Mirrored: the same
///   value on both tentacles is a symmetric stroke.
/// - bending i: in [0, 1] (negative: 0), scales tentacle i's bending springs (TentacleBendingSpringK).
///   Without an action, there is no bending force.
/// Held until the next action: the tentacles apply it at every physics step, so it acts during all the
/// ActionRepeat frames of a decision.
/// Observation, all in the body's frame (it turns with the body, like the tentacles' joint angles).
/// Nothing is clipped: joint angles are exactly in [-1, 1], the other values are divided by a typical
/// value (their ...Scale) and can go above 1:
/// - goal - body position (2), over GoalDistanceScale;
/// - body velocity (2) over ObservedSpeedScale, angular velocity (1) over ObservedAngularSpeedScale;
/// - for each tentacle: its joint angles (TentacleSegments - 1, over π), then their angular velocities
///   (TentacleSegments - 1, over ObservedJointSpeedScale). Tentacle 2's are mirrored, like the action.
///
/// [AgentParameter]: everything that changes what the policy sees or how its actions move the creature.
/// A tentacle setting changed after _Ready rebuilds the tentacles straight.
/// </summary>
[GlobalClass]
public partial class Dipus : ControllableAgent
{
    const int TentacleCount = 2;

    public override ActionType ActionType => ActionType.Box;
    public override int ActionSize => 2 * TentacleCount; // motors, then bendings

    // ---- Body ---------------------------------------------------------------

    private int _bodyRadius = 8;
    private float _bodyMass = 10f;
    private float _bodyInertia = 1000f;
    private float _bodyLinearDamp = 0.5f;
    private float _bodyAngularDamp = 1f;

    [ExportGroup("Body", "Body")]
    [Export(PropertyHint.Range, "1,512"), AgentParameter]
    public int BodyRadius { get => _bodyRadius; set { _bodyRadius = value; ApplyBody(); } }
    [Export(PropertyHint.Range, "0.01,1000,or_greater"), AgentParameter]
    public float BodyMass { get => _bodyMass; set { _bodyMass = value; ApplyBody(); } }
    /// 0: computed by Godot from the shape and mass.
    [Export(PropertyHint.Range, "0,10000,or_greater"), AgentParameter]
    public float BodyInertia { get => _bodyInertia; set { _bodyInertia = value; ApplyBody(); } }
    [Export(PropertyHint.Range, "0,100,or_greater"), AgentParameter]
    public float BodyLinearDamp { get => _bodyLinearDamp; set { _bodyLinearDamp = value; ApplyBody(); } }
    [Export(PropertyHint.Range, "0,100,or_greater"), AgentParameter]
    public float BodyAngularDamp { get => _bodyAngularDamp; set { _bodyAngularDamp = value; ApplyBody(); } }

    // ---- Tentacles (both the same, mirrored) ---------------------------------

    private float _tentacleAttachAngleDeg = 45f;
    private float _tentacleAttachDistance = 3f * Mathf.Sqrt2; // Dipus.tscn: attached at (3, ±3)
    private int _tentacleSegments = 5;
    private int _tentacleSegmentLength = 12;
    private float _tentacleSegmentMass = 1f;
    private float _tentacleDecay = 6f;
    private float _tentacleBendingSpringK = 100f;
    private float _tentacleWaterPushForce = 8f;
    private float _tentacleMaxDragRate = 16f;

    /// Angle from the body's x axis to tentacle 1's attach point (tentacle 2: minus this).
    [ExportGroup("Tentacles", "Tentacle")]
    [Export(PropertyHint.Range, "-180,180"), AgentParameter]
    public float TentacleAttachAngleDeg { get => _tentacleAttachAngleDeg; set { _tentacleAttachAngleDeg = value; ApplyTentacles(); } }
    /// px from the body center to the attach points.
    [Export(PropertyHint.Range, "0,512"), AgentParameter]
    public float TentacleAttachDistance { get => _tentacleAttachDistance; set { _tentacleAttachDistance = value; ApplyTentacles(); } }
    /// Points per tentacle (segments + 1, the first one is the attach point). Changes the observation size.
    [Export(PropertyHint.Range, "2,32"), AgentParameter]
    public int TentacleSegments { get => _tentacleSegments; set { _tentacleSegments = value; ApplyTentacles(); } }
    [Export(PropertyHint.Range, "1,256"), AgentParameter]
    public int TentacleSegmentLength { get => _tentacleSegmentLength; set { _tentacleSegmentLength = value; ApplyTentacles(); } }
    [Export(PropertyHint.Range, "0.01,100,or_greater"), AgentParameter]
    public float TentacleSegmentMass { get => _tentacleSegmentMass; set { _tentacleSegmentMass = value; ApplyTentacles(); } }
    [Export(PropertyHint.Range, "0,100,or_greater"), AgentParameter]
    public float TentacleDecay { get => _tentacleDecay; set { _tentacleDecay = value; ApplyTentacles(); } }
    [Export(PropertyHint.Range, "0,1000,or_greater"), AgentParameter]
    public float TentacleBendingSpringK { get => _tentacleBendingSpringK; set { _tentacleBendingSpringK = value; ApplyTentacles(); } }
    [Export(PropertyHint.Range, "0,100,or_greater"), AgentParameter]
    public float TentacleWaterPushForce { get => _tentacleWaterPushForce; set { _tentacleWaterPushForce = value; ApplyTentacles(); } }
    /// 1/s: caps how fast the water drag may change the body's velocity (above, it blows up).
    [Export(PropertyHint.Range, "0,100,or_greater"), AgentParameter]
    public float TentacleMaxDragRate { get => _tentacleMaxDragRate; set { _tentacleMaxDragRate = value; ApplyTentacles(); } }

    // ---- Motor ----------------------------------------------------------------

    private float _motorMaxForce = 500f;

    /// Force pushing each tentacle's first free point at an action of ±1.
    [ExportGroup("Motor", "Motor")]
    [Export(PropertyHint.Range, "0,10000,or_greater"), AgentParameter]
    public float MotorMaxForce { get => _motorMaxForce; set { _motorMaxForce = value; ApplyTentacles(); } }

    // ---- Goal -------------------------------------------------------------------

    /// px: the goal is reached closer than this to the body center.
    [ExportGroup("Goal", "Goal")]
    [Export(PropertyHint.Range, "1,500,or_greater"), AgentParameter]
    public float GoalRadius { get; set; } = 20f;
    /// px: a goal this far is observed at distance 1 (farther: above 1).
    [Export(PropertyHint.Range, "1,5000,or_greater"), AgentParameter]
    public float GoalDistanceScale { get; set; } = 400f;

    /// Global position (px). At the body when ready.
    public Vector2 Goal { get; set; }

    /// Goal - body position (px, global frame).
    public Vector2 RelativeGoal
    {
        get => Goal - Body.GlobalPosition;
        set => Goal = Body.GlobalPosition + value;
    }

    public bool IsGoalReached => RelativeGoal.Length() < GoalRadius;

    // ---- Observation ----------------------------------------------------------

    /// px/s observed as 1 (faster: above 1).
    [ExportGroup("Observation", "Observed")]
    [Export(PropertyHint.Range, "1,2000,or_greater"), AgentParameter]
    public float ObservedSpeedScale { get; set; } = 200f;
    /// rad/s observed as 1 (faster: above 1).
    [Export(PropertyHint.Range, "0.1,100,or_greater"), AgentParameter]
    public float ObservedAngularSpeedScale { get; set; } = Mathf.Tau;
    /// rad/s of a tentacle joint observed as 1 (faster: above 1).
    [Export(PropertyHint.Range, "0.1,1000,or_greater"), AgentParameter]
    public float ObservedJointSpeedScale { get; set; } = 4f * Mathf.Pi;

    // ---- Creature -------------------------------------------------------------

    /// The controlled body.
    public CircleBody Body => _body ?? throw new InvalidOperationException("Dipus is not ready");

    private CircleBody _body;
    private Tentacle[] _tentacles;

    // Tentacle 2 is tentacle 1 mirrored: its actions and joint angles have the opposite sign.
    private static float Side(int tentacle) => tentacle == 0 ? 1f : -1f;

    public override void _Ready()
    {
        _body = new CircleBody { Name = "Body", GravityScale = 0f };
        // CircleBody sizes the shape of its child named CircleShape2D.
        _body.AddChild(new CollisionShape2D { Name = "CircleShape2D", Shape = new CircleShape2D() });
        ApplyBody();
        AddChild(_body);
        if (GetParent() is Node2D spawn)
        {
            _body.GlobalPosition = spawn.GlobalPosition;
            _body.GlobalRotation = spawn.GlobalRotation;
        }
        Goal = _body.GlobalPosition;

        _tentacles = new Tentacle[TentacleCount];
        for (int i = 0; i < TentacleCount; i++)
            _tentacles[i] = new Tentacle { Name = $"Tentacle{i + 1}" };
        ApplyTentacles();
        // Each tentacle builds its points when it enters the tree, once the body is placed.
        foreach (Tentacle t in _tentacles)
            _body.AddChild(t);
    }

    private void ApplyBody()
    {
        if (_body == null)
            return;
        _body.Size = _bodyRadius;
        _body.Mass = _bodyMass;
        _body.Inertia = _bodyInertia;
        _body.LinearDamp = _bodyLinearDamp;
        _body.AngularDamp = _bodyAngularDamp;
    }

    private void ApplyTentacles()
    {
        if (_tentacles == null)
            return;
        for (int i = 0; i < TentacleCount; i++)
        {
            float attachAngle = Side(i) * Mathf.DegToRad(_tentacleAttachAngleDeg);
            _tentacles[i].Position = Vector2.FromAngle(attachAngle) * _tentacleAttachDistance;
            _tentacles[i].Configure(_body, _tentacleSegments, _tentacleSegmentLength, _tentacleSegmentMass,
                _tentacleDecay, _tentacleBendingSpringK, _tentacleWaterPushForce, _tentacleMaxDragRate,
                _motorMaxForce);
        }
    }

    /// Puts the creature at rest at a global position and rotation, tentacles straight (e.g. on an env reset).
    public void Teleport(Vector2 position, float rotation)
    {
        Body.GlobalPosition = position;
        Body.GlobalRotation = rotation;
        Body.LinearVelocity = Vector2.Zero;
        Body.AngularVelocity = 0f;
        foreach (Tentacle t in _tentacles)
            t.Rebuild();
    }

    public override void ApplyAction(ReadOnlySpan<float> action)
    {
        for (int i = 0; i < TentacleCount; i++)
        {
            _tentacles[i].Push = Side(i) * action[i];
            _tentacles[i].Bending = action[TentacleCount + i];
        }
    }

    public override float[] GetObservation()
    {
        var obs = new List<float>();
        // Global vectors into the body's frame.
        Vector2 ToBody(Vector2 v) => v.Rotated(-Body.GlobalRotation);

        Vector2 goal = ToBody(RelativeGoal) / GoalDistanceScale;
        obs.Add(goal.X);
        obs.Add(goal.Y);

        Vector2 velocity = ToBody(Body.LinearVelocity) / ObservedSpeedScale;
        obs.Add(velocity.X);
        obs.Add(velocity.Y);
        obs.Add(Body.AngularVelocity / ObservedAngularSpeedScale);

        for (int i = 0; i < TentacleCount; i++)
        {
            foreach (float angle in _tentacles[i].GetJointAngles())
                obs.Add(Side(i) * angle / Mathf.Pi);
            foreach (float rate in _tentacles[i].GetJointAngularVelocities())
                obs.Add(Side(i) * rate / ObservedJointSpeedScale);
        }
        return obs.ToArray();
    }
}
