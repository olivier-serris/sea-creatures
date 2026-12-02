# Dipus

A round body with two mirrored tentacles (see `tentacle.md`). It learns to swim to a goal and stay there.

Code: `scenes/dipus.tscn` and `scripts/creatures/Dipus.cs` (creature), `scripts/envs/DipusEnv.cs` (training task).

## Creature

To add a Dipus to a scene, instance `dipus.tscn`: its root (`Dipus.cs`) has a `Body` (`CircleBody`, a Godot `RigidBody2D` drawn as a circle) with two children, `Tentacle1` and `Tentacle2`.

- **Settings:** set them on the root. It copies them to the body and both tentacles (mirrored), also in the editor, so values set directly on the body or a tentacle are overwritten.
- **Position:** the root is a `Node2D`, and the body starts where it is placed (drag the instance in the editor). Then the body swims away from it: the root does not follow.

- **Action:** one push per tentacle (-1 to 1). The same pushes on both tentacles make a symmetric movement.
- **Observation:** the goal's position, the body's velocity and rotation speed, then each tentacle's joint angles and their speeds. Everything is relative to the body's direction.
- To move Dipus from code, call `Teleport`: moving only the body leaves the tentacles behind.

## Training task

Dipus starts in the center, facing a random direction, with the goal at a random position around it. The reward is +1 when the goal is reached. Reaching the goal does not end the episode.

## Scenes

- `dipus_agent.tscn`: training. When run directly, the keyboard controls Dipus.
- `dipus_play.tscn`: a policy controls Dipus, and a click sets the goal. It plays `policies/dipus.onnx`, which is in git (unlike `runs/`). Training does not update it: to play a new policy, copy its `runs/<run>/policy.onnx` there.
- `dipus_motor.tscn`: two `OscillatingMotor`s swing the tentacles in a fixed rhythm, without a policy.
