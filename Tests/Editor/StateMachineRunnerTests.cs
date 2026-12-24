using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace HFSM.Tests
{
public class StateMachineRunnerTests
{
	private class Machine : ILogic
	{
		public int count;
		public Action onLogic;

		public void OnLogic()
		{
			count++;
			onLogic?.Invoke();
		}
	}

	private static List<Machine> Fill(StateMachineRunner runner, int count)
	{
		var machines = new List<Machine>();
		for (int i = 0; i < count; i++)
		{
			machines.Add(new());
			Assert.IsTrue(runner.Add(machines[i]));
		}

		return machines;
	}

	[Test]
	public void AddAndRemove()
	{
		var runner = new StateMachineRunner();
		var machines = Fill(runner, 3);

		Assert.IsFalse(runner.Add(machines[0]));
		Assert.IsTrue(runner.Remove(machines[0]));
		Assert.IsFalse(runner.Remove(machines[0]));
		Assert.IsTrue(runner.Remove(machines[2]));
		runner.Run();

		Assert.AreEqual(1, runner.Count);
		CollectionAssert.AreEqual(new[] { 0, 1, 0 }, machines.ConvertAll(m => m.count));
	}

	[Test]
	public void Interval_SpreadsTheMachines()
	{
		var runner = new StateMachineRunner { Interval = 3 };
		var machines = Fill(runner, 7);

		runner.Run();
		Assert.AreEqual(3, machines.FindAll(m => m.count == 1).Count);

		runner.Run();
		runner.Run();
		Assert.IsTrue(machines.TrueForAll(m => m.count == 1));
	}

	[Test]
	public void MachinesCanBeAddedAndRemovedDuringRun()
	{
		var runner = new StateMachineRunner();
		var machines = Fill(runner, 4);
		var added = new Machine();

		machines[1].onLogic = () =>
		{
			machines[1].onLogic = null;
			runner.Remove(machines[0]);
			runner.Remove(machines[1]);
			runner.Remove(machines[3]);
			runner.Add(added);
			runner.Add(machines[0]);
		};

		runner.Run();
		CollectionAssert.AreEqual(new[] { 1, 1, 1, 0 }, machines.ConvertAll(m => m.count));
		Assert.AreEqual(0, added.count);
		Assert.AreEqual(3, runner.Count);

		runner.Run();
		CollectionAssert.AreEqual(new[] { 2, 1, 2, 0 }, machines.ConvertAll(m => m.count));
		Assert.AreEqual(1, added.count);

		Assert.IsTrue(runner.Remove(added));
		Assert.IsTrue(runner.Remove(machines[0]));
		Assert.IsTrue(runner.Remove(machines[2]));
		Assert.AreEqual(0, runner.Count);
	}

	[Test]
	public void Exception_DoesNotStopTheOthers()
	{
		var runner = new StateMachineRunner();
		var machines = Fill(runner, 2);
		machines[0].onLogic = () => throw new InvalidOperationException("test");

		LogAssert.Expect(LogType.Exception, new Regex("test"));
		runner.Run();

		Assert.AreEqual(1, machines[1].count);
	}

	[Test]
	public void Run_DoesNotAllocate()
	{
		var runner = new StateMachineRunner();
		for (int i = 0; i < 10; i++)
		{
			var machine = new StateMachine<int>(0);
			machine.AddTransition(0, 1);
			machine.AddTransition(1, 0);
			machine.OnEnter();
			machine.OnLogic();
			runner.Add(machine);
		}

		Assert.That(() => runner.Run(), Is.Not.AllocatingGCMemory());
	}
}
}