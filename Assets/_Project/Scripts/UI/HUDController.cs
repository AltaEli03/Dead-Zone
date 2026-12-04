using DeadZone.Data;
using DeadZone.Enemies;
using DeadZone.Level;
using DeadZone.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone.UI
{
    public sealed class HUDController : MonoBehaviour
    {
        [SerializeField] PlayerHealth playerHealth;
        [SerializeField] PlayerShooter shooter;
        [SerializeField] PlayerThrower thrower;
        [SerializeField] PlayerPowerUps powerUps;
        [SerializeField] LevelController levelController;
        [SerializeField] Image healthFill;
        [SerializeField] TMP_Text healthText;
        [SerializeField] TMP_Text livesText;
        [SerializeField] TMP_Text weaponText;
        [SerializeField] TMP_Text enemiesText;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] TMP_Text controlsText;
        [SerializeField] TMP_Text secondaryText;
        [SerializeField] TMP_Text powerUpText;
        [SerializeField] TMP_Text centerMessage;
        [Tooltip("The boss health bar stays hidden until the player is this close to the boss.")]
        [SerializeField] float bossBarRange = 18f;

        static readonly Color CompleteColor = new Color(0.5f, 0.95f, 0.4f);
        static readonly Color StatusColor = new Color(0.95f, 0.85f, 0.35f);
        static readonly Color DeadColor = new Color(0.95f, 0.65f, 0.2f);

        int shownHealth = int.MinValue;
        int shownMaxHealth = int.MinValue;
        int shownLives = int.MinValue;
        int shownRemaining = int.MinValue;
        int shownAmmo = int.MinValue;
        bool shownInfinite;
        WeaponData shownWeapon;
        int shownGrenades = int.MinValue;
        int shownMolotovs = int.MinValue;
        bool shownUseMolotov;
        string shownSecondary = string.Empty;
        string shownPowerUp;
        string shownObjective;
        string shownControls;
        string shownCenter;
        Color shownCenterColor;
        string completionLine;
        RectTransform bossBar;
        Image bossFill;

        void Update()
        {
            if (playerHealth == null) return;

            float max = playerHealth.MaxHealth;
            float current = Mathf.Clamp(playerHealth.CurrentHealth, 0f, max);
            float ratio = max > 0f ? current / max : 0f;

            healthFill.fillAmount = ratio;
            healthFill.color = ratio > 0.5f
                ? new Color(0.35f, 0.8f, 0.35f)
                : ratio > 0.25f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.85f, 0.25f, 0.2f);

            int health = Mathf.CeilToInt(current);
            int maxHealth = Mathf.CeilToInt(max);
            if (health != shownHealth || maxHealth != shownMaxHealth)
            {
                shownHealth = health;
                shownMaxHealth = maxHealth;
                healthText.text = health + " / " + maxHealth;
            }

            if (playerHealth.Lives != shownLives)
            {
                shownLives = playerHealth.Lives;
                livesText.text = "VIDAS: " + shownLives;
            }

            int remaining = levelController != null ? levelController.RemainingZombies : EnemyHealth.ActiveCount;
            if (remaining != shownRemaining)
            {
                shownRemaining = remaining;
                enemiesText.text = "ZOMBIES: " + shownRemaining;
            }

            if (shooter != null)
            {
                WeaponData weapon = shooter.CurrentWeapon;
                int ammo = shooter.CurrentAmmo;
                bool infinite = shooter.HasInfiniteAmmo;
                if (weapon != shownWeapon || ammo != shownAmmo || infinite != shownInfinite)
                {
                    shownWeapon = weapon;
                    shownAmmo = ammo;
                    shownInfinite = infinite;
                    weaponText.text = shooter.WeaponName + (infinite ? " ∞" : " " + ammo);
                }
            }
            else if (shownWeapon != null)
            {
                shownWeapon = null;
                weaponText.text = "PISTOLA ∞";
            }

            if (secondaryText != null)
            {
                if (thrower == null)
                {
                    if (shownSecondary != string.Empty)
                    {
                        shownSecondary = string.Empty;
                        secondaryText.text = shownSecondary;
                    }
                }
                else if (thrower.GrenadeCount != shownGrenades || thrower.MolotovCount != shownMolotovs
                    || thrower.UseMolotov != shownUseMolotov)
                {
                    shownGrenades = thrower.GrenadeCount;
                    shownMolotovs = thrower.MolotovCount;
                    shownUseMolotov = thrower.UseMolotov;
                    shownSecondary = "SECUNDARIA: " + thrower.SecondaryText;
                    secondaryText.text = shownSecondary;
                }
            }

            if (powerUpText != null)
            {
                string power = powerUps != null ? powerUps.ActiveText : string.Empty;
                if (power != shownPowerUp)
                {
                    shownPowerUp = power;
                    powerUpText.text = power;
                }
            }

            if (objectiveText != null)
            {
                string objective = levelController != null ? levelController.ObjectiveText : string.Empty;
                if (objective != shownObjective)
                {
                    shownObjective = objective;
                    objectiveText.text = objective;
                }
            }

            if (controlsText != null)
            {
                string controls = levelController != null && levelController.ShowTutorial ? levelController.ControlsText : string.Empty;
                if (controls != shownControls)
                {
                    shownControls = controls;
                    controlsText.text = controls;
                }
            }

            UpdateCenterMessage();
            UpdateBossBar();
        }

        void UpdateBossBar()
        {
            EnemyHealth boss = levelController != null ? levelController.Boss : null;
            bool nearPlayer = boss != null && playerHealth != null
                && Mathf.Abs(boss.transform.position.x - playerHealth.transform.position.x) <= bossBarRange;
            bool show = boss != null && nearPlayer && !boss.IsDead && boss.gameObject.activeInHierarchy;

            if (bossBar == null)
            {
                if (!show) return;
                BuildBossBar();
            }

            if (bossBar.gameObject.activeSelf != show) bossBar.gameObject.SetActive(show);
            if (!show) return;

            bossFill.fillAmount = boss.HealthRatio;
        }

        void BuildBossBar()
        {
            GameObject root = new GameObject("BossHealthBar", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(transform, false);

            bossBar = root.GetComponent<RectTransform>();
            bossBar.anchorMin = new Vector2(0.5f, 1f);
            bossBar.anchorMax = new Vector2(0.5f, 1f);
            bossBar.pivot = new Vector2(0.5f, 1f);
            bossBar.anchoredPosition = new Vector2(0f, -100f);
            bossBar.sizeDelta = new Vector2(720f, 30f);

            Image background = root.GetComponent<Image>();
            background.sprite = healthFill != null ? healthFill.sprite : null;
            background.color = new Color(0.05f, 0.05f, 0.05f, 0.9f);
            background.raycastTarget = false;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(root.transform, false);
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);

            bossFill = fillGo.GetComponent<Image>();
            bossFill.sprite = healthFill != null ? healthFill.sprite : null;
            bossFill.color = new Color(0.85f, 0.2f, 0.2f);
            bossFill.type = Image.Type.Filled;
            bossFill.fillMethod = Image.FillMethod.Horizontal;
            bossFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            bossFill.raycastTarget = false;

            GameObject nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameGo.transform.SetParent(root.transform, false);
            RectTransform nameRect = nameGo.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0f, 4f);
            nameRect.sizeDelta = new Vector2(0f, 28f);

            TMP_Text label = nameGo.GetComponent<TextMeshProUGUI>();
            label.font = healthText != null ? healthText.font : TMP_Settings.defaultFontAsset;
            label.fontSize = 20f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.95f, 0.85f, 0.35f);
            label.text = "JEFE MUTANTE";
            label.raycastTarget = false;

            bossBar.gameObject.SetActive(false);
        }

        void UpdateCenterMessage()
        {
            if (levelController != null && levelController.LevelComplete)
            {
                if (completionLine != levelController.CompletionMessage)
                {
                    completionLine = levelController.CompletionMessage;
                    SetCenter(completionLine + "\nCargando siguiente nivel...", CompleteColor);
                }
                return;
            }

            completionLine = null;

            if (levelController != null && !string.IsNullOrEmpty(levelController.StatusMessage))
            {
                SetCenter(levelController.StatusMessage, StatusColor);
                return;
            }

            if (playerHealth.IsDead)
            {
                SetCenter("HAS CAÍDO...", DeadColor);
                return;
            }

            SetCenter(string.Empty, shownCenterColor);
        }

        void SetCenter(string message, Color color)
        {
            if (message == shownCenter && color == shownCenterColor) return;

            shownCenter = message;
            shownCenterColor = color;
            centerMessage.text = message;
            centerMessage.color = color;
        }
    }
}
