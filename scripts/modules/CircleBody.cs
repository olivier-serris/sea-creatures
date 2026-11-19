using Godot;
using System;

[Tool]
public partial class CircleBody : RigidBody2D
{

    private int _size = 8;
    [Export(PropertyHint.Range, "0,512")]
    public int Size
    {
        get => _size;
        set
        {
            _size = value;
            UpdateCollisionShape();
        }
    }

    private void UpdateCollisionShape()
    {
        var collision = GetNodeOrNull<CollisionShape2D>("CircleShape2D");
        var circle = collision?.Shape as CircleShape2D;
        if (circle != null)
            circle.Radius = _size;
        QueueRedraw();
    }


    public override void _Ready()
    {
        // The setter can run before children exist (when the scene loads), so apply again here.
        UpdateCollisionShape();
    }


    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, _size, Colors.Black, filled: false);
    }



}
