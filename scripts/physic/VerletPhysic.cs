using System.Collections.Generic;
using System.Linq;
using Godot;

// Data only: the code is in VerletPhysic.
public class PointMass(Vector2 position, bool pinned, float mass, float decay)
{
    // Constraints (sticks, angle limits, collisions) move points directly.
    public Vector2 Position = position;
    public Vector2 LastPosition = position;
    public Vector2 Acceleration = Vector2.Zero; // accumulated by AddForce, cleared at each step
    public readonly bool Pinned = pinned;
    public readonly float Mass = mass;
    public readonly float Decay = decay;
}

// Data only: the code is in VerletPhysic.
public class Stick(PointMass a, PointMass b, float length)
{
    public readonly PointMass A = a;
    public readonly PointMass B = b;
    public float Length = length; // rest length, can change at runtime (muscles, growth)
}

/// <summary>
/// Simulates all the points and sticks, with Verlet integration.
/// Autoload (see project.godot): runs in every scene, but not in the editor.
/// </summary>
public partial class VerletPhysic : Node
{
    private const int StickIterations = 5;

    private static readonly List<PointMass> _points = new();
    private static readonly List<Stick> _sticks = new();

    public static void Add(PointMass[] points, Stick[] sticks)
    {
        _points.AddRange(points);
        _sticks.AddRange(sticks);
    }

    // Whoever adds points and sticks must remove them, or they are simulated forever.
    public static void Remove(PointMass[] points, Stick[] sticks)
    {
        _points.RemoveAll(p => points.Contains(p));
        _sticks.RemoveAll(s => sticks.Contains(s));
    }

    public static void AddForce(PointMass p, Vector2 force) => p.Acceleration += force / p.Mass;

    // Run after the tentacles' own _PhysicsProcess so their forces are used in the same frame.
    public override void _Ready() => ProcessPhysicsPriority = int.MaxValue;

    public override void _PhysicsProcess(double delta)
    {
        foreach (PointMass p in _points)
            MovePoint(p, (float)delta);
        for (int iter = 0; iter < StickIterations; iter++)
            foreach (Stick s in _sticks)
                ApplyStick(s);
    }

    private static void MovePoint(PointMass p, float delta)
    {
        if (p.Pinned)
        {
            p.LastPosition = p.Position;
            p.Acceleration = Vector2.Zero;
            return;
        }
        Vector2 displacement = p.Position - p.LastPosition;
        p.LastPosition = p.Position;
        p.Position += displacement * Mathf.Exp(-p.Decay * delta) + p.Acceleration * delta * delta;
        p.Acceleration = Vector2.Zero;
    }

    // Moves the stick's points to bring it back to its rest length.
    private static void ApplyStick(Stick s)
    {
        PointMass a = s.A;
        PointMass b = s.B;
        if (a.Pinned && b.Pinned)
            return;
        Vector2 heading = b.Position - a.Position;
        float headingLen = heading.Length();
        if (headingLen == 0f)
            return;
        // Vector by which b is too far from a (negative if too close)
        Vector2 error = heading / headingLen * (headingLen - s.Length);

        if (a.Pinned)
        {
            b.Position -= error;
        }
        else if (b.Pinned)
        {
            a.Position += error;
        }
        else
        {
            float totalMass = a.Mass + b.Mass;
            a.Position += error * b.Mass / totalMass;
            b.Position -= error * a.Mass / totalMass;
        }
    }
}
