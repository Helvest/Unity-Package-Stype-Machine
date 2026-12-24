using System.Threading.Tasks;
using NUnit.Framework;

namespace HFSM.Tests
{
public class StateAndTransitionTests
{
	[Test]
	public void CanExitFalse_KeepsTheChangePending()
	{
		var states = new StateBase<string>[]
		{
			new(),
			new State<string, string>(),
			new StateMachine<string>("sub"),
			new StateWrapper<string, string>().Wrap(new State<string, string> { canExit = false })
		};

		foreach (var state in states)
		{
			state.canExit = state is StateWrapper<string, string>.WrappedState;

			var machine = new StateMachine<string>();
			machine.AddState("a", state);
			machine.OnEnter();

			machine.RequestStateChange("b");
			Assert.AreEqual("a", machine.State, state.ToString());

			machine.StateCanExit();
			Assert.AreEqual("b", machine.State, state.ToString());
		}
	}

	[Test]
	public void CanExitCallback_IsAsked()
	{
		bool canExit = false;
		var machine = new StateMachine<string>();
		machine.AddState("a", canExit: _ => canExit);
		machine.OnEnter();

		machine.RequestStateChange("b");
		Assert.AreEqual("a", machine.State);

		canExit = true;
		machine.RequestStateChange("b");
		Assert.AreEqual("b", machine.State);
	}

	[Test]
	public void TransitionWrapper_InitialisesTheWrappedTransition()
	{
		var transition = new InitTransition();
		var machine = new StateMachine<string>();
		machine.AddTransition(new TransitionWrapper<string>().Wrap(transition));

		Assert.AreEqual(1, transition.initCount);
	}

	private class InitTransition : TransitionBase<string>
	{
		public int initCount;

		public InitTransition() : base("a", "b") {}

		public override void Init() => initCount++;
	}

	[Test]
	[Timeout(5000)]
	public void AsyncState_DoesNotBlockWhenTheTaskIsCompleted()
	{
		int count = 0;
		var state = new AsyncState<string, string>(onLogicAsync: _ =>
		{
			count++;
			return Task.CompletedTask;
		});
		state.OnEnter();
		state.OnLogic();
		state.OnExit();
		Assert.AreEqual(1, count);

		var empty = new AsyncState<string, string>();
		empty.OnEnter();
		empty.OnLogic();
		empty.OnExit();
	}
}
}
