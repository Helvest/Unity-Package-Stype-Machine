using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace HFSM
{
/// <summary>
/// A FlagMachine whose flags are types. Methods taking an instance use its type,
/// and also accept a Type directly.
/// </summary>
[Serializable]
public class FlypeMachine : FlagMachine<Type>
{
#region Constructor

	public FlypeMachine(bool acceptFlagsNotIncluded = true, bool canReenterSameFlag = false) :
		base(acceptFlagsNotIncluded, canReenterSameFlag) {}

#endregion

#region Has Flag

	public bool HasFlag<t>()
	{
		return base.HasFlag(typeof(t));
	}

	public bool HasFlag<t>(t instance)
	{
		return base.HasFlag(TypeUtility.GetTypeId(instance));
	}

#endregion

#region Set Flags

	public void SetFlag<t>()
	{
		base.SetFlag(typeof(t));
	}

	public void SetFlag<t>(t instance)
	{
		base.SetFlag(TypeUtility.GetTypeId(instance));
	}

	public void SetFlags<t>(IEnumerable<t> instances)
	{
		foreach (var instance in instances)
		{
			base.SetFlag(TypeUtility.GetTypeId(instance));
		}
	}

#endregion

#region Unset Flags

	public void UnsetFlag<t>()
	{
		base.UnsetFlag(typeof(t));
	}

	// Not generic: with "params t[]", a List<Foo> would be seen as a single instance
	public void UnsetFlags(params object[] instances)
	{
		UnsetFlags((IEnumerable<object>)instances);
	}

	public void UnsetFlags(IEnumerable<object> instances)
	{
		foreach (var instance in instances)
		{
			base.UnsetFlag(TypeUtility.GetTypeId(instance));
		}
	}

#endregion

#region Replace Flags

	public void ReplaceFlags(params object[] instances)
	{
		ReplaceFlags((IEnumerable<object>)instances);
	}

	public void ReplaceFlags(IEnumerable<object> instances)
	{
		using (ListPool<Type>.Get(out var types))
		{
			foreach (var instance in instances)
			{
				types.Add(TypeUtility.GetTypeId(instance));
			}

			base.ReplaceFlags(types);
		}
	}

#endregion

#region Add Flag

	public void AddFlag<t>(Action<Type> enterAction = default, Action<Type> exitAction = default,
		Action updateAction = default)
	{
		base.AddFlag(typeof(t), enterAction, exitAction, updateAction);
	}

	public void AddFlag<t>(t instance, Action<Type> enterAction = default, Action<Type> exitAction = default,
		Action updateAction = default)
	{
		base.AddFlag(TypeUtility.GetTypeId(instance), enterAction, exitAction, updateAction);
	}

#endregion

#region Remove Flag

	public void RemoveFlag<t>()
	{
		base.RemoveFlag(typeof(t));
	}

	public void RemoveFlag<t>(t instance)
	{
		base.RemoveFlag(TypeUtility.GetTypeId(instance));
	}

#endregion
}
}