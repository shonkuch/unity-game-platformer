using UnityEngine;

// Hit points ran out. Terminal: the controller's transition table allows no way out. The body falls and brakes to a stop and stays
// as a corpse; Damageable has already disabled its hitboxes, and the controller stops seeing targets.
// The animation controller, if present, receives Death every step to hold the death animation.
[DisallowMultipleComponent]
public class EnemyDeathState : EnemyStateBase
{
    public override EnemyStateId Id => EnemyStateId.Death;

    public override bool CanEnter() => Controller.Damageable.IsDead;
    public override bool CanStay() => true;

    public override void UpdateState() => BrakeHorizontal(Controller.Deceleration);
}
