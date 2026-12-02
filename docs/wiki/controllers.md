# Controllers

Scripts that move a creature without a policy, or set its goal. (The addon's `NNController` runs policies.)

Code: `scripts/controllers/`.

- `KeyboardController`: controls Dipus with the keyboard, always at full force.
- `OscillatingMotor`: swings one tentacle in a fixed rhythm, by pulling its second point towards a moving target (PD controller). Set its `Tentacle` in the editor: to pick a tentacle of an instanced creature, turn on Editable Children on the instance (see `dipus_motor.tscn`).
- `ClickToSetGoal`: moves Dipus's goal to where the user clicks, and draws it.

A new script that moves a creature must:

- apply its action at every physics step: a push only lasts one step;
- if it is in a training scene, turn itself off during training like `KeyboardController`, or it replaces the actions sent by Python without any error.
