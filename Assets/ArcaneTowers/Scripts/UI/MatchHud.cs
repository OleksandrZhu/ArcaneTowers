using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public class MatchHud : MonoBehaviour
    {
        [SerializeField] private GameManager match;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private CardSystem cards;
        private Text status;
        private Text hpLabel;
        private Health[] structures;
        private readonly Button[] buttons = new Button[4];
        private readonly Text[] labels = new Text[4];
        private readonly Image[] icons = new Image[4];
        private int selected = -1;
        public int SelectedSlot => selected;
        public CardSystem Cards => cards;
        public void ClearSelection() => selected = -1;

        private RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return rect;
        }

        private Text Label(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset)
        {
            var rect = Box(parent, name, anchor, size, offset);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return text;
        }

        private void Start()
        {
            var audio = gameObject.AddComponent<MatchAudio>();
            audio.Initialize(match, cards);
            var canvas = new GameObject("MatchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.AddComponent<HealthIndicators>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            structures = FindObjectsByType<Health>(FindObjectsSortMode.None);
            hpLabel = Label(canvas.transform, "StructureHP", new Vector2(.5f,1), new Vector2(800,40), new Vector2(0,-68));
            status = Label(canvas.transform, "Status", new Vector2(.5f,1), new Vector2(480,50), new Vector2(0,-30));
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                var rect = Box(canvas.transform, "Card"+i, new Vector2(.5f,0), new Vector2(150,112), new Vector2((i-1.5f)*160,64));
                var image = rect.gameObject.AddComponent<Image>();
                image.color = new Color(.12f,.2f,.3f,.95f);
                buttons[i] = rect.gameObject.AddComponent<Button>();
                buttons[i].targetGraphic = image;
                buttons[i].onClick.AddListener(() => { selected = slot; audio.Select(); });
                labels[i] = Label(rect, "Label", new Vector2(.5f,.5f), new Vector2(145,36), new Vector2(0,-32));
                labels[i].fontSize = 16;
                var iconRect = Box(rect, "Icon", new Vector2(.5f,.5f), new Vector2(50,50), new Vector2(0,19));
                icons[i] = iconRect.gameObject.AddComponent<Image>();
                icons[i].raycastTarget = false;
                icons[i].preserveAspect = true;
            }
        }

        private void Update()
        {
            if (status == null || match == null || energy == null || cards == null) return;
            int seconds = Mathf.CeilToInt(match.TimeRemaining);
            if (hpLabel != null) hpLabel.text = string.Join("   |   ", System.Array.ConvertAll(structures, h => h.name + " " + h.CurrentHp));
            status.text = $"{seconds / 60:00}:{seconds % 60:00}    Energy {Mathf.FloorToInt(energy.Current)}/{energy.Capacity}";
            for (int i = 0; i < 4; i++)
            {
                CardData card = cards.GetCard(i);
                labels[i].text = card == null ? "" : $"{card.displayName}\n{card.cost}";
                icons[i].sprite = card != null ? card.icon : null;
                icons[i].enabled = icons[i].sprite != null;
                buttons[i].interactable = card != null && energy.CanSpend(card.cost);
                buttons[i].image.color = selected == i ? new Color(.65f,.46f,.15f) : card != null ? card.accent : new Color(.12f,.2f,.3f,.95f);
            }
        }
    }
}
