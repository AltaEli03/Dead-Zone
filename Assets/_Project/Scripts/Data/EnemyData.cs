using UnityEngine;

namespace DeadZone.Data
{
    // The numbers stay fixed: the EnemyData assets store the kind as a number.
    public enum EnemyKind
    {
        Common = 0,
        Runner = 1,
        Spitter = 3,
        Armored = 5,
        Mutant = 7
    }

    [CreateAssetMenu(fileName = "EnemyData", menuName = "Dead Zone/Enemy Data")]
    public sealed class EnemyData : ScriptableObject
    {
        public string label = "Zombi común";
        public EnemyKind kind = EnemyKind.Common;

        [Tooltip("Optional body animations. Empty = the prefab's single sprite.")]
        public EnemyAnimationSet animations;

        [Header("Combat")]
        public float maxHealth = 30f;
        public float moveSpeed = 2.2f;
        public float attackDamage = 10f;
        public float attackRange = 1.1f;
        public float attackCooldown = 0.8f;
        public float headshotMultiplier = 2f;
        public float knockbackForce = 6f;
        public float knockbackUp = 2f;
        public float activationRange = 20f;

        [Header("Movement")]
        public float ambushRange = 6f;
        public float jumpVelocity = 8f;
        public float turnDelay = 0.8f;
        public float erraticInterval = 0.6f;

        [Header("Spitter / Mutant acid")]
        public float preferredRange = 6f;
        public float projectileSpeed = 9f;
        public float projectileGravity = 3f;
        public float acidDamage = 8f;
        public float acidDuration = 3f;
        public float acidRadius = 0.9f;

        [Header("Armored / Mutant")]
        public float shieldBlockAngle = 90f;
        public float alertRadius = 6f;

        [Header("Mutant spit")]
        [Tooltip("Seconds between acid spits.")]
        public float spitCooldown = 3.5f;
        [Tooltip("Farthest distance it spits from.")]
        public float spitRange = 9f;
        [Tooltip("Wind-up before the acid leaves the mouth (matches the spit animation).")]
        public float spitWindup = 0.3f;
    }
}
