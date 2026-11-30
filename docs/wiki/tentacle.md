# Tentacle

A flexible arm attached to a creature's body. Its movement through the water makes the creature swim.

Code: `scripts/modules/Tentacle.cs`, `scripts/physic/PointMass.cs`, `scripts/physic/Stick.cs`.

## How it works

A tentacle is a chain of points (`PointMass`) linked by sticks (`Stick`) of fixed length. This repository's code simulates it with Verlet integration. Only the body uses Godot's physics. At each physics step:

1. The first point is placed at the attach point on the body.
2. `Push` (-1 to 1) pushes the second point around the attach point. `Bending` (0 to 1) sets the strength of the springs that straighten the tentacle. These forces only act on the tentacle's points.
3. The water resists the tentacle's sideways movement, which pushes the body at the attach point. This is the tentacle's only force on the body, so it is what makes the creature swim. It does not slow the points: `_decay` does.
4. The points move, then the sticks correct the distances between them.

## Good to know

- `Push` and `Bending` keep their value until changed. A force added with `AddForceToPoint` only lasts one step.
- Points use global coordinates, so they do not follow when code moves the body. Call `Rebuild` afterwards to make the tentacle straight again.
- `_maxDragRate` limits the water's push, which would otherwise make the simulation unstable. All the body's tentacles share this limit. Dipus's default values reach it, so increasing `_waterPushForce` has no effect.
- Changes to this physics affect trained policies: see `training.md`.
