using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public class HealthIndicators : MonoBehaviour
    {
        private class Bar
        {
            public RectTransform root;
            public Image fill;
        }

        private readonly Dictionary<Health, Bar> bars = new Dictionary<Health, Bar>();
        private readonly List<Health> removed = new List<Health>();
        private RectTransform canvasRect;
        private float refreshAt;

        private void Awake() => canvasRect = (RectTransform)transform;

        private Bar CreateBar()
        {
            var root = new GameObject("HealthBar", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)root.transform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(64, 8);
            var background = root.GetComponent<Image>();
            background.color = new Color(.06f,.07f,.09f,.9f);
            background.raycastTarget = false;
            var child = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRect = (RectTransform)child.transform;
            fillRect.SetParent(rect, false);
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(1,1); fillRect.offsetMax = new Vector2(-1,-1);
            var fill = child.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;
            return new Bar { root = rect, fill = fill };
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + .5f;
                foreach (var health in FindObjectsByType<Health>())
                    if (!health.IsDead && !bars.ContainsKey(health)) bars.Add(health, CreateBar());
            }
            var camera = Camera.main;
            removed.Clear();
            foreach (var pair in bars)
            {
                var health = pair.Key;
                var bar = pair.Value;
                if (health == null || health.IsDead)
                {
                    Destroy(bar.root.gameObject);
                    removed.Add(health);
                    continue;
                }
                if (camera == null) { bar.root.gameObject.SetActive(false); continue; }
                float height = health.GetComponent<UnitSide>() != null ? 1.2f : health.name == "Fortress" ? 3.4f : 2.8f;
                Vector3 screen = camera.WorldToScreenPoint(health.transform.position + Vector3.up * height);
                bool visible = screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
                bar.root.gameObject.SetActive(visible);
                if (!visible) continue;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local))
                    bar.root.anchoredPosition = local;
                float fraction = Mathf.Clamp01((float)health.CurrentHp / health.MaxHp);
                bar.fill.fillAmount = fraction;
                bar.fill.color = Color.Lerp(new Color(.9f,.19f,.13f), new Color(.22f,.83f,.35f), fraction);
            }
            foreach (var health in removed) bars.Remove(health);
        }
    }
}