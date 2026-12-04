using System.Collections.Generic;
using DeadZone.Enemies;
using DeadZone.Level;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone.UI
{
    public sealed class ZombieRadar : MonoBehaviour
    {
        const float Range = 25f;
        const float BarWidth = 420f;
        const float BossHealth = 1000f;
        const float BarY = 110f;

        static readonly Color BarColor = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color PlayerColor = Color.white;
        static readonly Color ZombieColor = new Color(0.9f, 0.2f, 0.2f);
        static readonly Color BossColor = new Color(1f, 0.6f, 0.1f);

        readonly List<Image> dots = new List<Image>();
        RectTransform bar;
        TMP_Text leftText;
        TMP_Text rightText;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Attach()
        {
            if (FindFirstObjectByType<LevelController>() == null) return;
            new GameObject("ZombieRadar").AddComponent<ZombieRadar>();
        }

        void Awake()
        {
            Canvas canvas = new GameObject("ZombieRadarCanvas", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            bar = Make("Bar", canvas.transform, new Vector2(BarWidth, 12f), new Vector2(0f, -BarY));
            bar.gameObject.AddComponent<Image>().color = BarColor;

            Make("PlayerMark", bar, new Vector2(2f, 18f), Vector2.zero).gameObject.AddComponent<Image>().color = PlayerColor;

            leftText = MakeText("LeftCount", canvas.transform, new Vector2(-BarWidth / 2f - 10f, -BarY), TextAlignmentOptions.Right);
            rightText = MakeText("RightCount", canvas.transform, new Vector2(BarWidth / 2f + 10f, -BarY), TextAlignmentOptions.Left);
        }

        void Update()
        {
            GameObject player = GameObject.FindWithTag("Player");
            bool visible = player != null;
            bar.gameObject.SetActive(visible);
            leftText.gameObject.SetActive(visible);
            rightText.gameObject.SetActive(visible);
            if (!visible) return;

            float px = player.transform.position.x;
            int used = 0;
            int left = 0;
            int right = 0;

            foreach (EnemyHealth enemy in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            {
                if (enemy.IsDead) continue;

                float dx = enemy.transform.position.x - px;
                if (Mathf.Abs(dx) > Range)
                {
                    if (dx < 0f) left++;
                    else right++;
                    continue;
                }

                Image dot = GetDot(used++);
                dot.rectTransform.anchoredPosition = new Vector2(dx / Range * BarWidth / 2f, 0f);
                bool boss = enemy.MaxHealth >= BossHealth;
                dot.color = boss ? BossColor : ZombieColor;
                dot.rectTransform.sizeDelta = boss ? new Vector2(10f, 14f) : new Vector2(6f, 10f);
            }

            for (int i = used; i < dots.Count; i++) dots[i].gameObject.SetActive(false);

            leftText.text = "◀ " + left;
            rightText.text = right + " ▶";
        }

        Image GetDot(int index)
        {
            if (index < dots.Count)
            {
                dots[index].gameObject.SetActive(true);
                return dots[index];
            }

            Image dot = Make("Dot" + index, bar, new Vector2(6f, 10f), Vector2.zero).gameObject.AddComponent<Image>();
            dots.Add(dot);
            return dot;
        }

        static RectTransform Make(string name, Transform parent, Vector2 size, Vector2 position)
        {
            RectTransform rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        static TMP_Text MakeText(string name, Transform parent, Vector2 position, TextAlignmentOptions alignment)
        {
            RectTransform rt = Make(name, parent, new Vector2(120f, 30f), position);
            TMP_Text text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = 22f;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
        }
    }
}
