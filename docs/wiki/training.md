# Training

A creature (a node that implements `IControllableAgent`) defines its observations and actions. Its training task, called the env (`GymEnv`), starts each attempt (**episode**) and gives rewards. The env is the root of the training scene. The addon's README explains how to create both.

## Training runs

```bash
# Full training for Dipus (several minutes). Add --help to list the options.
uv run addons/godot_gymnasium/python/train.py --project . --env-scene res://scenes/dipus_agent.tscn
```

To quickly check that training runs (not that the creature learns), add `--n-instances 1 --envs-per-instance 4 --total-timesteps 1024 --runs-dir /tmp/smoke`.

- `train.py` runs many copies of the training scene at once.
- Each action is held for `ActionRepeat` physics steps, then the reward is computed: this is one **agent step**. `ActionRepeat` is set on the env (`--env ActionRepeat=4` in `train.py`) and saved in `policy.onnx`. An episode lasts at most `MaxEpisodeSteps` agent steps. Values set in the training scene replace the defaults in the code.
- Each run is saved in `runs/` (not in git): `policy.onnx`, results (`progress.csv`) and settings (`config.json`).
- `config.json` only includes env settings passed to `train.py`. To compare values, pass the setting in every run, even for its default.
- To play another policy without editing the scene, add `-- --model=/absolute/path/to/policy.onnx` to the Godot command.

## Changes that affect trained policies

Properties that change what the policy observes or how its actions move the creature must be marked `[AgentParameter]`. Their values are saved in `policy.onnx` and restored when it is loaded.

- **Changing the value of one:** no effect on existing policies, which use their saved values.
- **Adding, removing or renaming one, or changing the number of observation or action values:** errors, and existing policies stop working.
- **Changing what observations or actions mean, or the physics code:** no error, but existing policies may swim badly.
