using System;

namespace HFSM
{
public static class TypeMachineShortcuts
{
	/// <summary>
	/// Shortcut method for adding a regular state, identified by a Type or by the type of an instance.
	/// The transition shortcuts are in <c>StateMachineShortcuts</c>.
	/// </summary>
	public static State<Type, TEvent> AddState<TOwnId, TEvent, T>(
		this StateMachine<TOwnId, Type, TEvent> fsm,
		T instance,
		Action<State<Type, TEvent>> onEnter = null,
		Action<State<Type, TEvent>> onLogic = null,
		Action<State<Type, TEvent>> onExit = null,
		Func<State<Type, TEvent>, bool> canExit = null)
	{
		return StateMachineShortcuts.AddState(
			fsm, TypeUtility.GetTypeId(instance), onEnter, onLogic, onExit, canExit);
	}
}
}