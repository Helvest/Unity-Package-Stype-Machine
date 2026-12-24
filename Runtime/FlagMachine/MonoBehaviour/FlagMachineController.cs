using System.Collections.Generic;
using UnityEngine;

namespace HFSM
{
public abstract class FlagMachineController<T> : MonoBehaviour, IHoldFlagMachine<T>
{
#region Fields

	[Header("FlagMachineController")]
	[SerializeField, Tooltip("Accept flags that were never added to the machine. Otherwise they are refused with a warning.")]
	protected bool acceptFlagsNotIncluded;

	[SerializeField, Tooltip("Setting a flag that is already active calls its enter action again.")]
	protected bool canReenterSameFlag;

	[SerializeField, Tooltip("Flags set according to the start mode.")]
	protected List<T> startFlags;

	[SerializeField, Tooltip("When the start flags are set. Awake: once, other objects may not be initialized yet. OnEnable: each time the component is enabled. Start: once.")]
	protected StartMode startMode = StartMode.Start;

	public FlagMachine<T> FlagMachine { get; private set; }

#endregion

#region Init

	protected virtual void Awake()
	{
		CreateFlagMachine();

#if UNITY_EDITOR || DEBUG
		FlagMachine.useDebug = useDebug;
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

	protected virtual void CreateFlagMachine()
	{
		FlagMachine = new(acceptFlagsNotIncluded, canReenterSameFlag);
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
		this.SetFlags(startFlags);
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