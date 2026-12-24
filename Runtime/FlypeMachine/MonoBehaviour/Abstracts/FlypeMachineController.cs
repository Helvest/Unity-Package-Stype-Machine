using System.Collections.Generic;
using UnityEngine;

namespace HFSM
{
[DefaultExecutionOrder(-9999)]
public abstract class FlypeMachineController<T> : MonoBehaviour, IHoldFlypeMachine where T : class
{
#region Fields

	[Header("FlypeMachineController")]
	[SerializeField, Tooltip("Accept flags that were never added to the machine. Otherwise they are refused with a warning.")]
	protected bool acceptFlagsNotIncluded;

	[SerializeField, Tooltip("Setting a flag that is already active calls its enter action again.")]
	protected bool canReenterSameFlag;

	[SerializeField, Tooltip("Flags set each time the component is enabled. All flags are unset when it is disabled.")]
	protected List<T> startFlags;

	public FlypeMachine FlypeMachine { get; private set; }

	protected bool hasStarted;

#endregion

#region Init

	protected virtual void Awake()
	{
		CreateFlypeMachine();
	}

	protected virtual void CreateFlypeMachine()
	{
		FlypeMachine = new(acceptFlagsNotIncluded, canReenterSameFlag);
#if UNITY_EDITOR || DEBUG
		FlypeMachine.useDebug = _useDebugLog;
#endif
	}

	protected virtual void OnEnable()
	{
		ToStartFlags();
	}

	protected virtual void OnDisable()
	{
		FlypeMachine.UnsetAllFlags();
		hasStarted = false;
	}

	protected virtual void ToStartFlags()
	{
		if (hasStarted)
		{
			return;
		}

		hasStarted = true;

		this.SetFlags(startFlags);
	}

#endregion

#region Debug

#if UNITY_EDITOR || DEBUG

	[Header("Debug")]
	[SerializeField, Tooltip("Logs what the machine does. Only in the Editor and debug builds.")]
	protected bool _useDebugLog;

	public bool UseDebugLog
	{
		get { return FlypeMachine != null ? FlypeMachine.useDebug : _useDebugLog; }
		set
		{
			_useDebugLog = value;

			if (FlypeMachine != null)
			{
				FlypeMachine.useDebug = _useDebugLog;
			}
		}
	}

#endif

#endregion
}
}