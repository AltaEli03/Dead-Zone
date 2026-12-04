using System.Collections;
using DeadZone.Core;
using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Player
{
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerAim aim;
        [SerializeField] PlayerShooter shooter;
        [SerializeField] bool passThroughEnemies;

        SpriteRenderer[] renderers;
        Color[] baseColors;
        Coroutine flickerRoutine;
        PlayerThrower thrower;
        float invulnerableUntil;
        bool isDead;
        bool isGameOver;
        int enemyLayer;
        bool enemyCollisionIgnored;

        public float CurrentHealth { get; private set; }
        public float MaxHealth => config.maxHealth;
        public int Lives { get; private set; }
        public bool IsDead => isDead;
        public bool IsGameOver => isGameOver;

        void Awake()
        {
            CurrentHealth = config.maxHealth;
            Lives = config.lives;
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
            thrower = GetComponent<PlayerThrower>();
            enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, passThroughEnemies);
        }

        void OnDisable()
        {
            StopFlicker();
        }

        void Update()
        {
            if (passThroughEnemies || enemyLayer < 0) return;

            bool invulnerable = isDead || Time.time < invulnerableUntil || (motor != null && motor.IsDodging);
            if (invulnerable == enemyCollisionIgnored) return;

            Physics2D.IgnoreLayerCollision(gameObject.layer, enemyLayer, invulnerable);
            enemyCollisionIgnored = invulnerable;
        }

        public void Configure(PlayerConfig newConfig)
        {
            if (newConfig != null) config = newConfig;

            CurrentHealth = config.maxHealth;
            Lives = config.lives;
            isDead = false;
            isGameOver = false;
            invulnerableUntil = 0f;
            SetVisualsVisible(true);
            SetPlayerEnabled(true);
        }

        public void GrantInvulnerability(float duration)
        {
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + duration);
        }

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f || CurrentHealth >= config.maxHealth) return;
            CurrentHealth = Mathf.Min(config.maxHealth, CurrentHealth + amount);
            AudioManager.PlaySfx(AudioManager.Sfx.Heal);
        }

        public void TakeDamage(float damage)
        {
            TakeDamage(damage, Vector2.zero);
        }

        public void TakeDamage(DamageInfo info)
        {
            TakeDamage(info.amount);
        }

        public void TakeDamage(float damage, Vector2 knockback)
        {
            if (isDead || Time.time < invulnerableUntil || (motor != null && motor.IsDodging)) return;

            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);
            invulnerableUntil = Time.time + config.invulnerabilityTime;
            StartFlicker(config.invulnerabilityTime);
            AudioManager.PlaySfx(AudioManager.Sfx.Hurt);

            if (knockback.sqrMagnitude > 0.01f && motor != null) motor.ApplyKnockback(knockback);
            if (CurrentHealth <= 0f) Die();
        }

        void Die()
        {
            isDead = true;
            CurrentHealth = 0f;
            Lives--;
            StopFlicker();
            SetPlayerEnabled(false);

            // with a death animation the body stays on screen; otherwise the player just disappears
            PlayerSpriteAnimator animator = GetComponent<PlayerSpriteAnimator>();
            if (animator != null && animator.PlaysDeath)
            {
                if (shooter != null && shooter.HeldWeaponRenderer != null) shooter.HeldWeaponRenderer.enabled = false;
            }
            else
            {
                SetVisualsVisible(false);
            }

            if (Lives <= 0)
            {
                isGameOver = true;
                return;
            }

            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(config.respawnDelay);

            motor.Respawn();
            CurrentHealth = config.maxHealth;
            isDead = false;
            invulnerableUntil = Time.time + config.respawnInvulnerability;
            SetVisualsVisible(true);
            SetPlayerEnabled(true);
        }

        void SetPlayerEnabled(bool enabled)
        {
            motor.enabled = enabled;
            aim.enabled = enabled;
            shooter.enabled = enabled;
            if (thrower != null) thrower.enabled = enabled;
        }

        void SetVisualsVisible(bool visible)
        {
            SetVisualAlpha(1f);
            foreach (SpriteRenderer renderer in renderers) renderer.enabled = visible;
        }

        void StartFlicker(float duration)
        {
            StopFlicker();
            if (duration > 0f) flickerRoutine = StartCoroutine(FlickerRoutine(duration));
        }

        IEnumerator FlickerRoutine(float duration)
        {
            float end = Time.time + duration;
            bool visible = true;
            while (Time.time < end)
            {
                visible = !visible;
                SetVisualAlpha(visible ? 1f : 0.25f);
                yield return new WaitForSeconds(0.06f);
            }

            SetVisualAlpha(1f);
            flickerRoutine = null;
        }

        void StopFlicker()
        {
            if (flickerRoutine != null)
            {
                StopCoroutine(flickerRoutine);
                flickerRoutine = null;
            }
            SetVisualAlpha(1f);
        }

        void SetVisualAlpha(float alpha)
        {
            if (renderers == null || baseColors == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color color = baseColors[i];
                color.a *= alpha;
                renderers[i].color = color;
            }
        }
    }
}
