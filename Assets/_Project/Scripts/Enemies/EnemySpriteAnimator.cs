using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Enemies
{
    // Frame-by-frame body animation for a zombie, from the EnemyAnimationSet in its EnemyData:
    // walk/idle, attack, special move, hurt and death. Added by EnemyAgent; does nothing without a set.
    // Zombies come from a pool, so the state resets every time one is enabled or its data changes.
    public sealed class EnemySpriteAnimator : MonoBehaviour
    {
        const float MoveThreshold = 0.15f;

        SpriteRenderer body;
        EnemyAgent agent;
        EnemyHealth health;
        Rigidbody2D rb;
        EnemyAnimationSet set;
        Sprite placeholder;

        Sprite[] stand;
        Sprite[] clip;
        bool clipLoops;
        float clipFps;
        float clipTime;
        float lastHealth;
        float hurtUntil;
        float attackUntil;
        float specialUntil;

        public float DeathDuration => set != null ? set.DeathDuration : 0f;

        public void Bind(SpriteRenderer bodyRenderer, EnemyAgent owner)
        {
            body = bodyRenderer;
            agent = owner;
            health = GetComponent<EnemyHealth>();
            rb = GetComponent<Rigidbody2D>();
            if (body != null) placeholder = body.sprite;
            agent.Attacked += OnAttacked;
            agent.SpecialUsed += OnSpecialUsed;
        }

        void OnDestroy()
        {
            if (agent == null) return;
            agent.Attacked -= OnAttacked;
            agent.SpecialUsed -= OnSpecialUsed;
        }

        void OnEnable()
        {
            set = null;
            clip = null;
            hurtUntil = attackUntil = specialUntil = 0f;
        }

        void OnAttacked()
        {
            if (set == null || !Has(set.attack)) return;
            attackUntil = Time.time + set.attack.Length / Mathf.Max(0.01f, set.attackFps);
            clip = null;
        }

        void OnSpecialUsed()
        {
            if (set == null || !Has(set.special)) return;
            specialUntil = Time.time + set.special.Length / Mathf.Max(0.01f, set.specialFps);
            clip = null;
        }

        void LateUpdate()
        {
            if (body == null || health == null) return;

            EnemyAnimationSet current = health.Data != null ? health.Data.animations : null;
            if (current != set)
            {
                set = current;
                clip = null;
                lastHealth = health.CurrentHealth;
                stand = set == null ? null
                    : Has(set.idle) ? set.idle
                    : Has(set.walk) ? new[] { set.walk[0] }
                    : null;
                if (set == null && placeholder != null) body.sprite = placeholder;
            }
            if (set == null) return;

            bool dead = health.IsDead;
            if (!dead && health.CurrentHealth < lastHealth - 0.01f && Has(set.hurt))
                hurtUntil = Time.time + set.hurt.Length / Mathf.Max(0.01f, set.onceFps);
            lastHealth = health.CurrentHealth;

            float speed = rb != null ? Mathf.Abs(rb.linearVelocity.x) : 0f;
            if (dead && Has(set.death)) Play(set.death, set.onceFps, false);
            else if (Time.time < hurtUntil) Play(set.hurt, set.onceFps, false);
            else if (Time.time < specialUntil) Play(set.special, set.specialFps, false);
            else if (Time.time < attackUntil) Play(set.attack, set.attackFps, false);
            else if (speed > MoveThreshold && Has(set.walk)) Play(set.walk, set.walkFps, true);
            else if (stand != null) Play(stand, set.idleFps, true);

            if (clip == null) return;
            clipTime += Time.deltaTime;
            int frame = Mathf.FloorToInt(clipTime * clipFps);
            frame = clipLoops ? frame % clip.Length : Mathf.Min(frame, clip.Length - 1);
            if (clip[frame] != null) body.sprite = clip[frame];
        }

        void Play(Sprite[] next, float fps, bool loops)
        {
            if (next == clip) return;
            clip = next;
            clipFps = Mathf.Max(0.01f, fps);
            clipLoops = loops;
            clipTime = 0f;
        }

        static bool Has(Sprite[] frames)
        {
            return frames != null && frames.Length > 0;
        }
    }
}
