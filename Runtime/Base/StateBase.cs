namespace HFSM
{
/// <summary>
/// The base class of all states
/// </summary>
public class StateBase<TStateId> : ILogic
{
#region Fields

	/// <summary>
	/// If false, state changes stay pending until the state can exit, unless they are forced
	/// </summary>
	public bool canExit = true;

	public TStateId name;

#endregion

#region Init

	/// <summary>
	/// Initialises a new instance of the BaseState class
	/// </summary>
	public StateBase() {}

	/// <summary>
	/// Called to initialise the state, after values like name, mono and fsm have been set
	/// </summary>
	public virtual void Init() {}

#endregion

#region StateMethods

	/// <summary>
	/// Called when the state machine transitions to this state (enters this state)
	/// </summary>
	public virtual void OnEnter() {}

	/// <summary>
	/// Called while this state is active
	/// </summary>
	public virtual void OnLogic() {}

	/// <summary>
	/// Called when the state machine transitions from this state to another state (exits this state)
	/// </summary>
	public virtual void OnExit() {}

	/// <summary>
	/// Called when a state change is requested, unless it is forced. If it returns false, the change
	/// stays pending until <c>StateCanExit</c> is called on the state machine.
	/// </summary>
	/// <returns>True if the state can exit now</returns>
	public virtual bool OnExitRequest() => canExit;

#endregion
}

public class StateBase : StateBase<string> {}
}