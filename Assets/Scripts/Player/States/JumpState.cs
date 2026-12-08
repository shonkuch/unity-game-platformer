using UnityEngine;

// Takes off at the controller's jump speed (reaching the jump height at the apex if held) and runs until landing,
// plus a horizontal boost: toward the held direction on a ground jump, away from the wall on a wall jump.
// Releasing the button while still rising cuts the jump short. Ground jumps also work within the coyote time
// after walking off a ledge.
[DisallowMultipleComponent]
public class JumpState : MovingState
{
    private WallGrabState _wallGrab;
    private CrouchState _crouch;
    private float _jumpTime;

    public override PlayerStateId Id => PlayerStateId.Jump;
    public override int AnimationValue => DirectionOf(Rigidbody.linearVelocity.y);

    protected override bool IsJumpCut => !Input.JumpHeld;

    // The jump starts grounded, so landing is only checked from the second step on.
    private bool HasLanded => _jumpTime > 0f && Controller.IsGrounded && Rigidbody.linearVelocity.y <= 0f;
    private bool IsOnWall => _wallGrab != null && _wallGrab.IsActive;
    // A crouch under a low ceiling can't stand up, so it can't jump either.
    private bool IsPinnedUnderCeiling => _crouch != null && _crouch.IsActive && Controller.IsTouchingCeiling;

    public override void Initialize(PlayerController controller)
    {
        base.Initialize(controller);
        _wallGrab = GetComponent<WallGrabState>();
        _crouch = GetComponent<CrouchState>();
    }

    public override bool CanEnter() =>
        Input.JumpBuffered && (IsOnWall || (Controller.CanGroundJump && !IsPinnedUnderCeiling));

    public override bool CanStay() => !HasLanded;

    protected override void EnterState(PlayerStateId? previous)
    {
        base.EnterState(previous);
        Input.ConsumeJump();
        Controller.ConsumeCoyoteTime();
        _jumpTime = 0f;

        int wallSide = previous == PlayerStateId.WallGrab ? _wallGrab.Side : 0;
        Rigidbody.linearVelocity = new Vector2(Rigidbody.linearVelocity.x, Controller.JumpSpeed);

        int boostDirection = wallSide != 0 ? -wallSide : DirectionOf(Input.MoveAxis);
        if (boostDirection != 0) StartBoost(boostDirection);

        if (Controller.Effects == null) return;
        if (wallSide != 0) Controller.Effects.PlayWallGrab(wallSide);
        else Controller.Effects.PlayJump();
    }

    protected override void EndState()
    {
        base.EndState();
        if (HasLanded && Controller.Effects != null) Controller.Effects.PlayLanding();
    }

    protected override void UpdateMovement() => _jumpTime += Time.fixedDeltaTime;
}
