using DeadZone.Core;
using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Enemies
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class EnemyAcidProjectile : MonoBehaviour
    {
        [SerializeField] LayerMask hitMask;
        [SerializeField] float lifetime = 4f;
        [Tooltip("Turn the sprite to point where it flies (for long blobs with a tail).")]
        [SerializeField] bool faceVelocity;

        Rigidbody2D body;
        float damage;
        AcidPool poolTemplate;
        float poolDuration;
        float poolDamage;
        float poolRadius;
        bool spent;

        // Throws an acid blob from origin in an arc that lands on destination, with the type's acid settings.
        // Used by the spitter and the mutant.
        public static void Launch(EnemyAcidProjectile prefab, AcidPool poolPrefab, Vector2 origin,
            Vector2 destination, EnemyData data)
        {
            Vector2 delta = destination - origin;
            float gravity = Mathf.Abs(Physics2D.gravity.y) * data.projectileGravity;
            float time = Mathf.Clamp(Mathf.Abs(delta.x) / Mathf.Max(data.projectileSpeed, 0.1f), 0.45f, 1.2f);
            Vector2 velocity = new Vector2(
                delta.x / time,
                (delta.y + 0.5f * gravity * time * time) / time);

            EnemyAcidProjectile projectile = Instantiate(prefab, origin, Quaternion.identity);
            projectile.Initialize(velocity, data.projectileGravity, data.attackDamage, poolPrefab,
                data.acidDuration, data.acidDamage, data.acidRadius);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
        }

        public void Initialize(Vector2 velocity, float gravityScale, float hitDamage,
            AcidPool poolPrefab, float duration, float poolDps, float radius)
        {
            body.gravityScale = gravityScale;
            body.linearVelocity = velocity;
            damage = hitDamage;
            poolTemplate = poolPrefab;
            poolDuration = duration;
            poolDamage = poolDps;
            poolRadius = radius;
            spent = false;
            FaceVelocity();
        }

        void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f) Destroy(gameObject);
            FaceVelocity();
        }

        void FaceVelocity()
        {
            if (faceVelocity && body.linearVelocity.sqrMagnitude > 0.01f)
                transform.right = body.linearVelocity;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (spent) return;
            if ((hitMask.value & (1 << other.gameObject.layer)) == 0) return;
            spent = true;

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable != null) damageable.TakeDamage(new DamageInfo(damage, transform.position, true));

            SpawnPool();
        }

        void SpawnPool()
        {
            if (poolTemplate != null)
            {
                AcidPool pool = Instantiate(poolTemplate, transform.position, Quaternion.identity);
                pool.Configure(poolDuration, poolDamage, poolRadius);
            }

            Destroy(gameObject);
        }
    }
}
