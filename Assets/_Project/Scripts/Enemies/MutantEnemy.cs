using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Enemies
{
    // Big final-level zombie: wanders erratically toward the player, reveals a hidden player nearby,
    // hits up close and, from range, stops to spit acid at the player (blob + puddle, like the spitter).
    public sealed class MutantEnemy : EnemyAgent
    {
        [Header("Acid spit")]
        [SerializeField] EnemyAcidProjectile projectilePrefab;
        [SerializeField] AcidPool poolPrefab;
        [Tooltip("Mouth position while facing right; it is mirrored when facing left.")]
        [SerializeField] Transform firePoint;

        float nextWanderTime;
        float wanderDirection = 1f;
        float nextSpitTime;
        float spitAt = -1f;
        float holdUntil;

        protected override void OnEnable()
        {
            base.OnEnable();
            nextWanderTime = 0f;
            wanderDirection = 1f;
            nextSpitTime = Time.time + 1.5f;
            spitAt = -1f;
            holdUntil = 0f;
        }

        protected override void Tick()
        {
            EnemyData data = Data;

            if (playerVisibility != null && DistanceToTarget <= data.alertRadius)
                playerVisibility.RevealFor(0.4f);

            // the acid leaves the mouth partway through the spit animation
            if (spitAt >= 0f && Time.time >= spitAt)
            {
                spitAt = -1f;
                Spit(data);
            }

            // stands still while spitting
            if (Time.time < holdUntil)
            {
                Idle();
                SetFacing(HorizontalDistance);
                return;
            }

            if (TryStartSpit(data)) return;

            if (Time.time >= nextWanderTime)
            {
                nextWanderTime = Time.time + data.erraticInterval;
                bool engaged = DistanceToTarget <= data.activationRange;
                if (engaged)
                {
                    float toPlayer = Mathf.Sign(HorizontalDistance);
                    wanderDirection = Random.value < 0.7f ? toPlayer : (Random.value < 0.5f ? -1f : 1f);
                }
                else
                {
                    Vector3 home = health.SpawnPosition;
                    float fromHome = transform.position.x - home.x;
                    wanderDirection = Mathf.Abs(fromHome) > 3f
                        ? Mathf.Sign(home.x - transform.position.x)
                        : (Random.value < 0.5f ? -1f : 1f);
                }

                if (Random.value < 0.15f) wanderDirection = 0f;
            }

            if (wanderDirection == 0f) Idle();
            else
            {
                SetFacing(wanderDirection);
                MoveHorizontal(wanderDirection, data.moveSpeed);
            }

            if (InMeleeRange(data)) TryMeleeAttack(data);
        }

        bool TryStartSpit(EnemyData data)
        {
            if (projectilePrefab == null || Time.time < nextSpitTime || !TargetVisible) return false;
            if (DistanceToTarget > data.spitRange || InMeleeRange(data)) return false;

            nextSpitTime = Time.time + data.spitCooldown;
            spitAt = Time.time + data.spitWindup;
            holdUntil = spitAt + 0.3f;
            SetFacing(HorizontalDistance);
            Idle();
            RaiseSpecial();
            return true;
        }

        void Spit(EnemyData data)
        {
            Vector3 mouth = firePoint != null ? firePoint.localPosition : new Vector3(0.5f, 1f, 0f);
            Vector2 origin = transform.TransformPoint(new Vector3(Mathf.Abs(mouth.x) * facing, mouth.y, 0f));
            Vector2 destination = (Vector2)target.position + Vector2.up * 0.4f;
            EnemyAcidProjectile.Launch(projectilePrefab, poolPrefab, origin, destination, data);
        }
    }
}
