using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Enemies
{
    public sealed class SpitterEnemy : EnemyAgent
    {
        [SerializeField] EnemyAcidProjectile projectilePrefab;
        [SerializeField] AcidPool poolPrefab;
        [SerializeField] Transform firePoint;

        float nextFireTime;

        protected override void OnEnable()
        {
            base.OnEnable();
            nextFireTime = 0f;
        }

        protected override void Tick()
        {
            if (!TargetVisible)
            {
                Idle();
                return;
            }

            EnemyData data = Data;
            if (DistanceToTarget > data.activationRange)
            {
                Idle();
                return;
            }

            Vector2 delta = (Vector2)target.position - (Vector2)transform.position;
            SetFacing(delta.x);

            float distance = Mathf.Abs(delta.x);
            if (distance > data.preferredRange + 0.8f) MoveHorizontal(delta.x, data.moveSpeed);
            else if (distance < data.preferredRange - 1.2f) MoveHorizontal(-delta.x, data.moveSpeed);
            else Idle();

            if (Time.time < nextFireTime) return;

            nextFireTime = Time.time + data.attackCooldown;
            if (InMeleeRange(data) || projectilePrefab == null)
            {
                TryMeleeAttack(data);
                return;
            }

            Fire(data);
            RaiseSpecial();
        }

        void Fire(EnemyData data)
        {
            Vector3 mouth = firePoint != null ? firePoint.localPosition : new Vector3(0.45f, 0.6f, 0f);
            Vector2 origin = firePoint != null
                ? transform.TransformPoint(new Vector3(Mathf.Abs(mouth.x) * facing, mouth.y, 0f))
                : (Vector2)transform.position + Vector2.up * 0.6f;
            Vector2 destination = (Vector2)target.position + Vector2.up * 0.4f;
            EnemyAcidProjectile.Launch(projectilePrefab, poolPrefab, origin, destination, data);
        }
    }
}
