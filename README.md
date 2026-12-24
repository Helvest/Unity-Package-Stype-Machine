# Unity Package: Finite State Machine

Fast and flexible state machines for Unity 6 and later. Any type can identify a state.

| Machine | Active at once | Identified by |
|---|---|---|
| `StateMachine` | One state | Any type: `enum`, `int`, `string`... |
| `TypeMachine` | One state | A C# type |
| `FlagMachine` | Several flags | Any type |
| `FlypeMachine` | Several flags | A C# type |

## Quick start

```csharp
using HFSM;
using UnityEngine;

public class Enemy : MonoBehaviour
{
	private enum EnemyState { Idle, Chase }

	private readonly StateMachine<EnemyState> _machine = new();
	private bool _seesPlayer;

	private void Awake()
	{
		// The first state added is the start state
		_machine.AddState(EnemyState.Idle);
		_machine.AddState(EnemyState.Chase, onEnter: _ => Debug.Log("Chase!"), onLogic: _ => Move());

		_machine.AddTwoWayTransition(EnemyState.Idle, EnemyState.Chase, _ => _seesPlayer);

		_machine.OnEnter(); // Starts the machine
	}

	private void Update() => _machine.OnLogic();

	private void Move() {}
}
```

## States

- `State`: runs functions on enter, logic and exit.
- `CoState`: runs a coroutine while it is active.
- `AsyncState`: runs an async function while it is active.
- `StateWrapper`: runs extra functions before and after another state.
- A `StateMachine` is also a state, so machines can be nested. `HybridStateMachine` adds its own functions to it.

## Transitions

- `OnLogic` does **one transition at most**. Transitions from any state are checked first.
- `AddTransition`, `AddTransitionFromAny` and `AddTwoWayTransition` are checked on every `OnLogic`.
- `AddTriggerTransition` and its variants are only checked when `Trigger` is called.
- `TransitionAfter` and `TransitionAfterDynamic` wait for a delay.

### Delaying an exit

If `canExit` is false, or if the `canExit` function of the state returns false, a requested change stays pending. Call `StateCanExit()` on the machine to do it. Setting `State`, or using `forceInstantly`, ignores `canExit` and cancels the pending change.

## Flags

```csharp
var flags = new FlagMachine<string>();
flags.AddFlag("burning", enterAction: _ => StartFire(), exitAction: _ => StopFire(), updateAction: Burn);

flags.SetFlag("burning");
flags.UpdateFlags(); // Runs the update action of the active flags
flags.UnsetFlag("burning");
```

## Components

- `StateMachineController<T>`, `TypeMachineController<T>`, `FlagMachineController<T>` and `FlypeMachineController<T>`: base classes that hold a machine and set its start state. They do not call `OnLogic` or `UpdateFlags`.
  - `startMode` chooses when the start state is entered: once in `Awake`, once in `Start` (default), or each time in `OnEnable`. Until then `State` is `null` (or `default`) and `IsState` is false. `FlypeMachineController` has no `startMode`: it sets its flags in `OnEnable` and unsets them in `OnDisable`.
  - Add your states in an override of `CreateStateMachine`, `CreateTypeMachine` or `CreateFlagMachine`, so that they exist in every mode.
- `MonoTypeMachine` and `MonoFlypeMachine`: activate scene objects, or instantiate prefabs, according to the active states or flags.
- `MonoStateMachineRunner`: see below.

## Performance

`OnLogic` and `UpdateFlags` do not allocate memory.

- **Prefer `enum` or `int` ids over `string`**: they are faster to hash and compare.
- **Prefer triggers over polled transitions**: a trigger transition costs nothing until `Trigger` is called.
- **With hundreds of objects, use a runner** (optional): a single call runs all the machines, instead of one Unity message per object.

```csharp
// Either add a MonoStateMachineRunner to the scene and use its Runner,
// or create a StateMachineRunner and call Run() from your own update.
runner.Add(stateMachine);    // OnEnable, after stateMachine.OnEnter()
runner.Remove(stateMachine); // OnDisable

runner.Interval = 4;         // Optional: runs a quarter of the machines on each call
```

The machines of a runner are run in no guaranteed order.

## Upgrading from 3.x

**Removed**
- The protected field `hasStarted` of the state, type and flag controllers.
- `TransitionOnKey` and `TransitionOnMouse`: use a `Transition` with your own input condition.
- The transition methods of `TypeMachineShortcuts`: calls like `machine.AddTransition(...)` still work.
- The `mono` parameter of `AsyncState`.

**Renamed**
- `FlagMachine.RemoveAllFlag(x)` is now `RemoveAllFlags()`.
- The serialized fields `apceptValuesNotIncluded`, `apceptFlagNotIncluded` and `apceptFlagsNotIncluded` are now `acceptValuesNotIncluded` and `acceptFlagsNotIncluded`. **Set them again in your scenes and prefabs.**

**Changed**
- `TypeMachineController` now enters its start state in `Start`, no longer during `Awake`. **Set `startMode` to `Awake` to enter it early.**
- Controllers no longer go back to their start state when they are enabled again. **Set `startMode` to `OnEnable` to keep this.**
- `canExit = false` now really delays the exit, and the `canExit` function is always asked.
- `OnLogic` does one transition at most.
- Setting `State` cancels the pending change.
- `StateMachineController` now applies `acceptValuesNotIncluded` and `canReenterSameState`, which had no effect before. **Check their values in your scenes and prefabs.**
- `from` and `to` are read-only on transitions.
- `UnsetFlags` and `ReplaceFlags` of `FlypeMachine` are no longer generic.
