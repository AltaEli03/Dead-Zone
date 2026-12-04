using DeadZone.Data;
using UnityEngine;

namespace DeadZone.Player
{
    public sealed class PlayerPowerUps : MonoBehaviour
    {
        float damageUntil;
        float speedUntil;
        float fireRateUntil;
        float damageMultiplier = 1f;
        float speedMultiplier = 1f;
        float fireRateMultiplier = 1f;
        string damageLabel = string.Empty;
        string speedLabel = string.Empty;
        string fireRateLabel = string.Empty;
        int damageSecondsShown = -1;
        int speedSecondsShown = -1;
        int fireRateSecondsShown = -1;

        public float DamageMultiplier => Time.time < damageUntil ? damageMultiplier : 1f;
        public float SpeedMultiplier => Time.time < speedUntil ? speedMultiplier : 1f;
        public float FireRateMultiplier => Time.time < fireRateUntil ? fireRateMultiplier : 1f;
        public string ActiveText { get; private set; } = string.Empty;

        public void Apply(PowerUpData data)
        {
            if (data == null) return;

            switch (data.type)
            {
                case PowerUpType.Damage:
                    damageUntil = Time.time + data.duration;
                    damageMultiplier = data.multiplier;
                    damageLabel = data.label;
                    break;
                case PowerUpType.Speed:
                    speedUntil = Time.time + data.duration;
                    speedMultiplier = data.multiplier;
                    speedLabel = data.label;
                    break;
                case PowerUpType.FireRate:
                    fireRateUntil = Time.time + data.duration;
                    fireRateMultiplier = data.multiplier;
                    fireRateLabel = data.label;
                    break;
            }

            damageSecondsShown = speedSecondsShown = fireRateSecondsShown = -1;
            UpdateText();
        }

        void Update()
        {
            UpdateText();
        }

        void UpdateText()
        {
            int damageSeconds = Time.time < damageUntil ? Mathf.CeilToInt(damageUntil - Time.time) : 0;
            int speedSeconds = Time.time < speedUntil ? Mathf.CeilToInt(speedUntil - Time.time) : 0;
            int fireRateSeconds = Time.time < fireRateUntil ? Mathf.CeilToInt(fireRateUntil - Time.time) : 0;
            if (damageSeconds == damageSecondsShown && speedSeconds == speedSecondsShown && fireRateSeconds == fireRateSecondsShown) return;

            damageSecondsShown = damageSeconds;
            speedSecondsShown = speedSeconds;
            fireRateSecondsShown = fireRateSeconds;

            string text = string.Empty;
            if (damageSeconds > 0) text += damageLabel + " " + damageSeconds + "s  ";
            if (speedSeconds > 0) text += speedLabel + " " + speedSeconds + "s  ";
            if (fireRateSeconds > 0) text += fireRateLabel + " " + fireRateSeconds + "s  ";

            ActiveText = text.TrimEnd();
        }
    }
}
