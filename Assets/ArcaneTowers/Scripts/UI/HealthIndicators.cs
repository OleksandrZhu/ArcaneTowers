using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public class HealthIndicators : MonoBehaviour
    {
        [SerializeField] private Health health;
        [SerializeField] private Image fill;
        private Canvas barCanvas;
        private RectTransform fillRect;

        private void Start()
        {
            if (health == null) health = GetComponent<Health>();
            if (health == null || fill == null) return;
            barCanvas = fill.GetComponentInParent<Canvas>();
            fillRect = fill.rectTransform;
            health.Changed += UpdateBar;
            UpdateBar(health);
        }

        private void UpdateBar(Health value)
        {
            float fraction = value.MaxHp > 0 ? Mathf.Clamp01((float)value.CurrentHp / value.MaxHp) : 0;
            fill.fillAmount = fraction;
            // A plain Image without a sprite is drawn as a quad.
            Vector2 anchor = fillRect.anchorMax;
            anchor.x = fraction;
            fillRect.anchorMax = anchor;
            fill.color = Color.Lerp(new Color(.9f, .19f, .13f), new Color(.22f, .83f, .35f), fraction);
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
