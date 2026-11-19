using Godot;

using GodotGymnasium;

/// <summary>
/// Training scene for Dipus: the creature starts at the center of Canvas, turned randomly, and must swim
/// to a goal placed at a random direction and distance around it, then stay there.
/// Reward each step: progress towards the goal (px closer, over the agent's GoalDistanceScale; negative
/// when moving away), plus InGoalReward while the goal is reached. Reaching the goal does not end the
/// episode: it ends after MaxEpisodeSteps.
/// Run alone (F6): drive the creature with the KeyboardController.
/// </summary>
public partial class DipusEnv : GymEnv
{
    /// px from the start: the goal is placed at a random distance in [GoalMinDistance, GoalMaxDistance].
    /// Keep GoalMinDistance above the agent's GoalRadius, or the goal can be reached at the start.
    [Export] public float GoalMinDistance { get; set; } = 60f;
    [Export] public float GoalMaxDistance { get; set; } = 200f;
    /// Start turned randomly (false: facing the world's +x).
    [Export] public bool RandomStartRotation { get; set; } = true;
    /// Reward at each step while the goal is reached.
    [Export] public float InGoalReward { get; set; } = 1f;

    Dipus Creature => (Dipus)Agent;
    Node2D _canvas;
    float _lastDistance; // px to the goal at the last reward

    public override void _Ready()
    {
        _canvas = GetNode<Node2D>("Canvas");
        _canvas.Draw += OnDraw;
        Reset();
    }

    public override void Reset()
    {
        float rotation = RandomStartRotation ? Rng.RandfRange(-Mathf.Pi, Mathf.Pi) : 0f;
        Creature.Teleport(_canvas.GlobalPosition, rotation);
        float angle = Rng.RandfRange(-Mathf.Pi, Mathf.Pi);
        float distance = Rng.RandfRange(GoalMinDistance, GoalMaxDistance);
        Creature.Goal = _canvas.GlobalPosition + Vector2.FromAngle(angle) * distance;
        _lastDistance = Creature.RelativeGoal.Length();
        _canvas.QueueRedraw();
    }

    public override float GetReward()
    {
        float distance = Creature.RelativeGoal.Length();
        float reward = (_lastDistance - distance) / Creature.GoalDistanceScale;
        _lastDistance = distance;
        if (Creature.IsGoalReached)
            reward += InGoalReward;
        return reward;
    }

    // The creature must stay at the goal: only MaxEpisodeSteps ends an episode.
    public override bool IsTerminated() => false;

    void OnDraw() =>
        _canvas.DrawCircle(_canvas.ToLocal(Creature.Goal), Creature.GoalRadius, new Color(0.2f, 0.8f, 0.3f), false);
}
