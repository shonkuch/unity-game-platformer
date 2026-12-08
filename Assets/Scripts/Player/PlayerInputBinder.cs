using UnityEngine;
using UnityEngine.InputSystem;

// Reads the Input System's "Player" action map and exposes it to the player's states. Bindings (keyboard, gamepad,
// rebinding) live in the actions asset, not here: by default the project-wide actions (Project Settings > Input
// System Package), so the component needs no scene setup. Adds input buffering for jump and attack presses.
public class PlayerInputBinder : MonoBehaviour
{
    private const string MapName = "Player";

    [Tooltip("Actions asset with a \"Player\" map holding Move, Jump, Crouch and Attack. " +
             "Empty = the project-wide actions.")]
    [SerializeField] private InputActionAsset actions;
    [Tooltip("How long (s) a jump press stays valid, so pressing just before landing still jumps.")]
    [SerializeField, Min(0.02f)] private float jumpBufferTime = 0.12f;
    [Tooltip("How long (s) an attack press stays valid, so pressing just before an attack can start still attacks.")]
    [SerializeField, Min(0.02f)] private float attackBufferTime = 0.12f;

    // -1 left .. 1 right; analog on sticks.
    public float MoveAxis { get; private set; }
    public bool CrouchHeld { get; private set; }
    public bool JumpHeld { get; private set; }
    public bool JumpBuffered => _jumpBufferTimer > 0f;
    public bool AttackBuffered => _attackBufferTimer > 0f;

    private InputActionMap _map;
    private InputAction _move;
    private InputAction _jump;
    private InputAction _crouch;
    private InputAction _attack;
    private float _jumpBufferTimer;
    private float _attackBufferTimer;

    private void Awake()
    {
        InputActionAsset asset = actions != null ? actions : InputSystem.actions;
        _map = asset != null ? asset.FindActionMap(MapName) : null;
        if (_map == null)
        {
            Debug.LogError($"{nameof(PlayerInputBinder)} on {name} found no \"{MapName}\" action map; " +
                           "assign an actions asset or set the project-wide actions.", this);
            enabled = false;
            return;
        }

        _move = _map.FindAction("Move", true);
        _jump = _map.FindAction("Jump", true);
        _crouch = _map.FindAction("Crouch", true);
        _attack = _map.FindAction("Attack", true);
    }

    private void OnEnable() => _map?.Enable();

    private void OnDisable()
    {
        MoveAxis = 0f;
        CrouchHeld = false;
        JumpHeld = false;
        _jumpBufferTimer = 0f;
        _attackBufferTimer = 0f;
    }

    private void Update()
    {
        MoveAxis = _move.ReadValue<Vector2>().x;
        CrouchHeld = _crouch.IsPressed();
        JumpHeld = _jump.IsPressed();

        _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - Time.deltaTime);
        if (_jump.WasPressedThisFrame()) _jumpBufferTimer = jumpBufferTime;

        _attackBufferTimer = Mathf.Max(0f, _attackBufferTimer - Time.deltaTime);
        if (_attack.WasPressedThisFrame()) _attackBufferTimer = attackBufferTime;
    }

    // Returns whether a buffered press was used up.
    public bool ConsumeJump()
    {
        if (!JumpBuffered) return false;

        _jumpBufferTimer = 0f;
        return true;
    }

    // Returns whether a buffered press was used up.
    public bool ConsumeAttack()
    {
        if (!AttackBuffered) return false;

        _attackBufferTimer = 0f;
        return true;
    }
}
