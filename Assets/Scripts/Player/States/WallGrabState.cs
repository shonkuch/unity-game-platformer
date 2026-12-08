using UnityEngine;

// Airborne, falling and touching a wall: sticks to it with gravity off.
// Ends on landing, losing the wall, pressing away (push-off, see FallState), jumping (wall jump, see JumpState)
// or pressing down (drop: falls along the wall without grabbing it again). Holding down while falling past a wall
// doesn't grab it either.
[DisallowMultipleComponent]
public class WallGrabState : StationaryState
{
    // Wall side released while airborne; it can't be grabbed again until its sensor leaves the wall.
    private int _regrabBlockedSide;

    public override PlayerStateId Id => PlayerStateId.WallGrab;
    // -1 left, 1 right; the last grabbed side.
    public int Side { get; private set; }

    public override void Observe()
    {
        if (_regrabBlockedSide != 0 && !Controller.IsTouchingWall(_regrabBlockedSide))
            _regrabBlockedSide = 0;
    }

    // Auto-grab only on the way down, so jumps next to a wall still rise. Not while bumping a ceiling either:
    // the head stops there with no vertical speed, which would otherwise latch a grab in mid-air.
    public override bool CanEnter() =>
        !Controller.IsGrounded && Rigidbody.linearVelocity.y <= 0f && !Controller.IsTouchingCeiling &&
        !Input.CrouchHeld && (CanGrab(-1) || CanGrab(1));

    public override bool CanStay() =>
        !Controller.IsGrounded && Controller.IsTouchingWall(Side) &&
        !Input.JumpBuffered && !Input.CrouchHeld && Input.MoveAxis * Side >= 0f;

    protected override void EnterState(PlayerStateId? previous)
    {
        base.EnterState(previous);
        Side = CanGrab(-1) ? -1 : 1;
        Rigidbody.gravityScale = 0f;
        Rigidbody.linearVelocity = Vector2.zero;
        if (Controller.Effects != null) Controller.Effects.PlayWallGrab(Side);
    }

    protected override void EndState()
    {
        base.EndState();
        if (!Controller.IsGrounded) _regrabBlockedSide = Side;
    }

    public override void ResetState()
    {
        _regrabBlockedSide = 0;
        Side = 0;
    }

    protected override void HoldPosition() => Rigidbody.linearVelocity = Vector2.zero;

    private bool CanGrab(int side) => side != _regrabBlockedSide && Controller.IsTouchingWall(side);
}
