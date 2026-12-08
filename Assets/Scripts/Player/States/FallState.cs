using UnityEngine;

// Airborne without a jump: the fallback state. Pushing off a wall starts here with a horizontal boost.
[DisallowMultipleComponent]
public class FallState : MovingState
{
    private WallGrabState _wallGrab;

    public override PlayerStateId Id => PlayerStateId.Fall;
    public override int AnimationValue => DirectionOf(Rigidbody.linearVelocity.y);

    public override void Initialize(PlayerController controller)
    {
        base.Initialize(controller);
        _wallGrab = GetComponent<WallGrabState>();
    }

    public override bool CanEnter() => true;

    protected override void EnterState(PlayerStateId? previous)
    {
        base.EnterState(previous);

        // Leaving a wall grab by pressing away from the wall is a push-off.
        if (previous == PlayerStateId.WallGrab && _wallGrab != null && Input.MoveAxis * _wallGrab.Side < 0f)
            StartBoost(-_wallGrab.Side);
    }

    protected override void EndState()
    {
        base.EndState();
        if (Controller.IsGrounded && Controller.Effects != null) Controller.Effects.PlayLanding();
    }
}
