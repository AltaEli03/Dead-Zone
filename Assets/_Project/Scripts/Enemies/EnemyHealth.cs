using System.Collections;
using DeadZone.Combat;
using DeadZone.Core;
using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Enemies
{
    public sealed class EnemyHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] EnemyData data;
        [SerializeField] Collider2D[] colliders;
        [SerializeField] Shield shield;

        ZombieSpawner spawner;
        float currentHealth;
        bool isDead;
        Coroutine burnRoutine;
        Rigidbody2D body;

        public static int ActiveCount { get; private set; }
        public EnemyData Data => data;
        public bool IsDead => isDead;
        public float CurrentHealth => currentHealth;
        public float MaxHealth => data != null ? data.maxHealth : 0f;
        public float HealthRatio => MaxHealth > 0f ? Mathf.Clamp01(currentHealth / MaxHealth) : 0f;
        public Vector3 SpawnPosition { get; private set; }

        void OnEnable()
        {
            ActiveCount++;
        }

        void OnDisable()
        {
            ActiveCount--;
            if (burnRoutine != null)
            {
                StopCoroutine(burnRoutine);
                burnRoutine = null;
            }

            // A spawned zombie removed by anything other than Die() must still free its
            // spawner slot, or the spawner would stop spawning forever.
            if (spawner != null && !isDead)
            {
                ZombieSpawner owner = spawner;
                spawner = null;
                if (owner != null) owner.OnZombieDied(this);
            }
        }

        public void ApplyBurn(float damagePerSecond, float duration)
        {
            if (isDead || damagePerSecond <= 0f || duration <= 0f) return;

            if (burnRoutine != null) StopCoroutine(burnRoutine);
            burnRoutine = StartCoroutine(BurnRoutine(damagePerSecond, duration));
        }

        IEnumerator BurnRoutine(float damagePerSecond, float duration)
        {
            const float tick = 0.5f;
            float elapsed = 0f;

            while (elapsed < duration && !isDead)
            {
                yield return new WaitForSeconds(tick);
                elapsed += tick;
                if (isDead) break;
                TakeDamage(damagePerSecond * tick);
            }

            burnRoutine = null;
        }

        void Awake()
        {
            if (colliders == null || colliders.Length == 0)
                colliders = GetComponentsInChildren<Collider2D>(true);
            body = GetComponent<Rigidbody2D>();
        }

        void Start()
        {
            if (spawner == null && data != null && currentHealth <= 0f)
            {
                currentHealth = data.maxHealth;
                SpawnPosition = transform.position;

                foreach (Collider2D collider2D in colliders) collider2D.enabled = true;
                foreach (DamageZone zone in GetComponentsInChildren<DamageZone>(true))
                    zone.SetMultiplier(data.headshotMultiplier);
            }
        }

        public void Initialize(EnemyData enemyData, ZombieSpawner owner)
        {
            data = enemyData;
            spawner = owner;
            currentHealth = data.maxHealth;
            isDead = false;
            SpawnPosition = transform.position;
            if (body != null) body.simulated = true;

            foreach (Collider2D collider2D in colliders) collider2D.enabled = true;
            foreach (DamageZone zone in GetComponentsInChildren<DamageZone>(true))
                zone.SetMultiplier(data.headshotMultiplier);
        }

        public void Relocate(Vector3 position)
        {
            if (isDead) return;
            transform.position = position;
            SpawnPosition = position;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        public void Heal(float amount)
        {
            if (isDead || data == null || amount <= 0f) return;
            currentHealth = Mathf.Min(data.maxHealth, currentHealth + amount);
        }

        public void TakeDamage(float damage)
        {
            TakeDamage(new DamageInfo(damage, transform.position, true));
        }

        public void TakeDamage(DamageInfo info)
        {
            if (isDead) return;

            if (shield != null && shield.Blocks(info))
            {
                shield.Flash();
                return;
            }

            currentHealth -= info.amount;
            if (currentHealth <= 0f) Die();
        }

        void Die()
        {
            isDead = true;
            currentHealth = 0f;
            AudioManager.PlaySfx(AudioManager.Sfx.Zombie);

            foreach (Collider2D collider2D in colliders) collider2D.enabled = false;

            // with a death animation the body stays on the ground for a moment before going back to the pool
            EnemySpriteAnimator animator = GetComponent<EnemySpriteAnimator>();
            float corpse = animator != null ? animator.DeathDuration : 0f;
            if (corpse > 0f)
            {
                if (body != null)
                {
                    body.linearVelocity = Vector2.zero;
                    body.simulated = false;
                }
                StartCoroutine(ReleaseAfter(corpse));
                return;
            }

            Release();
        }

        IEnumerator ReleaseAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            Release();
        }

        void Release()
        {
            if (body != null) body.simulated = true;
            if (spawner != null) spawner.OnZombieDied(this);
            else gameObject.SetActive(false);
        }
    }
}
