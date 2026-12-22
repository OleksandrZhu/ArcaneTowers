using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public class HealthIndicators : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private Image fill;
        [SerializeField] private Color playerColor = new Color(.18f, .55f, 1f);
        [SerializeField] private Color computerColor = new Color(.95f, .22f, .18f);
        [SerializeField] private Color backgroundColor = new Color(.06f, .07f, .09f, .95f);
        [SerializeField] private Vector2 barSize = new Vector2(120, 14);
        [SerializeField, Min(0)] private float heightOffset = .3f;
        [SerializeField, Min(0)] private float cameraForwardOffset = .12f;
        [SerializeField, Min(.001f)] private float worldScale = .01f;
        private Canvas barCanvas;
        private RectTransform fillRect;
        private Vector2 fullAnchor;

        private void Start()
        {
            if (health == null) health = GetComponentInParent<Health>();
            if (health == null) return;
            if (fill == null) CreateBar();
            if (fill == null) return;
            barCanvas = fill.GetComponentInParent<Canvas>();
            if (barCanvas == null) return;
            fillRect = fill.rectTransform;
            fullAnchor = fillRect.anchorMax;
            PositionBar();
            health.Changed += UpdateBar;
            UpdateBar(health);
        }

        private void CreateBar()
        {
            var root = new GameObject("HealthBar", typeof(RectTransform), typeof(Canvas), typeof(Image));
            var rect = (RectTransform)root.transform;
            rect.SetParent(health.transform, false);
            rect.localScale = Vector3.one * worldScale;
            rect.sizeDelta = barSize;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;
            var background = root.GetComponent<Image>();
            background.color = backgroundColor;
            background.raycastTarget = false;
            var child = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var childRect = (RectTransform)child.transform;
            childRect.SetParent(rect, false);
            childRect.anchorMin = Vector2.zero;
            childRect.anchorMax = Vector2.one;
            childRect.offsetMin = childRect.offsetMax = Vector2.zero;
            fill = child.GetComponent<Image>();
            fill.raycastTarget = false;
        }

        private void PositionBar()
        {
            Vector3 anchor = health.transform.position;
            if (TryGetVisualBounds(out Bounds bounds))
                anchor = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            else if (health.TryGetColliderBounds(out bounds))
                anchor = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

            Vector3 cameraOffset = Vector3.zero;
            Camera camera = Camera.main;
            if (camera != null && cameraForwardOffset > 0)
            {
                cameraOffset = camera.transform.position - anchor;
                cameraOffset.y = 0;
                if (cameraOffset.sqrMagnitude > Mathf.Epsilon)
                    cameraOffset = cameraOffset.normalized * cameraForwardOffset;
                else
                    cameraOffset = Vector3.zero;
            }
            barCanvas.transform.position = anchor + Vector3.up * heightOffset + cameraOffset;
        }

        private bool TryGetVisualBounds(out Bounds bounds)
        {
            bounds = default;
            Renderer[] renderers = health.GetComponentsInChildren<Renderer>(true);
            bool found = false;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) continue;
                if (!found) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
                found = true;
            }
            return found;
        }

        private void UpdateBar(Health value)
        {
            float fraction = value.MaxHp > 0 ? Mathf.Clamp01((float)value.CurrentHp / value.MaxHp) : 0;
            Vector2 anchor = fullAnchor;
            anchor.x *= fraction;
            fillRect.anchorMax = anchor;
            fill.color = value.Side == ArenaSide.A ? playerColor : computerColor;
            if (barCanvas != null) barCanvas.enabled = fraction > 0;
        }

        private void LateUpdate()
        {
            if (barCanvas == null) return;
            Camera camera = Camera.main;
            if (camera != null) barCanvas.transform.rotation = camera.transform.rotation;
        }

        private void OnDestroy()
        {
            if (health != null) health.Changed -= UpdateBar;
        }
    }
}
