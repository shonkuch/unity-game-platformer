using UnityEngine;

// Runs the player state machine (priority = PlayerStateId value) and owns its transition table.
// Holds what the states share: sensors, sprite, horizontal and vertical tuning, facing.
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputBinder))]
public class PlayerController : StateMachine<PlayerStateBase, PlayerStateId>
{
    [Header("Bindings")]
    [SerializeField] private TriggerSensor groundSensor;
    [SerializeField] private TriggerSensor wallLeftSensor;
    [SerializeField] private TriggerSensor wallRightSensor;
    [Tooltip("Covers the space between the crouched and standing collider tops; blocks standing up while touching.")]
    [SerializeField] private TriggerSensor ceilingSensor;
    [Tooltip("Must be on a child object: it's rotated to face the movement direction and squashed when crouching.")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Horizontal")]
    [SerializeField, Min(0f)] private float maxSpeed = 8f;
    [SerializeField, Min(0f)] private float groundAcceleration = 60f;
    [Tooltip("Used with no input, when reversing, and when above max speed.")]
    [SerializeField, Min(0f)] private float groundDeceleration = 80f;
    [SerializeField, Min(0f)] private float airAcceleration = 30f;
    [SerializeField, Min(0f)] private float airDeceleration = 20f;
    [Tooltip("Horizontal boost acceleration (m/s²) by time since boost start (s), applied until landing: the held " +
             "direction on a ground jump, away from the wall on a wall jump or push-off. Until its last key, air control " +
             "can't brake against it; until landing, max speed doesn't. Holds its last key's value after the curve ends.")]
    [SerializeField] private AnimationCurve jumpHorizontalAcceleration = new(new Keyframe(0f, 66f), new Keyframe(0.15f, 0f));

    [Header("Vertical")]
    [Tooltip("Apex height (m) of a full jump (button held to the top).")]
    [SerializeField, Min(0.1f)] private float jumpHeight = 2.4f;
    [Tooltip("Time (s) from takeoff to the apex of a full jump. Sets the base gravity and the takeoff speed.")]
    [SerializeField, Min(0.05f)] private float timeToApex = 0.48f;
    [Tooltip("Gravity multiplier while falling: a quicker, weightier descent than the rise.")]
    [SerializeField, Min(1f)] private float fallGravityMultiplier = 1.4f;
    [Tooltip("Gravity multiplier while still rising after the jump button is released: tap for a short hop.")]
    [SerializeField, Min(1f)] private float jumpCutGravityMultiplier = 2.5f;
    [Tooltip("Downward speed cap (m/s) while airborne.")]
    [SerializeField, Min(0f)] private float maxFallSpeed = 20f;
    [Tooltip("Grace time (s) after leaving the ground during which a jump still counts as a ground jump.")]
    [SerializeField, Min(0f)] private float coyoteTime = 0.1f;

    public PlayerInputBinder Input { get; private set; }
    public SpriteRenderer SpriteRenderer => spriteRenderer;
    // Optional; null when the player has no PlayerStealth component.
    public PlayerStealth Stealth { get; private set; }
    // Optional; null when the player has no PlayerEffects component.
    public PlayerEffects Effects { get; private set; }

    public float MaxSpeed => maxSpeed;
    public float GroundAcceleration => groundAcceleration;
    public float GroundDeceleration => groundDeceleration;
    public float AirAcceleration => airAcceleration;
    public float AirDeceleration => airDeceleration;
    public AnimationCurve JumpHorizontalAcceleration => jumpHorizontalAcceleration;
    public float BoostCurveDuration =>
        jumpHorizontalAcceleration.length > 0 ? jumpHorizontalAcceleration[jumpHorizontalAcceleration.length - 1].time : 0f;

    // Takeoff speed (m/s) that reaches jumpHeight in timeToApex under the base gravity.
    public float JumpSpeed => 2f * jumpHeight / timeToApex;
    // Base gravity scale for the player, derived from the jump's height and time to apex.
    public float GravityScale => 2f * jumpHeight / (timeToApex * timeToApex) / Mathf.Abs(Physics2D.gravity.y);
    public float FallGravityMultiplier => fallGravityMultiplier;
    public float JumpCutGravityMultiplier => jumpCutGravityMultiplier;
    public float MaxFallSpeed => maxFallSpeed;
    // On the ground, or left it within the coyote time without jumping since.
    public bool CanGroundJump => Time.fixedTime - _lastGroundedAt <= coyoteTime;

    public bool IsGrounded => groundSensor.IsTouching;
    public bool IsTouchingCeiling => ceilingSensor.IsTouching;
    // -1 left, 1 right.
    public int Facing { get; private set; } = 1;

    private Quaternion _spriteRotation;
    private float _lastGroundedAt = float.NegativeInfinity;

    public bool IsTouchingWall(int side) => (side < 0 ? wallLeftSensor : wallRightSensor).IsTouching;

    private void Reset()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
    }

    protected override void Awake()
    {
        base.Awake();
        Input = GetComponent<PlayerInputBinder>();
        Stealth = GetComponent<PlayerStealth>();
        Effects = GetComponent<PlayerEffects>();

        if (groundSensor == null || wallLeftSensor == null || wallRightSensor == null || ceilingSensor == null ||
            spriteRenderer == null)
        {
            Fail("is missing bindings");
            return;
        }

        if (spriteRenderer.transform == transform)
        {
            Fail("needs the SpriteRenderer on a child object");
            return;
        }

        _spriteRotation = spriteRenderer.transform.localRotation;
        Rigidbody.gravityScale = GravityScale;
        InitializeStates();
    }

    protected override void InitializeState(PlayerStateBase state) => state.Initialize(this);

    // The transition table. States decide on their own conditions; this decides which moves are allowed at all.
    protected override bool CanTransition(PlayerStateId from, PlayerStateId to) => (from, to) switch
    {
        // Death is terminal.
        (PlayerStateId.Death, _) => false,
        // Attacks start standing, running or falling; not mid-jump, crouched or hanging on a wall.
        (_, PlayerStateId.Attack) => from is PlayerStateId.Idle or PlayerStateId.Move or PlayerStateId.Fall,
        _ => true
    };

    protected override void FixedUpdate()
    {
        if (IsGrounded) _lastGroundedAt = Time.fixedTime;
        base.FixedUpdate();
    }

    // A jump uses up the coyote time, so the grace window can't give a second jump.
    public void ConsumeCoyoteTime() => _lastGroundedAt = float.NegativeInfinity;

    // Rotates the sprite child to face direction (-1 left, 1 right); 0 keeps the current facing.
    public void Face(int direction)
    {
        if (direction == 0 || direction == Facing) return;

        Facing = direction;
        spriteRenderer.transform.localRotation = _spriteRotation * Quaternion.Euler(0f, direction < 0 ? 180f : 0f, 0f);
    }
}
