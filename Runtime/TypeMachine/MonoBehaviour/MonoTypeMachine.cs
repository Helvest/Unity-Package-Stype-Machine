using System;
using System.Collections.Generic;
using UnityEngine;

namespace HFSM
{
[DefaultExecutionOrder(-9999)]
public class MonoTypeMachine : TypeMachineController<MonoBehaviour>
{
#region Fields

	[Header("MonoTypeMachine")]
	[SerializeField, Tooltip("Scene objects activated when their state is entered, and deactivated when it is exited. One per component type.")]
	protected List<MonoBehaviour> states;

	[Header("Prefabs")]
	[SerializeField, Tooltip("Parent of the instantiated prefabs. If empty, they are created at the root of the scene.")]
	private Transform _transformParentForPrefabs;

	[SerializeField, Tooltip("Prefabs instantiated when their state is entered, and destroyed when it is exited. One per component type.")]
	protected List<MonoBehaviour> statesPrefab;

#endregion

#region CreateTypeMachine

	protected override void CreateTypeMachine()
	{
		base.CreateTypeMachine();

		foreach (var state in states)
		{
			if (state != null)
			{
				state.gameObject.SetActive(false);

				TypeMachine.AddState(
					state, new State<Type>(
						onEnter: P => state.gameObject.SetActive(true),
						onExit: P => state.gameObject.SetActive(false)
					));
			}
		}

		foreach (var prefab in statesPrefab)
		{
			if (prefab == null)
			{
				continue;
			}

			MonoBehaviour instance = null;

			TypeMachine.AddState(prefab,
				onEnter: _ => instance = Instantiate(prefab, _transformParentForPrefabs),
				onExit: _ =>
				{
					if (instance != null)
					{
						Destroy(instance.gameObject);
					}
				}
			);
		}
	}

#endregion
}
}