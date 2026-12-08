using UnityEngine;

// A state where the player holds still instead of following horizontal input. Standing still starts stealth.
public abstract class StationaryState : PlayerStateBase
{
    protected override void EnterState(PlayerStateId? previous)
    {
        base.EnterState(previous);
        if (Controller.Stealth != null) Controller.Stealth.Activate();
    }

    public override void UpdateState() => HoldPosition();

    protected abstract void HoldPosition();
}
