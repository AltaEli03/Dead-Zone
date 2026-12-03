using UnityEngine;

namespace DeadZone.Data
{
    // Body frames for one zombie type. All frames share the same canvas, with the feet at the bottom-center pivot,
    // facing right (the enemy flips the sprite when it walks left). Assign it in the zombie's EnemyData.
    [CreateAssetMenu(fileName = "EnemyAnimations", menuName = "Dead Zone/Enemy Animations")]
    public sealed class EnemyAnimationSet : ScriptableObject
    {
        [Header("Loops")]
        [Tooltip("Optional. Empty = the first walk frame is used while standing still.")]
        public Sprite[] idle;
        public float idleFps = 4f;
        public Sprite[] walk;
        public float walkFps = 8f;

        [Header("Play once")]
        [Tooltip("Melee hit.")]
        public Sprite[] attack;
        public float attackFps = 10f;
        [Tooltip("The type's own move: runner ambush leap, spitter spit...")]
        public Sprite[] special;
        public float specialFps = 10f;
        public Sprite[] hurt;
        [Tooltip("The last frame stays on the ground for Corpse Time before the zombie disappears.")]
        public Sprite[] death;
        public float onceFps = 10f;
        public float corpseTime = 1f;

        public float DeathDuration => death != null && death.Length > 0
            ? death.Length / Mathf.Max(0.01f, onceFps) + corpseTime
            : 0f;
    }
}
