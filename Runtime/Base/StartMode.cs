namespace HFSM
{
/// <summary>
/// The Unity message in which a controller enters its start state
/// </summary>
public enum StartMode
{
	/// <summary>Once, before the Awake of most other objects</summary>
	Awake,
	/// <summary>Each time the component is enabled</summary>
	OnEnable,
	/// <summary>Once, after the Awake and OnEnable of the objects of the scene</summary>
	Start
}
}
