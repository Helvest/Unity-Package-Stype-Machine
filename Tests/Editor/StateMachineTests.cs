using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace HFSM.Tests
{
public class StateMachineTests
{
	private int _enterCount;
	private int _exitCount;

	private StateMachine<string> Create(bool accept, bool reenter)
	{
		_enterCount = _exitCount = 0;

		var machine = new StateMachine<string> { acceptStatesNotIncluded = accept, canReenterSameState = reenter };
		machine.AddState("a", new State<string, string>(_ => _enterCount++, null, _ => _exitCount++));
		machine.AddState("b");
		machine.OnEnter();
		return machine;
	}

	private static StateMachine<string> CreateAbc()
	{
		var machine = new StateMachine<string>();
		machine.AddState("a");
		machine.AddState("b");
		machine.AddState("c");
		return machine;
	}

	[Test]
	public void Defaults_AcceptUnknownStatesAndReentry()
	{
		var machine = new StateMachine<string>();

		Assert.IsTrue(machine.acceptStatesNotIncluded);
		Assert.IsTrue(machine.canReenterSameState);
	}

	[TestCase(true, 2, 1)]
	[TestCase(false, 1, 0)]
	public void CanReenterSameState(bool reenter, int enterCount, int exitCount)
	{
		var machine = Create(true, reenter);
		machine.RequestStateChange("a");

		Assert.AreEqual("a", machine.State);
		Assert.AreEqual(enterCount, _enterCount);
		Assert.AreEqual(exitCount, _exitCount);
	}

	[Test]
	public void UnknownState_IsAddedWhenAccepted()
	{
		var machine = Create(true, true);
		machine.State = "unknown";

		Assert.AreEqual("unknown", machine.State);
	}

	[Test]
	public void UnknownState_IsRefusedWithoutLeavingTheActiveState()
	{
		var machine = Create(false, true);

		LogAssert.Expect(LogType.Warning, "Set State - Value [unknown] not accepted");
		machine.State = "unknown";

		Assert.AreEqual("a", machine.State);
		Assert.AreEqual(0, _exitCount);
		Assert.IsFalse(machine.TryGetState("unknown", out _));

		machine.State = "b";
		Assert.AreEqual("b", machine.State);
	}

	[Test]
	public void StartState_IsAlwaysAccepted()
	{
		var machine = new StateMachine<string>("start") { acceptStatesNotIncluded = false };
		machine.OnEnter();

		Assert.AreEqual("start", machine.State);
	}

	[Test]
	public void RefusedTransition_DoesNotBlockTheNextOne()
	{
		var machine = Create(true, false);
		machine.AddTransition("a", "a");
		machine.AddTransition("a", "b");
		machine.OnLogic();

		Assert.AreEqual("b", machine.State);
	}

	[Test]
	public void ForcedChange_CancelsThePendingOne()
	{
		var machine = CreateAbc();
		machine.GetState("a").canExit = false;
		machine.OnEnter();

		machine.RequestStateChange("b");
		machine.RequestStateChange("c", true);
		machine.StateCanExit();

		Assert.AreEqual("c", machine.State);
	}

	[Test]
	public void OnLogic_DoesOneTransitionAtMost()
	{
		var machine = CreateAbc();
		machine.AddTransitionFromAny("b", _ => machine.IsState("a"));
		machine.AddTransition("b", "c");
		machine.OnEnter();

		machine.OnLogic();
		Assert.AreEqual("b", machine.State);

		machine.OnLogic();
		Assert.AreEqual("c", machine.State);
	}

	[Test]
	public void TransitionAddedToTheActiveState_IsUsed()
	{
		var machine = CreateAbc();
		machine.OnEnter();
		machine.AddTransition("a", "b");
		machine.OnLogic();

		Assert.AreEqual("b", machine.State);
	}

	[Test]
	public void FirstStateAdded_IsTheStartState_EvenAfterTransitions()
	{
		var machine = new StateMachine<string>();
		machine.AddTransition("b", "a");
		machine.AddState("a");
		machine.AddState("b");
		machine.OnEnter();

		Assert.AreEqual("a", machine.State);
	}

	[Test]
	public void NotRunning_DoesNotThrow()
	{
		var machine = CreateAbc();
		machine.OnLogic();
		machine.Trigger("t");
		Assert.IsNull(machine.ActiveState);

		machine.RequestStateChange("b");
		Assert.AreEqual("b", machine.State);

		machine.OnExit();
		machine.OnLogic();
		Assert.IsNull(machine.ActiveState);
	}

	[Test]
	public void RemovedState_LosesItsTransitionsAndCanBeAddedAgain()
	{
		var machine = CreateAbc();
		machine.AddTransition("a", "b");
		machine.AddTransition("b", "c");
		machine.RemoveState("b");
		Assert.IsFalse(machine.TryGetState("b", out _));

		var added = new StateBase<string>();
		machine.AddState("b", added);
		machine.OnEnter();
		machine.OnLogic();
		machine.OnLogic();

		Assert.AreSame(added, machine.ActiveState);
	}

	[Test]
	public void Trigger_ChecksAnyThenActiveThenSubMachine()
	{
		var sub = new StateMachine<string>();
		sub.AddState("x");
		sub.AddState("y");
		sub.AddTriggerTransition("sub", "x", "y");

		var machine = new StateMachine<string>();
		machine.AddState("a", sub);
		machine.AddState("b");
		machine.AddTriggerTransition("next", "a", "b");
		machine.AddTriggerTransitionFromAny("reset", "a");
		machine.OnEnter();

		machine.Trigger("sub");
		Assert.AreEqual("y", sub.State);
		Assert.IsTrue(machine.TriggerLocally("next"));
		Assert.AreEqual("b", machine.State);
		machine.Trigger("reset");
		Assert.AreEqual("a", machine.State);
	}

	[Test]
	public void TwoWayTransition_GoesBack()
	{
		bool forward = true;
		var machine = CreateAbc();
		machine.AddTwoWayTransition("a", "b", _ => forward);
		machine.OnEnter();

		machine.OnLogic();
		Assert.AreEqual("b", machine.State);

		forward = false;
		machine.OnLogic();
		Assert.AreEqual("a", machine.State);
	}

	[Test]
	public void StateChangedDuringOnEnter_IsKept()
	{
		var machine = new StateMachine<string>();
		machine.AddState("a", onEnter: _ => machine.State = "b");
		machine.AddState("b");
		machine.OnEnter();

		Assert.AreEqual("b", machine.State);
	}

	[Test]
	public void RefusedTransition_WarnsOnce()
	{
		var machine = Create(false, true);
		machine.AddTransition("a", "unknown");

		LogAssert.Expect(LogType.Warning, "Set State - Value [unknown] not accepted");
		machine.OnLogic();
		machine.OnLogic();

		LogAssert.NoUnexpectedReceived();
		Assert.AreEqual("a", machine.State);
	}

	[Test]
	public void OnLogic_DoesNotAllocate()
	{
		var machine = CreateAbc();
		machine.AddTransitionFromAny("c", _ => false);
		machine.AddTransition("a", "b");
		machine.AddTransition("b", "a");
		machine.OnEnter();
		machine.OnLogic();

		Assert.That(() => machine.OnLogic(), Is.Not.AllocatingGCMemory());
	}
}
}
