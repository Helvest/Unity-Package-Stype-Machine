using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;

namespace HFSM.Tests
{
public class FlagMachineTests
{
	[Test]
	public void UpdateFlags_CanSetAndUnsetFlags()
	{
		int aCount = 0, bCount = 0, cCount = 0;
		var machine = new FlagMachine<string>();
		machine.AddFlag("a", updateAction: () =>
		{
			aCount++;
			machine.UnsetFlag("a");
			machine.UnsetFlag("b");
			machine.SetFlag("c");
		});
		machine.AddFlag("b", updateAction: () => bCount++);
		machine.AddFlag("c", updateAction: () => cCount++);
		machine.SetFlags(new[] { "a", "b" });

		machine.UpdateFlags();
		machine.UpdateFlags();

		Assert.AreEqual(1, aCount);
		Assert.AreEqual(0, bCount);
		Assert.AreEqual(1, cCount);
	}

	[Test]
	public void ReplaceFlags_OnlyTouchesTheDifferences()
	{
		var log = new List<string>();
		var machine = new FlagMachine<string>();
		foreach (var flag in new[] { "a", "b", "c" })
		{
			machine.AddFlag(flag, f => log.Add("+" + f), f => log.Add("-" + f));
		}

		machine.SetFlags(new[] { "a", "b" });
		log.Clear();
		machine.ReplaceFlags(new[] { "b", "c" });

		CollectionAssert.AreEqual(new[] { "-a", "+c" }, log);
	}

	[Test]
	public void RemovedFlag_StillExitsWhenUnset()
	{
		int exitCount = 0;
		var machine = new FlagMachine<string>();
		machine.AddFlag("a", exitAction: _ => exitCount++);
		machine.SetFlag("a");

		Assert.IsTrue(machine.RemoveFlag("a"));
		Assert.IsFalse(machine.RemoveFlag("a"));
		Assert.IsTrue(machine.HasFlag("a"));
		machine.UnsetAllFlags();
		Assert.AreEqual(1, exitCount);

		LogAssert.Expect(LogType.Warning, "Set Flag - Value [a] not accepted");
		Assert.IsFalse(machine.SetFlag("a"));
	}

	[Test]
	public void TogglingAndUpdatingFlags_DoesNotAllocate()
	{
		var machine = new FlagMachine<string>(true);

		void Toggle()
		{
			machine.SetFlag("a");
			machine.SetFlag("b");
			machine.UpdateFlags();
			machine.UnsetAllFlags();
		}

		Toggle();
		Assert.That(Toggle, Is.Not.AllocatingGCMemory());
	}
}
}
