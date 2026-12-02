# Tentacle

A flexible arm attached to a creature's body (its parent node, a `RigidBody2D`). Its movement through the water makes the creature swim.

Code: `scripts/modules/Tentacle.cs`, `scripts/physic/VerletPhysic.cs` (also contains `PointMass` and `Stick`).

## How it works

A tentacle is a chain of points (`PointMass`) linked by sticks (`Stick`) of fixed length. `VerletPhysic`, an autoload, simulates the points and sticks of all the tentacles with Verlet integration. Only the body uses Godot's physics.

The creature moves a tentacle with `Push`, a force that pushes its second point around the attach point. At each physics step, each tentacle does steps 1 to 3, then `VerletPhysic` does step 4 for all of them:

1. The first point is placed at the attach point on the body.
2. Springs, always active, straighten the tentacle (`_bendingSpringK` sets their strength). Like `Push`, they only act on the tentacle's points.
3. The water resists the tentacle's sideways movement, which pushes the body at the attach point. This is the tentacle's only force on the body, so it is what makes the creature swim. It does not slow the points: `_decay` does.
4. The points move, then the sticks correct the distances between them.

## Good to know

- A force added with `Push` or `AddForceToPoint` only lasts one step, so add it at every step. It can be added before or after the tentacles run, because `VerletPhysic` runs last.
- Points use global coordinates, so they do not follow when code moves the body. Call `Rebuild` afterwards to make the tentacle straight again. (In the editor, the tentacle does it itself when it or its body is moved.)
- Code that creates points and sticks must add them to `VerletPhysic`, and remove them when they are no longer used: otherwise they are simulated forever.
- `_maxDragRate` limits the water's push, which would otherwise make the simulation unstable. All the body's tentacles share this limit. Dipus's default values reach it, so increasing `_waterPushForce` has no effect.
- Changes to this physics affect trained policies: see `training.md`.
