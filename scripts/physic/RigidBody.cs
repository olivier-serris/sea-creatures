using Godot;
using System;

public partial class RigidBody
{
    // Linear components
    private Vector2 position;
    private Vector2 velocity;
    private Vector2 acceleration;

    // Angular components 

    private float orientation; // radians 
    private float angularVelocity;
    private float torque;

    // Parameteres
    private float mass;
    private float momentOfInertia;

    void add_force(Vector2 force)
    {
        acceleration+= force / mass;
    }
    // void add_force(Vector2 force)
    // {
    //     acceleration+= force / mass;
    // }

    // void update(float dt)
    // {
    //     velocity += acceleration * dt;
    //     angularVelocity += torque/momentOfInertia * dt;
    //     position += velocity * dt;
    //     orient += angularVelocity * dt;

    // }

}
