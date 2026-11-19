using Godot;

public class Stick
{
    public PointMass A { get; }
    public PointMass B { get; }
    private float Length { get; set; } // rest length, can change at runtime (muscles, growth)

    public static Stick Between(PointMass a, PointMass b)
    {
        return new Stick(a, b, a.Position.DistanceTo(b.Position));
    }

    public Stick(PointMass a, PointMass b, float length)
    {
        A = a;
        B = b;
        Length = length;
    }

    public virtual void Update()
    {
        if (A.Pinned && B.Pinned)
            return;
        Vector2 heading = B.Position - A.Position;
        float headingLen = heading.Length();
        if (headingLen == 0f)
            return;
        // Vector by which B is too far from A (negative if too close)
        Vector2 error = heading / headingLen * (headingLen - Length);

        if (A.Pinned)
        {
            B.Position -= error;
        }
        else if (B.Pinned)
        {
            A.Position += error;
        }
        else
        {
            float totalMass = A.Mass + B.Mass;
            A.Position += error * B.Mass / totalMass;
            B.Position -= error * A.Mass / totalMass;
        }
    }
}
