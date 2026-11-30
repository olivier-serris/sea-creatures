## Overview

A 2D simulation of soft-bodied sea creatures that learn to swim, made with Godot 4.7 in C#. Its goals are to learn physics simulation and reinforcement learning (RL) by building them (keep the code simple and readable), make a game (how creatures move and feel matters), and experiment with creatures, rewards and training settings (training runs must be reproducible and comparable).

Each creature is controlled by a **policy**, a small neural network that reads an **observation** (such as where its goal is and how its body moves) and chooses an **action** (how to move its body).

The `addons/godot_gymnasium/` addon connects Godot to Python, where policies are trained, and contains the Python training script, `train.py`. It is a git submodule: **never edit it from this repository**, changes are made in its own repository.

1. **Training:** `train.py` runs the simulation in Godot, trains the policy with the PPO algorithm (Stable-Baselines3), and saves it as `policy.onnx`.
2. **Playing:** Godot loads `policy.onnx` and uses it to control the creature, without Python.

## Documentation

- `docs/projects/`: one folder per project, with the project's file (`<project>/<project>.md`) and one file per task (`<project>/<task>.md`). Only read those you are working on.
- `docs/wiki/`: how the code currently works. Read the relevant pages before the code. If your change makes a page wrong, update it, and keep it short.
  - `dipus.md`: Dipus, a creature with two tentacles: its body, actions, observations, training task and scenes.
  - `tentacle.md`: how tentacles are simulated and make a creature swim.
  - `controllers.md`: keyboard control, fixed-rhythm movement and setting the goal with the mouse.
  - `training.md`: how training works. Also read it before changing a creature or its physics: some changes break trained policies, sometimes without any error.
- `docs/archive/`: old experiments, which may not match the current code. Don't read or search it unless you need a specific past experiment.

## Commands

```bash
# Build after every C# change: Godot and train.py use the last build, without any warning if it is outdated.
dotnet build

# There are no automated tests. After building, run a scene that uses your change (60 frames, no window).
# Look for ERROR in the output: the exit code can be 0 even when there are errors.
"$GODOT4" --headless --path . res://scenes/<scene>.tscn --quit-after 60
```

## Workflow

### Brainstorming

An open discussion to find leads (ideas worth exploring). The leads I select can become projects, and a project can be split into tasks. Each project and each task has its own `.md` file in `docs/projects/`.

### Tasks

For each task:

1. If it looks too big for me to review in 15 minutes, propose a way to split it first.
2. Before coding, show me a plan and wait for my approval.
3. Create a new branch for the task from an up-to-date `main`.
4. Before saying you are done, run the checks in **Commands**.
5. When done, open a pull request that summarises what changed and why.