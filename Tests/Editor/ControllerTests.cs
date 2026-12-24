using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HFSM.Tests
{
public class ControllerTests
{
	[TestCase(true)]
	[TestCase(false)]
	public void Controller_AppliesItsOptions(bool value)
	{
		var gameObject = new GameObject();
		try
		{
			var controller = gameObject.AddComponent<Controller>();
			controller.Run(value);

			Assert.AreEqual(value, controller.StateMachine.acceptStatesNotIncluded);
			Assert.AreEqual(value, controller.StateMachine.canReenterSameState);
			Assert.AreEqual("start", controller.StateMachine.State);
		}
		finally
		{
			Object.DestroyImmediate(gameObject);
		}
	}

	[TestCase(true)]
	[TestCase(false)]
	public void TypeController_AppliesItsOptions(bool value)
	{
		var gameObject = new GameObject();
		try
		{
			var controller = gameObject.AddComponent<TypeController>();
			controller.Run(value);

			Assert.AreEqual(value, controller.TypeMachine.acceptStatesNotIncluded);
			Assert.AreEqual(value, controller.TypeMachine.canReenterSameState);
			Assert.AreEqual(typeof(string), controller.State);
		}
		finally
		{
			Object.DestroyImmediate(gameObject);
		}
	}

	// Expected number of entries after Awake, OnEnable, Start and a second OnEnable
	[TestCase(StartMode.Awake, 1, 1, 1, 1)]
	[TestCase(StartMode.OnEnable, 0, 1, 1, 2)]
	[TestCase(StartMode.Start, 0, 0, 1, 1)]
	public void Controllers_FollowTheirStartMode(StartMode mode, params int[] expected)
	{
		var gameObject = new GameObject();
		try
		{
			CollectionAssert.AreEqual(expected, gameObject.AddComponent<Controller>().CountEntries(mode));
			CollectionAssert.AreEqual(expected, gameObject.AddComponent<TypeController>().CountEntries(mode));
			CollectionAssert.AreEqual(expected, gameObject.AddComponent<FlagController>().CountEntries(mode));
		}
		finally
		{
			Object.DestroyImmediate(gameObject);
		}
	}

	private class FlagController : FlagMachineController<string>
	{
		private int _enterCount;

		protected override void CreateFlagMachine()
		{
			base.CreateFlagMachine();
			FlagMachine.AddFlag("start", enterAction: _ => _enterCount++);
		}

		public int[] CountEntries(StartMode mode)
		{
			startMode = mode;
			canReenterSameFlag = true;
			startFlags = new() { "start" };

			var counts = new int[4];
			Awake();
			counts[0] = _enterCount;
			OnEnable();
			counts[1] = _enterCount;
			Start();
			counts[2] = _enterCount;
			OnEnable();
			counts[3] = _enterCount;
			return counts;
		}
	}

	private class TypeController : TypeMachineController<string>
	{
		private int _enterCount;

		protected override void CreateTypeMachine()
		{
			base.CreateTypeMachine();
			TypeMachine.AddState(typeof(string), new State<System.Type>(onEnter: _ => _enterCount++));
		}

		public int[] CountEntries(StartMode mode)
		{
			startMode = mode;
			startState = "start";

			var counts = new int[4];
			Awake();
			counts[0] = _enterCount;
			OnEnable();
			counts[1] = _enterCount;
			Start();
			counts[2] = _enterCount;
			OnEnable();
			counts[3] = _enterCount;
			return counts;
		}

		public void Run(bool value)
		{
			acceptValuesNotIncluded = canReenterSameState = value;
			startState = "start";
			Awake();
			Start();
		}
	}

	private class Controller : StateMachineController<string>
	{
		private int _enterCount;

		protected override void CreateStateMachine()
		{
			base.CreateStateMachine();
			StateMachine.AddState("start", new State<string>(onEnter: _ => _enterCount++));
		}

		public int[] CountEntries(StartMode mode)
		{
			startMode = mode;
			startState = "start";

			var counts = new int[4];
			Awake();
			counts[0] = _enterCount;
			OnEnable();
			counts[1] = _enterCount;
			Start();
			counts[2] = _enterCount;
			OnEnable();
			counts[3] = _enterCount;
			return counts;
		}

		public void Run(bool value)
		{
			acceptValuesNotIncluded = canReenterSameState = value;
			startState = "start";
			Awake();
			Start();
		}
	}

	[Test]
	public void PrefabState_IsInstantiatedAgainWhenReentered()
	{
		// Destroy is not allowed in Edit Mode: the old instance stays, but it must not be reused
		LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));

		var prefab = new GameObject().AddComponent<Marker>();
		var typeMachine = new GameObject().AddComponent<PrefabTypeMachine>();
		var flypeMachine = new GameObject().AddComponent<PrefabFlypeMachine>();
		try
		{
			typeMachine.Run(prefab);
			typeMachine.SetState(prefab);
			Assert.AreEqual(2, CountInstances());

			LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
			flypeMachine.Run(prefab);
			flypeMachine.SetFlag(prefab);
			flypeMachine.UnsetFlag<Marker>();
			flypeMachine.SetFlag(prefab);
			Assert.AreEqual(4, CountInstances());
		}
		finally
		{
			foreach (var marker in Resources.FindObjectsOfTypeAll<Marker>())
			{
				Object.DestroyImmediate(marker.gameObject);
			}

			Object.DestroyImmediate(typeMachine.gameObject);
			Object.DestroyImmediate(flypeMachine.gameObject);
		}
	}

	private static int CountInstances() => Resources.FindObjectsOfTypeAll<Marker>().Length - 1;

	private class Marker : MonoBehaviour {}

	private class PrefabTypeMachine : MonoTypeMachine
	{
		public void Run(MonoBehaviour prefab)
		{
			states = new();
			statesPrefab = new() { prefab };
			startState = prefab;
			Awake();
			Start();
		}
	}

	private class PrefabFlypeMachine : MonoFlypeMachine
	{
		public void Run(MonoBehaviour prefab)
		{
			flags = new();
			flagPrefab = new() { prefab };
			startFlags = new();
			Awake();
		}
	}
}
}
