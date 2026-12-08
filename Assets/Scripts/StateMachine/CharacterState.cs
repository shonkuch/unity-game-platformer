using System;
using UnityEngine;

// One state of a character (player or enemy): its own entry and stay conditions, and what it does while running.
// A state only knows about itself; which states may follow which is the state machine's transition table.
// States are components on the character; its StateMachine polls them every physics step.
// TId's numeric value is the priority: when several states can activate, the highest wins.
public abstract class CharacterState<TId> : MonoBehaviour where TId : struct, Enum
{
    protected Rigidbody2D Rigidbody { get; private set; }

    public abstract TId Id { get; }
    public int Priority { get; private set; }
    public bool IsActive { get; private set; }
    public virtual int AnimationValue => 0;

    // Called once by the state machine before any other method.
    public void Bind(Rigidbody2D rigidbody)
    {
        Rigidbody = rigidbody;
        Priority = Convert.ToInt32(Id);
    }

    // Called on every state every physics step before selection, so states can track input or perception
    // while inactive. Keep CanEnter and CanStay free of side effects.
    public virtual void Observe() { }

    // Whether this state wants to start. Only asked when the transition table allows it from the current state.
    public abstract bool CanEnter();

    // Whether this state, being current, wants to keep running.
    public virtual bool CanStay() => CanEnter();

    // previous is null for the first state.
    public void Enter(TId? previous)
    {
        IsActive = true;
        EnterState(previous);
    }

    public void Exit()
    {
        IsActive = false;
        EndState();
    }

    protected virtual void EnterState(TId? previous) { }
    public abstract void UpdateState();
    protected virtual void EndState() { }
    public virtual void ResetState() { }

    // Slows horizontal speed to zero without overshooting it within one step.
    protected void BrakeHorizontal(float deceleration) => AccelerateHorizontal(0f, deceleration);

    // Approaches the target horizontal speed at the given rate without overshooting it within one step.
    protected void AccelerateHorizontal(float targetSpeed, float rate)
    {
        float vx = Rigidbody.linearVelocity.x;
        float acceleration = Mathf.Clamp((targetSpeed - vx) / Time.fixedDeltaTime, -rate, rate);
        Rigidbody.AddForce(Vector2.right * (acceleration * Rigidbody.mass));
    }

    protected static int DirectionOf(float axis) => axis > 0f ? 1 : axis < 0f ? -1 : 0;
}
