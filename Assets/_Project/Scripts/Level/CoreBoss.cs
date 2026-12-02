using DeadZone.Core;
using DeadZone.Enemies;
using UnityEngine;

namespace DeadZone.Level
{
    public sealed class CoreBoss : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 1000f;
        [SerializeField] LevelController levelController;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] float openDuration = 5f;
        [SerializeField] float closedDuration = 6f;
        [SerializeField] float activationRange = 14f;
        [SerializeField] Color closedColor = new Color(0.25f, 0.55f, 0.3f);
        [SerializeField] Color openColor = new Color(0.6f, 1f, 0.45f);

        float currentHealth;
        float closeTime;
        float nextOpenTime;
        bool open;
        bool started;
        bool dead;
        Transform target;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsOpen => open;
        public bool IsDead => dead;

        void Start()
        {
            currentHealth = maxHealth;
            if (visual != null) visual.color = closedColor;
        }

        void Update()
        {
            if (dead) return;

            if (!started)
            {
                FindTarget();
                if (target != null && Vector2.Distance(target.position, transform.position) <= activationRange)
                {
                    started = true;
                    nextOpenTime = Time.time + closedDuration;
                    if (levelController != null) levelController.ShowStatus("NÚCLEO PROTEGIDO");
                }
                return;
            }

            if (open)
            {
                if (Time.time < closeTime) return;
                open = false;
                if (visual != null) visual.color = closedColor;
                nextOpenTime = Time.time + closedDuration;
                return;
            }

            if (Time.time >= nextOpenTime) Open();
        }

        void FindTarget()
        {
            if (target != null) return;
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
        }

        void Open()
        {
            open = true;
            closeTime = Time.time + openDuration;
            if (visual != null) visual.color = openColor;
            AudioManager.PlaySfx(AudioManager.Sfx.Core);
            if (levelController != null) levelController.ShowStatus("NÚCLEO VULNERABLE");
        }

        public void TakeDamage(float damage)
        {
            TakeDamage(new DamageInfo(damage, transform.position, true));
        }

        public void TakeDamage(DamageInfo info)
        {
            if (dead || !open) return;

            currentHealth -= info.amount;
            AudioManager.PlaySfx(AudioManager.Sfx.Core);
            if (currentHealth <= 0f) Die();
        }

        void Die()
        {
            dead = true;
            open = false;
            currentHealth = 0f;
            AudioManager.PlaySfx(AudioManager.Sfx.Explosion);
            if (visual != null) visual.enabled = false;
            if (levelController != null) levelController.NotifyCoreDestroyed();
        }
    }
}
