using UnityEngine;
using UnityEngine.Pool;

// Flies straight. Damages the first Damageable hitbox it touches (never its shooter's) and ends on it, on any other
// solid collider such as walls, or after its lifetime. Other triggers (sensors, vision zones) are passed.
// Reusable: launched from a pool, it hides when it ends and returns to the pool once its trail has faded out.
// Launched without a pool, it is destroyed instead, leaving its trail behind to fade.
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField, Min(0f)] private float speed = 12f;
    [SerializeField, Min(1)] private int damage = 1;
    [SerializeField, Min(0.1f)] private float lifetime = 3f;
    [Tooltip("Layers it reacts to; colliders on other layers are passed through.")]
    [SerializeField] private LayerMask hitLayers = ~0;
    [Tooltip("Optional looping child (World simulation space); left to fade out when the projectile ends.")]
    [SerializeField] private ParticleSystem trail;
    [Tooltip("Optional prefab spawned where it hits something (not when its lifetime runs out). " +
             "Authored for a projectile flying right; spawned with the projectile's rotation.")]
    [SerializeField] private ParticleSystem impactEffect;

    private Rigidbody2D _rigidbody;
    private Collider2D _collider;
    private SpriteRenderer[] _sprites;
    private Vector3 _baseScale;
    private IObjectPool<Projectile> _pool;
    private Damageable _shooter;
    private float _scale = 1f;
    private bool _spent;
    private float _expiresAt = float.PositiveInfinity;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _collider = GetComponent<Collider2D>();
        _sprites = GetComponentsInChildren<SpriteRenderer>(true);
        _baseScale = transform.localScale;
    }

    // direction: -1 left, 1 right. shooter may be null. scale multiplies its size: sprite, collider, trail and impact.
    // pool: where it returns when it ends; null destroys it instead.
    public void Launch(Vector2 position, int direction, Damageable shooter, float scale = 1f,
        IObjectPool<Projectile> pool = null)
    {
        _pool = pool;
        _shooter = shooter;
        _scale = scale;
        _spent = false;

        transform.localScale = _baseScale * scale;
        if (!Mathf.Approximately(scale, 1f)) Vfx.FollowHierarchyScale(trail);

        Quaternion rotation = Quaternion.Euler(0f, direction < 0 ? 180f : 0f, 0f);
        transform.SetPositionAndRotation(position, rotation);
        _rigidbody.position = position;
        _rigidbody.linearVelocity = Vector2.right * (direction * speed);

        SetVisible(true);
        if (trail != null)
        {
            trail.Clear(true);
            trail.Play(true);
        }

        _expiresAt = Time.time + lifetime;
    }

    private void Update()
    {
        if (!_spent)
        {
            if (Time.time >= _expiresAt) End();
            return;
        }

        // Spent and hidden: back to the pool once the trail's last particles are gone.
        if (_pool != null && (trail == null || !trail.IsAlive(true)))
        {
            IObjectPool<Projectile> pool = _pool;
            _pool = null;
            pool.Release(this);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_spent || (hitLayers.value & (1 << other.gameObject.layer)) == 0) return;

        var target = other.GetComponentInParent<Damageable>();
        if (target != null && target == _shooter) return;

        if (target != null && target.IsHitbox(other)) target.TakeDamage(damage);
        else if (other.isTrigger) return;

        Vfx.Spawn(impactEffect, transform.position, transform.rotation, _scale);
        End();
    }

    private void End()
    {
        _spent = true;

        if (_pool == null)
        {
            Vfx.Release(trail);
            Destroy(gameObject);
            return;
        }

        _rigidbody.linearVelocity = Vector2.zero;
        SetVisible(false);
        if (trail != null) trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void SetVisible(bool visible)
    {
        _collider.enabled = visible;
        foreach (SpriteRenderer sprite in _sprites)
            sprite.enabled = visible;
    }
}
