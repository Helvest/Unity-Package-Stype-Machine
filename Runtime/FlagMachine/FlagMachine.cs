using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Pool;

namespace HFSM
{
public class FlagMachine<TStateId>
{
#region Nested Types

	/// <summary>
	/// The slot of a flag. It is kept once created, so that toggling a flag does not allocate.
	/// </summary>
	private class FlagHandler
	{
		public readonly TStateId flag;

		public bool isIncluded;

		// Position in _activeHandlers, or -1
		public int activeIndex = -1;

		public bool IsActive => activeIndex >= 0;

		// Id of the last ReplaceFlags call that listed this flag
		public int replaceId;

		public Action<TStateId> enterFlag;
		public Action updateFlag;
		public Action<TStateId> exitFlag;

		public FlagHandler(TStateId flag)
		{
			this.flag = flag;
		}

		/// <summary>
		/// A flag removed while active keeps its callbacks until it is unset
		/// </summary>
		public void ReleaseIfUnused()
		{
			if (!isIncluded && !IsActive)
			{
				enterFlag = null;
				updateFlag = null;
				exitFlag = null;
			}
		}
	}

#endregion

#region Fields

	public bool acceptFlagsNotIncluded;

	public bool canReenterSameFlag;

	private readonly Dictionary<TStateId, FlagHandler> _handlers = new();
	private List<FlagHandler> _activeHandlers = new();

	// Same order as _activeHandlers
	private readonly List<TStateId> _activeFlags = new();

	// The list being iterated by UpdateFlags. If it is _activeHandlers, it is copied before any change.
	private List<FlagHandler> _iteratedHandlers;

	private int _replaceId;

#if UNITY_EDITOR || DEBUG
	public bool useDebug = false;
#endif

#endregion

#region Constructor

	public FlagMachine(bool acceptFlagsNotIncluded = false, bool canReenterSameFlag = false)
	{
		this.acceptFlagsNotIncluded = acceptFlagsNotIncluded;
		this.canReenterSameFlag = canReenterSameFlag;
	}

#endregion

#region Has Flags

	public bool HasFlag(TStateId flag)
	{
		return flag != null && _handlers.TryGetValue(flag, out var handler) && handler.IsActive;
	}

	public bool HasFlags(params TStateId[] flags)
	{
		foreach (var flag in flags)
		{
			if (!HasFlag(flag))
			{
				return false;
			}
		}

		return true;
	}

	public bool HasFlags(IEnumerable<TStateId> flags)
	{
		foreach (var flag in flags)
		{
			if (!HasFlag(flag))
			{
				return false;
			}
		}

		return true;
	}

#endregion

#region Get Flags

	/// <returns>A new list of the active flags</returns>
	public List<TStateId> GetFlags()
	{
		int count = _activeFlags.Count;
		var flags = new List<TStateId>(count);

		// Faster than a bulk copy for the few flags a machine usually has
		for (int i = 0; i < count; i++)
		{
			flags.Add(_activeFlags[i]);
		}

		return flags;
	}

	/// <summary>
	/// Adds the active flags to an existing list, without allocating a new one
	/// </summary>
	public void GetFlags(List<TStateId> results)
	{
		results.AddRange(_activeFlags);
	}

#endregion

#region Set Flags

	public bool SetFlag(TStateId value)
	{
		if (value == null)
		{
			return false;
		}

		if (!_handlers.TryGetValue(value, out var handler) && acceptFlagsNotIncluded)
		{
			handler = CreateHandler(value);
		}

		return SetFlag(value, handler);
	}

	/// <param name="value">The flag</param>
	/// <param name="handler">The handler of the flag, null if it has none</param>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private bool SetFlag(TStateId value, FlagHandler handler)
	{
		bool isActive = handler != null && handler.IsActive;

		if (isActive && !canReenterSameFlag)
		{
			return true;
		}

		if (!acceptFlagsNotIncluded && (handler == null || !handler.isIncluded))
		{
			Debug.LogWarning("Set Flag - Value [" + value + "] not accepted");
			return false;
		}

#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("Set Flag " + value);
		}
#endif

		if (!isActive)
		{
			if (_iteratedHandlers == _activeHandlers)
			{
				CopyIteratedHandlers();
			}

			handler.activeIndex = _activeHandlers.Count;
			_activeHandlers.Add(handler);
			_activeFlags.Add(value);
		}

		handler.enterFlag?.Invoke(value);

		return true;
	}

	public void SetFlags(IEnumerable<TStateId> flags)
	{
		foreach (var flag in flags)
		{
			SetFlag(flag);
		}
	}

#endregion

#region Unset Flags

	public bool UnsetFlag(TStateId value)
	{
		return _handlers.TryGetValue(value, out var handler) && UnsetFlag(handler);
	}

	private bool UnsetFlag(FlagHandler handler)
	{
		if (!handler.IsActive)
		{
			return false;
		}

#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("Unset Flag " + handler.flag);
		}
#endif

		if (_iteratedHandlers == _activeHandlers)
		{
			CopyIteratedHandlers();
		}

		int index = handler.activeIndex;
		int lastIndex = _activeHandlers.Count - 1;

		// The last active flag takes the free place, to avoid shifting the lists
		if (index != lastIndex)
		{
			var last = _activeHandlers[lastIndex];
			_activeHandlers[index] = last;
			_activeFlags[index] = last.flag;
			last.activeIndex = index;
		}

		_activeHandlers.RemoveAt(lastIndex);
		_activeFlags.RemoveAt(lastIndex);
		handler.activeIndex = -1;

		handler.exitFlag?.Invoke(handler.flag);
		handler.ReleaseIfUnused();

		return true;
	}

	public void UnsetFlags(params TStateId[] flags)
	{
		foreach (var flag in flags)
		{
			UnsetFlag(flag);
		}
	}

	public void UnsetFlags(IEnumerable<TStateId> flags)
	{
		foreach (var flag in flags)
		{
			UnsetFlag(flag);
		}
	}

	public void UnsetAllFlags()
	{
		if (_activeHandlers.Count == 0)
		{
			return;
		}

		var handlers = ListPool<FlagHandler>.Get();
		handlers.AddRange(_activeHandlers);

		int count = handlers.Count;

		for (int i = 0; i < count; i++)
		{
			UnsetFlag(handlers[i]);
		}

		ListPool<FlagHandler>.Release(handlers);
	}

#endregion

#region Replace Flags

	/// <summary>
	/// Unsets the active flags that are not in <c>flags</c>, then sets the missing ones.
	/// Flags that stay active are not entered again.
	/// </summary>
	public void ReplaceFlags(IEnumerable<TStateId> flags)
	{
		using (ListPool<FlagHandler>.Get(out var handlers))
		{
			_replaceId++;

			foreach (var flag in flags)
			{
				if (flag == null)
				{
					continue;
				}

				if (!_handlers.TryGetValue(flag, out var handler))
				{
					handler = CreateHandler(flag);
				}

				handler.replaceId = _replaceId;

				if (!handler.IsActive)
				{
					handlers.Add(handler);
				}
			}

			// The handlers to set come first, then the ones to unset.
			// All are listed before any callback runs, as callbacks can change the flags.
			int newCount = handlers.Count;

			for (int i = 0; i < _activeHandlers.Count; i++)
			{
				if (_activeHandlers[i].replaceId != _replaceId)
				{
					handlers.Add(_activeHandlers[i]);
				}
			}

			for (int i = newCount; i < handlers.Count; i++)
			{
				UnsetFlag(handlers[i]);
			}

			for (int i = 0; i < newCount; i++)
			{
				if (!handlers[i].IsActive)
				{
					SetFlag(handlers[i].flag, handlers[i]);
				}
			}
		}
	}

#endregion

#region Add Flags

	private FlagHandler CreateHandler(TStateId flag)
	{
		var handler = new FlagHandler(flag);
		_handlers.Add(flag, handler);
		return handler;
	}

	public void AddFlag(TStateId flag, Action<TStateId> enterAction = default, Action<TStateId> exitAction = default,
		Action updateAction = default)
	{
#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("Add Flag: " + flag
			                       + "\nEnter: " + GetActionName(enterAction)
			                       + "\nExit: " + GetActionName(exitAction)
			                       + "\nUpdate: " + GetActionName(updateAction));
		}
#endif

		if (!_handlers.TryGetValue(flag, out var handler))
		{
			handler = CreateHandler(flag);
		}

		handler.isIncluded = true;
		handler.enterFlag = enterAction;
		handler.exitFlag = exitAction;
		handler.updateFlag = updateAction;
	}

#if UNITY_EDITOR || DEBUG
	private static string GetActionName(Delegate action)
	{
		return action != null ? $"{action.Method.ReflectedType}.{action.Method.Name}()" : "null";
	}
#endif

#endregion

#region Remove Flags

	/// <summary>
	/// Removes a flag from the accepted ones. If it is active, it stays so until it is unset.
	/// </summary>
	public bool RemoveFlag(TStateId flag)
	{
#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("Remove Flag: " + flag);
		}
#endif

		if (!_handlers.TryGetValue(flag, out var handler) || !handler.isIncluded)
		{
			return false;
		}

		handler.isIncluded = false;
		handler.ReleaseIfUnused();
		return true;
	}

	/// <summary>
	/// Unsets, then removes all the flags
	/// </summary>
	public void RemoveAllFlags()
	{
#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("Remove All Flags");
		}
#endif

		UnsetAllFlags();

		foreach (var handler in _handlers.Values)
		{
			handler.isIncluded = false;
			handler.ReleaseIfUnused();
		}
	}

#endregion

#region Update Flags

	/// <summary>
	/// Runs the update callback of the active flags.
	/// A flag set by one of these callbacks is updated from the next call.
	/// </summary>
	public void UpdateFlags()
	{
		var handlers = _activeHandlers;
		var previous = _iteratedHandlers;
		_iteratedHandlers = handlers;

		// This list cannot change during the loop
		int count = handlers.Count;

		for (int i = 0; i < count; i++)
		{
			var handler = handlers[i];

			if (handler.IsActive)
			{
				handler.updateFlag?.Invoke();
			}
		}

		// Not in a finally: if a callback throws, the only effect is one extra copy later
		_iteratedHandlers = previous;

		// A callback changed the flags: this list was replaced by a copy
		if (handlers != _activeHandlers && handlers != previous)
		{
			ListPool<FlagHandler>.Release(handlers);
		}
	}

	private void CopyIteratedHandlers()
	{
		_activeHandlers = ListPool<FlagHandler>.Get();
		_activeHandlers.AddRange(_iteratedHandlers);
	}

#endregion
}
}