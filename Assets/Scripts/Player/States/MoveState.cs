using UnityEngine;

// Grounded with horizontal input: runs.
[DisallowMultipleComponent]
public class MoveState : MovingState
{
    public override PlayerStateId Id => PlayerStateId.Move;

    public override bool CanEnter() => Controller.IsGrounded && Input.MoveAxis != 0f;

    protected override void EnterState(PlayerStateId? previous)
    {
        base.EnterState(previous);
        if (Controller.Effects != null) Controller.Effects.SetRunning(true);
    }

    protected override void EndState()
    {
        base.EndState();
        if (Controller.Effects != null) Controller.Effects.SetRunning(false);
    }
}
