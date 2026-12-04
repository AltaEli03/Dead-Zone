using UnityEngine;

namespace DeadZone.Level
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class ExitZone : MonoBehaviour
    {
        [SerializeField] LevelController levelController;
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Color lockedColor = new Color(0.65f, 0.3f, 0.3f);
        [SerializeField] Color unlockedColor = Color.white;

        Collider2D exitCollider;

        void Awake()
        {
            exitCollider = GetComponent<Collider2D>();
        }

        void Update()
        {
            if (levelController == null) return;
            bool open = levelController.CanExit;
            exitCollider.isTrigger = open;
            if (visual != null) visual.color = open ? unlockedColor : lockedColor;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (other.GetComponentInParent<Player.PlayerMotor>() == null) return;
            if (levelController != null) levelController.TryCompleteLevel();
        }
    }
}
