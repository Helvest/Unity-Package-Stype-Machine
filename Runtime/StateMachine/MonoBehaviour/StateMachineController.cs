using System;
using UnityEngine;

namespace HFSM
{
public abstract class StateMachineController<TStateId> : MonoBehaviour, IHoldStateMachine<TStateId>
{
#region Fields

	[Header("StateMachineController")]
	[SerializeField, Tooltip("Accept states that were never added to the machine. The start state is always accepted.")]
	protected bool acceptValuesNotIncluded = true;

	[SerializeField, Tooltip("Changing to the active state exits it, then enters it again.")]
	protected bool canReenterSameState = true;

	[SerializeField, Tooltip("State entered according to the start mode.")]
	protected TStateId startState;

	[SerializeField, Tooltip("When the start state is entered. Awake: once, other objects may not be initialized yet. OnEnable: each time the component is enabled. Start: once.")]
	protected StartMode startMode = StartMode.Start;

	public StateMachine<TStateId> StateMachine { get; private set; }

#endregion

#region Init

	protected virtual void Awake()
	{
		CreateStateMachine();

#if UNITY_EDITOR || DEBUG
		StateMachine.useDebug = useDebug;
#endif

		if (startMode == StartMode.Awake)
		{
			ToStartState();
		}
	}

	protected virtual void Start()
	{
		if (startMode == StartMode.Start)
		{
			ToStartState();
		}
	}

	protected virtual void CreateStateMachine()
	{
		StateMachine = new()
		{
			acceptStatesNotIncluded = acceptValuesNotIncluded,
			canReenterSameState = canReenterSameState
		};
	}

	protected virtual void OnEnable()
	{
		if (startMode == StartMode.OnEnable)
		{
			ToStartState();
		}
	}

	protected virtual void ToStartState()
	{
		if (startState == null)
		{
			return;
		}

		StateMachine.SetStartState(startState);
		StateMachine.OnEnter();
	}

#endregion

#region Debug

#if UNITY_EDITOR || DEBUG

	[Header("Debug")]
	[SerializeField, Tooltip("Logs what the machine does. Only in the Editor and debug builds.")]
	protected bool useDebug;

#endif

#endregion
}
}