namespace HFSM
{
/// <summary>
/// What a <c>StateMachineRunner</c> can run. Implemented by every state and state machine,
/// whatever their generic parameters.
/// </summary>
public interface ILogic
{
	void OnLogic();
}
}