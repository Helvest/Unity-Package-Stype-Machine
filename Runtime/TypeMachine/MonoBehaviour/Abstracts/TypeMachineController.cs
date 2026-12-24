using System;
using UnityEngine;

namespace HFSM
{
[DefaultExecutionOrder(-9999)]
public abstract class TypeMachineController<T> : MonoBehaviour, IHoldTypeMachine where T : class
{
#region Fields

	[Header("TypeMachineController")]
	[SerializeField, Tooltip("Accept states that were never added to the machine. The start state is always accepted.")]
	protected bool acceptValuesNotIncluded = true;

	[SerializeField, Tooltip("Changing to the active state exits it, then enters it again.")]
	protected bool canReenterSameState = true;

	[SerializeField, Tooltip("Its type is the state entered according to the start mode. Required.")]
	protected T startState;

	[SerializeField, Tooltip("When the start state is entered. Awake: once, other objects may not be initialized yet. OnEnable: each time the component is enabled. Start: once.")]
	protected StartMode startMode = StartMode.Start;

	public TypeMachine TypeMachine { get; private set; }

#endregion

#region State

	public virtual Type State
	{
		get => TypeMachine.State;

		set => TypeMachine.State = value;
	}

#endregion

#region Init

	protected virtual void Awake()
	{
		CreateTypeMachine();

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

	protected virtual void CreateTypeMachine()
	{
		TypeMachine = new(startState.GetType())
		{
			acceptStatesNotIncluded = acceptValuesNotIncluded,
			canReenterSameState = canReenterSameState
		};
#if UNITY_EDITOR || DEBUG
		TypeMachine.useDebug = useDebug;
#endif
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
		TypeMachine.OnEnter();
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