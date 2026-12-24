using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

/**
 * Hierarchical finite state machine for Unity
 * by Helvest
 */

namespace HFSM
{
/// <summary>
/// A finite state machine that can also be used as a state of a parent state machine to create
/// a hierarchy (-> hierarchical state machine)
/// </summary>
public class StateMachine<TOwnId, TStateId, TEvent> :
	StateBase<TOwnId>,
	ITriggerable<TEvent>,
	IStateMachine<TStateId>,
	IActionable<TEvent>
{
#region Nested Types

	/// <summary>
	/// A transition with its target already resolved, so that following it needs no Dictionary lookup
	/// </summary>
	private readonly struct Link
	{
		public readonly TransitionBase<TStateId> transition;
		public readonly StateBundle target;

		public Link(TransitionBase<TStateId> transition, StateBundle target)
		{
			this.transition = transition;
			this.target = target;
		}
	}

	/// <summary>
	/// The transitions leaving one state, or any state. Collections stay null until they are needed.
	/// Arrays are sized exactly: they only grow during setup, and are read at every step.
	/// </summary>
	private class TransitionSet
	{
		public Link[] polled;
		public Dictionary<TEvent, Link[]> triggered;

		// The links of every trigger, to notify them without enumerating the Dictionary
		private Link[] _allTriggered;

		public void Add(Link link)
		{
			link.transition.Init();
			Append(ref polled, link);
		}

		public void Add(TEvent trigger, Link link)
		{
			link.transition.Init();
			Append(ref _allTriggered, link);

			triggered ??= new();
			triggered.TryGetValue(trigger, out var links);
			Append(ref links, link);
			triggered[trigger] = links;
		}

		private static void Append(ref Link[] links, Link link)
		{
			int count = links != null ? links.Length : 0;
			var newLinks = new Link[count + 1];

			for (int i = 0; i < count; i++)
			{
				newLinks[i] = links[i];
			}

			newLinks[count] = link;
			links = newLinks;
		}

		public void EnterTransitions()
		{
			Enter(polled);
			Enter(_allTriggered);
		}

		private static void Enter(Link[] links)
		{
			if (links == null)
			{
				return;
			}

			for (int i = 0; i < links.Length; i++)
			{
				links[i].transition.OnEnter();
			}
		}

		public void Clear()
		{
			polled = null;
			triggered = null;
			_allTriggered = null;
		}
	}

	/// <summary>
	/// The slot of a state, with its outgoing transitions. It lives as long as the machine because
	/// links point to it: <c>state</c> is null while the state is not added.
	/// </summary>
	private class StateBundle : TransitionSet
	{
		public readonly TStateId name;
		public StateBase<TStateId> state;
		public bool refusalLogged;

		public StateBundle(TStateId name)
		{
			this.name = name;
		}
	}

#endregion

#region Fields

	private readonly Dictionary<TStateId, StateBundle> _bundles = new();
	private readonly TransitionSet _fromAny = new();

	private StateBundle _startBundle;
	private StateBundle _activeBundle;
	private StateBundle _pendingBundle;

	public StateBase<TStateId> ActiveState { get; private set; }

	/// <summary>
	/// If true, changing to a state that was never added creates an empty one.
	/// If false, the change is refused with a warning. The start state is always accepted.
	/// </summary>
	public bool acceptStatesNotIncluded = true;

	/// <summary>
	/// If true, changing to the active state exits it, then enters it again.
	/// If false, the change is ignored.
	/// </summary>
	public bool canReenterSameState = true;

#if UNITY_EDITOR || DEBUG
	public bool useDebug = false;
#endif

#endregion

#region Init

	public StateMachine() {}

	public StateMachine(TStateId startState)
	{
		SetStartState(startState);
	}

#endregion

#region Get Set State

	/// <summary>
	/// Checks if the given state is the active one. Always false while the machine is not running.
	/// </summary>
	public bool IsState(TStateId state)
	{
		return _activeBundle != null && EqualityComparer<TStateId>.Default.Equals(state, _activeBundle.name);
	}

	/// <summary>
	/// The active state. Setting it changes the state instantly.
	/// </summary>
	public TStateId State
	{
		get => _activeBundle != null ? _activeBundle.name : default;
		set => RequestStateChange(value, true);
	}

#endregion

#region StateChange

	/// <summary>
	/// Requests a state change. If the active state cannot exit yet, the change stays pending until
	/// <c>StateCanExit</c> is called or another change happens.
	/// </summary>
	/// <param name="name">The name / identifier of the target state</param>
	/// <param name="forceInstantly">If true, does not ask the active state if it can exit</param>
	public void RequestStateChange(TStateId name, bool forceInstantly = false)
	{
		_bundles.TryGetValue(name, out var target);

		if (!IsAccepted(target))
		{
			LogRefusal(name);
			return;
		}

		TryChangeState(target ?? GetOrCreateBundle(name), forceInstantly);
	}

	/// <summary>
	/// Notifies the state machine that the active state can now exit:
	/// if a state change is pending, it is executed.
	/// </summary>
	public void StateCanExit()
	{
		if (_pendingBundle != null)
		{
			ChangeState(_pendingBundle);
		}
	}

	private bool IsAccepted(StateBundle target)
	{
		return acceptStatesNotIncluded || (target != null && (target.state != null || target == _startBundle));
	}

	private static void LogRefusal(TStateId name)
	{
		Debug.LogWarning("Set State - Value [" + name + "] not accepted");
	}

	/// <returns>False if the change is ignored, true if it is done or pending</returns>
	private bool TryChangeState(StateBundle target, bool forceInstantly)
	{
		if (target == _activeBundle && !canReenterSameState)
		{
			return false;
		}

		if (forceInstantly || ActiveState == null || ActiveState.OnExitRequest())
		{
			ChangeState(target);
		}
		else
		{
			_pendingBundle = target;
		}

		return true;
	}

	private void ChangeState(StateBundle target)
	{
		_pendingBundle = null;

		ActiveState?.OnExit();

		if (target.state == null)
		{
			AddState(target.name);
		}

		_activeBundle = target;
		ActiveState = target.state;
		ActiveState.OnEnter();

		// The state may have changed again during OnEnter
		if (_activeBundle == target)
		{
			target.EnterTransitions();
		}
	}

	/// <summary>
	/// Follows the first link whose transition can take place
	/// </summary>
	/// <param name="links">The links to check, can be null</param>
	/// <param name="skipActiveState">Ignores the links leading to the active state</param>
	/// <returns>True if a state change is done or pending</returns>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private bool TryLinks(Link[] links, bool skipActiveState)
	{
		if (links == null)
		{
			return false;
		}

		for (int i = 0; i < links.Length; i++)
		{
			ref readonly var link = ref links[i];

			if (skipActiveState && link.target == _activeBundle)
			{
				continue;
			}

			if (link.transition.ShouldTransition() && TryFollow(link))
			{
				return true;
			}
		}

		return false;
	}

	private bool TryFollow(Link link)
	{
		if (IsAccepted(link.target))
		{
			return TryChangeState(link.target, link.transition.forceInstantly);
		}

		// Only once: a polled transition can be refused every frame
		if (!link.target.refusalLogged)
		{
			link.target.refusalLogged = true;
			LogRefusal(link.target.name);
		}

		return false;
	}

#endregion

#region StateMethods

	/// <summary>
	/// Starts the state machine by entering the start state.
	/// It must be called before OnLogic.
	/// </summary>
	public override void OnEnter()
	{
		if (_startBundle == null)
		{
			Debug.LogError("No start state is selected");
			return;
		}

		TryChangeState(_startBundle, true);
		_fromAny.EnterTransitions();
	}

	/// <summary>
	/// Runs one logic step: at most one transition, then the logic of the active state.
	/// Does nothing while the machine is not running.
	/// </summary>
	public override void OnLogic()
	{
		if (_activeBundle == null)
		{
			return;
		}

		if (!TryLinks(_fromAny.polled, true))
		{
			// A condition may have stopped the machine
			TryLinks(_activeBundle?.polled, false);
		}

		ActiveState?.OnLogic();
	}

	public override void OnExit()
	{
		ActiveState?.OnExit();

		// Cleared so that the state is not exited again when the machine is re-entered
		ActiveState = null;
		_activeBundle = null;
		_pendingBundle = null;
	}

#endregion

#region States

	/// <summary>
	/// Adds a new state to the state machine. The first one added becomes the start state,
	/// unless one is already defined.
	/// </summary>
	/// <param name="name">The name / identifier of the new state</param>
	/// <param name="state">The new state instance, e.g. <c>State</c>, <c>CoState</c>, <c>StateMachine</c></param>
	public void AddState(TStateId name, StateBase<TStateId> state = null)
	{
#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("AddState - ID: " + name + " | State: " + state);
		}
#endif
		state ??= new();
		state.name = name;
		state.Init();

		var bundle = GetOrCreateBundle(name);
		bundle.state = state;
		_startBundle ??= bundle;
	}

	private StateBundle GetOrCreateBundle(TStateId name)
	{
		if (!_bundles.TryGetValue(name, out var bundle))
		{
			bundle = new(name);
			_bundles.Add(name, bundle);
		}

		return bundle;
	}

	/// <summary>
	/// Defines the entry point of the state machine
	/// </summary>
	/// <param name="name">The name / identifier of the start state</param>
	public void SetStartState(TStateId name)
	{
		_startBundle = GetOrCreateBundle(name);
	}

	/// <summary>
	/// Removes a state and its outgoing transitions.
	/// If it is active, it keeps running until the next state change.
	/// </summary>
	public void RemoveState(TStateId name)
	{
#if UNITY_EDITOR || DEBUG
		if (useDebug)
		{
			Debug.Log("Remove State: " + name);
		}
#endif
		if (_bundles.TryGetValue(name, out var bundle))
		{
			bundle.state = null;
			bundle.Clear();
		}
	}

	public bool TryGetState(TStateId name, out StateBase<TStateId> state)
	{
		state = GetState(name);
		return state != null;
	}

	/// <returns>The state, or null if it was not added</returns>
	public StateBase<TStateId> GetState(TStateId name)
	{
		return _bundles.TryGetValue(name, out var bundle) ? bundle.state : null;
	}

#endregion

#region Add Transition

	private Link CreateLink(TransitionBase<TStateId> transition)
	{
		return new(transition, GetOrCreateBundle(transition.to));
	}

	/// <summary>
	/// Adds a new transition between two states.
	/// </summary>
	/// <param name="transition">The transition instance</param>
	public void AddTransition(TransitionBase<TStateId> transition)
	{
		GetOrCreateBundle(transition.from).Add(CreateLink(transition));
	}

	/// <summary>
	/// Adds a new transition that can happen from any possible state
	/// </summary>
	/// <param name="transition">The transition instance; The "from" field can be
	/// left empty, as it has no meaning in this context.</param>
	public void AddTransitionFromAny(TransitionBase<TStateId> transition)
	{
		_fromAny.Add(CreateLink(transition));
	}

	/// <summary>
	/// Adds two transitions:
	/// If the condition of the transition instance is true, it transitions from the "from"
	/// state to the "to" state. Otherwise it performs a transition in the opposite direction,
	/// i.e. from "to" to "from".
	/// </summary>
	/// <remarks>
	/// Internally the same transition instance will be used for both transitions
	/// by wrapping it in a ReverseTransition.
	/// </remarks>
	public void AddTwoWayTransition(TransitionBase<TStateId> transition)
	{
		AddTransition(transition);
		AddTransition(new ReverseTransition<TStateId>(transition, false));
	}

	/// <summary>
	/// Adds a new trigger transition between two states that is only checked
	/// when the specified trigger is activated.
	/// </summary>
	/// <param name="trigger">The name / identifier of the trigger</param>
	/// <param name="transition">The transition instance, e.g. Transition, TransitionAfter, ...</param>
	public void AddTriggerTransition(TEvent trigger, TransitionBase<TStateId> transition)
	{
		GetOrCreateBundle(transition.from).Add(trigger, CreateLink(transition));
	}

	/// <summary>
	/// Adds a new trigger transition that can happen from any possible state, but is only
	/// checked when the specified trigger is activated.
	/// </summary>
	/// <param name="trigger">The name / identifier of the trigger</param>
	/// <param name="transition">The transition instance; The "from" field can be
	/// left empty, as it has no meaning in this context.</param>
	public void AddTriggerTransitionFromAny(TEvent trigger, TransitionBase<TStateId> transition)
	{
		_fromAny.Add(trigger, CreateLink(transition));
	}

	/// <summary>
	/// Same as <c>AddTwoWayTransition</c>, but the transitions are only checked when the specified
	/// trigger is activated.
	/// </summary>
	/// <param name="trigger">The name / identifier of the trigger</param>
	/// <param name="transition">The transition instance</param>
	public void AddTwoWayTriggerTransition(TEvent trigger, TransitionBase<TStateId> transition)
	{
		AddTriggerTransition(trigger, transition);
		AddTriggerTransition(trigger, new ReverseTransition<TStateId>(transition, false));
	}

#endregion

#region Trigger

	private bool TryTrigger(TransitionSet set, TEvent trigger, bool skipActiveState)
	{
		return set?.triggered != null
		       && set.triggered.TryGetValue(trigger, out var links)
		       && TryLinks(links, skipActiveState);
	}

	/// <summary>
	/// Activates the specified trigger in all active states of the hierarchy, checking all targeted
	/// trigger transitions to see whether a transition should occur.
	/// </summary>
	/// <param name="trigger">The name / identifier of the trigger</param>
	public void Trigger(TEvent trigger)
	{
		// If a transition occurs, then the trigger should not be activated
		// in the new active state, that the state machine just switched to.
		if (!TriggerLocally(trigger))
		{
			(ActiveState as ITriggerable<TEvent>)?.Trigger(trigger);
		}
	}

	/// <summary>
	/// Only activates the specified trigger locally in this state machine.
	/// Does nothing while the machine is not running.
	/// </summary>
	/// <param name="trigger">The name / identifier of the trigger</param>
	/// <returns>True if a state change is done or pending</returns>
	public bool TriggerLocally(TEvent trigger)
	{
		return _activeBundle != null
		       && (TryTrigger(_fromAny, trigger, true) || TryTrigger(_activeBundle, trigger, false));
	}

#endregion

#region OnAction

	/// <summary>
	/// Runs an action on the currently active state.
	/// </summary>
	/// <param name="trigger">Name of the action</param>
	public void OnAction(TEvent trigger)
	{
		(ActiveState as IActionable<TEvent>)?.OnAction(trigger);
	}

	/// <summary>
	/// Runs an action on the currently active state and lets you pass one data parameter.
	/// </summary>
	/// <param name="trigger">Name of the action</param>
	/// <param name="data">Any custom data for the parameter</param>
	/// <typeparam name="TData">Type of the data parameter.
	/// 	Should match the data type of the action that was added via AddAction.</typeparam>
	public void OnAction<TData>(TEvent trigger, TData data)
	{
		(ActiveState as IActionable<TEvent>)?.OnAction(trigger, data);
	}

#endregion
}

#region Overloaded

// Overloaded classes to allow for an easier usage of the StateMachine for common cases.
// E.g. new StateMachine() instead of new StateMachine<string, string, string>()

public class StateMachine<TStateId, TEvent> : StateMachine<TStateId, TStateId, TEvent>
{
	public StateMachine() {}

	public StateMachine(TStateId startState) : base(startState) {}
}

public class StateMachine<TStateId> : StateMachine<TStateId, TStateId, string>
{
	public StateMachine() {}

	public StateMachine(TStateId startState) : base(startState) {}
}

public class StateMachine : StateMachine<string, string, string>
{
	public StateMachine() {}

	public StateMachine(string startState) : base(startState) {}
}

#endregion
}