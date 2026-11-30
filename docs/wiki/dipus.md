# Dipus

A round body with two mirrored tentacles (see `tentacle.md`). It learns to swim to a goal and stay there.

Code: `scripts/creatures/Dipus.cs` (creature), `scripts/envs/DipusEnv.cs` (training task).

## Creature

`Dipus.cs` creates the body (`CircleBody`, a Godot `RigidBody2D` drawn as a circle) and the tentacles.

- **Action:** one push per tentacle (-1 to 1), then one bending strength per tentacle (0 to 1, negative values count as 0). The same pushes on both tentacles make a symmetric movement.
- **Observation:** the goal's position, the body's velocity and rotation speed, then each tentacle's joint angles and their speeds. Everything is relative to the body's direction.
- To move Dipus from code, call `Teleport`: moving only the body leaves the tentacles behind.

## Training task

Dipus starts in the center, facing a random direction, with the goal at a random position around it. The reward is the progress made towards the goal (negative when moving away), plus `InGoalReward` at each agent step in the goal. Reaching the goal does not end the episode.

## Scenes

- `dipus_agent.tscn`: training. When run directly, the keyboard controls Dipus.
- `dipus_play.tscn`: a policy controls Dipus, and a click sets the goal. `ModelPath` on `NNController` sets the policy file. Training does not update it.
- `Dipus.tscn`: an earlier version, replaced by `Dipus.cs`. Its tentacles swing in a fixed rhythm, without a policy. It is still the main scene in `project.godot`.
