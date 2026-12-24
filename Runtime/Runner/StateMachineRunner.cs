using System;
using System.Collections.Generic;
using UnityEngine;

namespace HFSM
{
/// <summary>
/// Optional: runs the logic of many state machines from a single call, which avoids one Unity
/// message (Update, FixedUpdate...) per object. The machines are run in no guaranteed order.
/// </summary>
public class StateMachineRunner
{
#region Fields

	private readonly List<ILogic> _machines;
	private readonly Dictionary<ILogic, int> _indices;

	private int _interval = 1;
	private int _offset;
	private bool _isRunning;
	private bool _hasEmptySlots;

	/// <summary>
	/// Number of calls to Run needed to run every machine once. 1 runs them all on each call,
	/// 4 runs a quarter of them on each call.
	/// </summary>
	public int Interval
	{
		get => _interval;
		set => _interval = Math.Max(1, value);
	}

	public int Count => _indices.Count;

#endregion

#region Init

	/// <param name="capacity">The expected number of machines</param>
	public StateMachineRunner(int capacity = 0)
	{
		_machines = new(capacity);
		_indices = new(capacity);
	}

#endregion

#region Add Remove

	/// <summary>
	/// Adds a machine. OnEnter and OnExit are still up to the caller.
	/// If it is added during Run, it runs from the next call.
	/// </summary>
	/// <returns>False if it was already added</returns>
	public bool Add(ILogic machine)
	{
		if (!_indices.TryAdd(machine, _machines.Count))
		{
			return false;
		}

		_machines.Add(machine);
		return true;
	}

	/// <returns>False if it was not added</returns>
	public bool Remove(ILogic machine)
	{
		if (!_indices.Remove(machine, out int index))
		{
			return false;
		}

		if (_isRunning)
		{
			// Moving machines now could run one twice, or not at all
			_machines[index] = null;
			_hasEmptySlots = true;
		}
		else
		{
			RemoveSlot(index);
		}

		return true;
	}

	private void RemoveSlot(int index)
	{
		int lastIndex = _machines.Count - 1;

		if (index != lastIndex)
		{
			var last = _machines[lastIndex];
			_machines[index] = last;
			_indices[last] = index;
		}

		_machines.RemoveAt(lastIndex);
	}

#endregion

#region Run

	/// <summary>
	/// Runs one logic step of the machines. An exception in one of them does not stop the others.
	/// </summary>
	public void Run()
	{
		if (_isRunning)
		{
			throw new InvalidOperationException("Run cannot be called by a machine that it is running");
		}

		_isRunning = true;

		int interval = _interval;
		int count = _machines.Count;

		_offset %= interval;

		for (int i = _offset; i < count; i += interval)
		{
			try
			{
				_machines[i]?.OnLogic();
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}

		_offset++;
		_isRunning = false;

		if (_hasEmptySlots)
		{
			_hasEmptySlots = false;

			// Backwards, so that the last slot is never an empty one when it is moved
			for (int i = _machines.Count - 1; i >= 0; i--)
			{
				if (_machines[i] == null)
				{
					RemoveSlot(i);
				}
			}
		}
	}

#endregion
}
}