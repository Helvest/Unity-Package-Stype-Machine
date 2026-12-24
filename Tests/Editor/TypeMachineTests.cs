using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace HFSM.Tests
{
public class TypeMachineTests
{
	private class Foo {}

	private class Bar {}

	[Test]
	public void TypeMachine_AcceptsTypesAndInstances()
	{
		var machine = new TypeMachine();
		machine.AddState(typeof(Foo), new StateBase<Type>());
		machine.AddState(typeof(Bar), onEnter: _ => {});
		machine.OnEnter();

		Assert.AreEqual(typeof(Foo), machine.State);
		Assert.IsTrue(machine.IsState(typeof(Foo)));
		Assert.IsTrue(machine.IsState<Foo>());
		Assert.IsTrue(machine.IsState(new Foo()));

		machine.SetState(typeof(Bar));
		Assert.AreEqual(typeof(Bar), machine.State);

		machine.AddTransition(typeof(Bar), typeof(Foo));
		machine.OnLogic();
		Assert.AreEqual(typeof(Foo), machine.State);

		machine.RemoveState(typeof(Bar));
		Assert.IsNull(machine.GetState(typeof(Bar)));
	}

	[Test]
	public void FlypeMachine_AcceptsTypesAndInstances()
	{
		var machine = new FlypeMachine();
		machine.SetFlag(typeof(Foo));
		Assert.IsTrue(machine.HasFlag<Foo>());
		Assert.IsTrue(machine.HasFlag(typeof(Foo)));
		Assert.IsTrue(machine.HasFlag(new Foo()));

		machine.ReplaceFlags(new Bar());
		CollectionAssert.AreEqual(new[] { typeof(Bar) }, machine.GetFlags());

		machine.ReplaceFlags(new List<Foo> { new() });
		CollectionAssert.AreEqual(new[] { typeof(Foo) }, machine.GetFlags());

		machine.ReplaceFlags(typeof(Foo), typeof(Bar));
		CollectionAssert.AreEqual(new[] { typeof(Foo), typeof(Bar) }, machine.GetFlags());

		machine.UnsetFlags(new List<Foo> { new() });
		machine.UnsetFlags(new[] { new Bar() });
		Assert.IsEmpty(machine.GetFlags());
	}
}
}
