using UnityEngine;

namespace HFSM
{
/// <summary>
/// Optional: calls a <c>StateMachineRunner</c> from the chosen Unity message
/// </summary>
public class MonoStateMachineRunner : MonoBehaviour
{
	public enum RunMode
	{
		Update,
		FixedUpdate,
		LateUpdate
	}

#region Fields

	[SerializeField, Tooltip("The Unity message that runs the machines. Use FixedUpdate for physics objects.")]
	protected RunMode runMode;

	[SerializeField, Min(1), Tooltip("Number of calls needed to run every machine once. 1 runs them all on each call.")]
	protected int interval = 1;

	public StateMachineRunner Runner { get; } = new();

#endregion

#region Run

	protected virtual void Update() => TryRun(RunMode.Update);

	protected virtual void FixedUpdate() => TryRun(RunMode.FixedUpdate);

	protected virtual void LateUpdate() => TryRun(RunMode.LateUpdate);

	private void TryRun(RunMode current)
	{
		if (runMode == current)
		{
			Runner.Interval = interval;
			Runner.Run();
		}
	}

#endregion
}
}