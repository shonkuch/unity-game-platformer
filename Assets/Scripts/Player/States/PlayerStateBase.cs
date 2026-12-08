// A player state. Gravity scale is restored to the player's base on enter and end, so states that change it
// don't leak it.
public abstract class PlayerStateBase : CharacterState<PlayerStateId>
{
    protected PlayerController Controller { get; private set; }
    protected PlayerInputBinder Input => Controller.Input;

    public virtual void Initialize(PlayerController controller) => Controller = controller;

    protected override void EnterState(PlayerStateId? previous) => Rigidbody.gravityScale = Controller.GravityScale;
    protected override void EndState() => Rigidbody.gravityScale = Controller.GravityScale;
}
