using System;
using System.Collections.Generic;
using UnityEngine;

// Runs a character's states: every physics step, the highest-priority state that can activate becomes current.
// The current state can activate if it can stay; any other if the transition table allows moving to it from the
// current state and it can enter.
// Subclasses validate their bindings in Awake, call InitializeStates, and declare the table in CanTransition.
[RequireComponent(typeof(Rigidbody2D))]
public abstract class StateMachine<TState, TId> : MonoBehaviour
    where TState : CharacterState<TId>
    where TId : struct, Enum
{
    private readonly List<TState> _states = new();
    private TState _currentState;
    private CharacterAnimationController<TId> _animationController;

    public Rigidbody2D Rigidbody { get; private set; }
    public TId? CurrentState => _currentState != null ? _currentState.Id : null;

    protected virtual void Awake()
    {
        Rigidbody = GetComponent<Rigidbody2D>();
        _animationController = GetComponent<CharacterAnimationController<TId>>();
    }

    // Collects the state components, checks for duplicates and initializes them. Disables this component on failure.
    protected bool InitializeStates()
    {
        GetComponents(_states);
        if (_states.Count == 0)
        {
            Fail("has no state components");
            return false;
        }

        var ids = new HashSet<TId>();
        foreach (TState state in _states)
        {
            if (!ids.Add(state.Id))
            {
                Fail($"has two {state.Id} states");
                return false;
            }

            state.Bind(Rigidbody);
            InitializeState(state);
        }

        return true;
    }

    protected abstract void InitializeState(TState state);

    // The transition table: whether the state machine may move from one state to another. Default: any to any.
    protected virtual bool CanTransition(TId from, TId to) => true;

    protected virtual void OnDisable()
    {
        if (_currentState != null) _currentState.Exit();
        _currentState = null;

        foreach (TState state in _states)
            state.ResetState();
    }

    protected virtual void FixedUpdate()
    {
        TState next = SelectState();
        if (next == null)
        {
            Fail("has no state that can activate; add a fallback state that always can");
            return;
        }

        if (next != _currentState)
        {
            TId? previous = CurrentState;
            if (_currentState != null) _currentState.Exit();
            _currentState = next;
            _currentState.Enter(previous);
        }

        _currentState.UpdateState();

        if (_animationController != null)
            _animationController.PlayAnimation(_currentState.Id, _currentState.AnimationValue);
    }

    protected void Fail(string reason)
    {
        Debug.LogError($"{GetType().Name} on {name} {reason}.", this);
        enabled = false;
    }

    private TState SelectState()
    {
        foreach (TState state in _states)
            state.Observe();

        TState selected = null;
        foreach (TState state in _states)
        {
            if ((selected == null || state.Priority > selected.Priority) && CanActivate(state))
                selected = state;
        }

        return selected;
    }

    private bool CanActivate(TState state)
    {
        if (state == _currentState) return state.CanStay();
        return (_currentState == null || CanTransition(_currentState.Id, state.Id)) && state.CanEnter();
    }
}
