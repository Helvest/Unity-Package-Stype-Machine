using System.Collections.Generic;
using HFSM;
using UnityEngine;

[DefaultExecutionOrder(-9999)]
public class MonoFlypeMachine : FlypeMachineController<MonoBehaviour>
{
#region Fields

	[Header("MonoFlypeMachine")]
	[SerializeField, Tooltip("Scene objects activated when their flag is set, and deactivated when it is unset. One per component type.")]
	protected List<MonoBehaviour> flags;

	[Header("Prefabs")]
	[SerializeField, Tooltip("Parent of the instantiated prefabs. If empty, they are created at the root of the scene.")]
	private Transform _transformParentForPrefabs;

	[SerializeField, Tooltip("Prefabs instantiated when their flag is set, and destroyed when it is unset. One per component type.")]
	protected List<MonoBehaviour> flagPrefab;

#endregion

#region CreateTypeMachine

	protected override void CreateFlypeMachine()
	{
		base.CreateFlypeMachine();

		foreach (var flag in flags)
		{
			if (flag != null)
			{
				if (!startFlags.Contains(flag))
				{
					flag.gameObject.SetActive(false);
				}

				FlypeMachine.AddFlag(
					flag,
					enterAction: P =>
					{
						if (flag != null)
						{
							flag.gameObject.SetActive(true);
						}
					},
					exitAction: P =>
					{
						if (flag != null)
						{
							flag.gameObject.SetActive(false);
						}
					});
			}
		}

		foreach (var prefab in flagPrefab)
		{
			if (prefab == null)
			{
				continue;
			}

			MonoBehaviour instance = null;

			FlypeMachine.AddFlag(prefab,
				enterAction: _ =>
				{
					if (instance != null)
					{
						instance.gameObject.SetActive(true);
					}
					else
					{
						instance = Instantiate(prefab, _transformParentForPrefabs);
					}
				},
				exitAction: _ =>
				{
					if (instance != null)
					{
						Destroy(instance.gameObject);

						// Destroy is deferred: do not reuse this instance if the flag is set again this frame
						instance = null;
					}
				}
			);
		}
	}

#endregion

#region DebugLog

#if UNITY_EDITOR || DEBUG

	[Header("Debug")]
	[SerializeField, Tooltip("Tick to apply the two values below to the scene objects once. It unticks itself.")]
	private bool _autoSetActiveFlags;

	[SerializeField, Tooltip("Active value given to the objects that are start flags.")]
	private bool _startFlagActiveValueToSet = true;

	[SerializeField, Tooltip("Active value given to the other objects.")]
	private bool _flagActiveValueToSet;

	protected virtual void OnValidate()
	{
		if (_autoSetActiveFlags)
		{
			_autoSetActiveFlags = false;

			foreach (var flag in flags)
			{
				if (flag != null)
				{
					if (startFlags.Contains(flag))
					{
						flag.gameObject.SetActive(_startFlagActiveValueToSet);
					}
					else
					{
						flag.gameObject.SetActive(_flagActiveValueToSet);
					}
				}
			}
		}
	}

#endif

#endregion DebugLog
}