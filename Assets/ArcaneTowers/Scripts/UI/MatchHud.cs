using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public class MatchHud : MonoBehaviour
    {
        [SerializeField] private GameManager match;
        [SerializeField] private EnergySystem energy;
        [SerializeField] private CardSystem cards;
        [SerializeField] private Vector2 referenceResolution = new Vector2(1280, 720);
        [SerializeField] private Vector2 cardSize = new Vector2(150, 112);
        [SerializeField, Min(0)] private float cardSpacing = 10;
        [SerializeField] private Vector2 iconSize = new Vector2(50, 50);
        [SerializeField] private Vector2 energySize = new Vector2(260, 24);
        [SerializeField] private Vector2 timeSize = new Vector2(200, 50);
        [SerializeField] private Vector2 feedbackSize = new Vector2(460, 48);
        [SerializeField, Min(1)] private int timeFontSize = 24;
        [SerializeField, Min(1)] private int labelFontSize = 16;
        [SerializeField, Min(1)] private int feedbackFontSize = 22;
        [SerializeField, Min(1)] private int energyFontSize = 18;
        [SerializeField, Min(0)] private float feedbackDuration = 2;
        [SerializeField] private Color panelColor = new Color(.12f, .2f, .3f, .95f);
        [SerializeField, Range(0, 1)] private float previewBackgroundOpacity = .3f;
        [SerializeField, Range(.1f, 1)] private float previewScale = .8f;
        [SerializeField] private Color previewColor = new Color(.42f, .44f, .47f);
        [SerializeField] private Color previewMutedOutlineColor = new Color(.5f, .52f, .55f, .45f);
        [SerializeField] private Vector2 previewOutlineDistance = new Vector2(2, -2);
        [SerializeField] private Color selectedColor = new Color(.65f, .46f, .15f);
        [SerializeField] private Color energyColor = new Color(.65f, .35f, .95f);
        [SerializeField] private Color textColor = Color.white;
        private Text status, energyLabel, feedback, nextLabel;
        private Image energyFill, nextIcon, nextBackground;
        private Canvas canvas;
        private readonly Button[] buttons = new Button[CardSystem.HandSize];
        private readonly Text[] labels = new Text[CardSystem.HandSize];
        private readonly Image[] icons = new Image[CardSystem.HandSize];
        private int selected = -1;
        private float feedbackUntil;
        public int SelectedSlot => selected;
        public CardSystem Cards => cards;
        public Canvas Canvas => EnsureCanvas();
        public void ClearSelection(bool playCancel = false)
        {
            if (playCancel && selected >= 0) GetComponent<MatchAudio>()?.Cancel();
            selected = -1;
        }

        private Canvas EnsureCanvas()
        {
            if (canvas != null) return canvas;
            var go = new GameObject("MatchCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = referenceResolution;
            return canvas;
        }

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

        private Text Label(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset, int fontSize)
        {
            var text = Box(parent, name, anchor, size, offset).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = textColor;
            text.raycastTarget = false;
            return text;
        }

        private Image Graphic(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset, Color color)
        {
            var image = Box(parent, name, anchor, size, offset).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void Start()
        {
            var audio = GetComponent<MatchAudio>();
            if (audio == null) audio = gameObject.AddComponent<MatchAudio>();
            audio.Initialize(match, cards);
            Transform root = EnsureCanvas().transform;
            status = Label(root, "Time", new Vector2(.5f, 1), timeSize, new Vector2(0, -timeSize.y * .5f), timeFontSize);
            var energyBar = Graphic(root, "Energy", new Vector2(.5f, 0), energySize,
                new Vector2(0, cardSize.y + energySize.y + 12), panelColor);
            energyFill = Graphic(energyBar.transform, "Fill", new Vector2(0, .5f), energySize, Vector2.zero, energyColor);
            energyFill.rectTransform.pivot = new Vector2(0, .5f);
            energyLabel = Label(energyBar.transform, "Value", new Vector2(.5f, .5f), energySize, Vector2.zero, energyFontSize);
            for (int i = 0; i < CardSystem.HandSize; i++)
            {
                int slot = i;
                var rect = Box(root, "Card" + i, new Vector2(.5f, 0), cardSize,
                    new Vector2((i - CardSystem.HandSize * .5f) * (cardSize.x + cardSpacing), cardSize.y * .5f + cardSpacing));
                var image = rect.gameObject.AddComponent<Image>();
                image.color = panelColor;
                buttons[i] = rect.gameObject.AddComponent<Button>();
                buttons[i].targetGraphic = image;
                buttons[i].onClick.AddListener(() => { selected = slot; audio.Select(); });
                labels[i] = Label(rect, "Label", new Vector2(.5f, .5f), new Vector2(cardSize.x, 36), new Vector2(0, -cardSize.y * .28f), labelFontSize);
                icons[i] = Graphic(rect, "Icon", new Vector2(.5f, .5f), iconSize, new Vector2(0, cardSize.y * .17f), textColor);
                icons[i].preserveAspect = true;
            }
            var next = Graphic(root, "Next", new Vector2(.5f, 0), cardSize * previewScale,
                new Vector2(CardSystem.HandSize * .5f * (cardSize.x + cardSpacing), cardSize.y * .5f + cardSpacing), panelColor);
            nextBackground = next;
            var outline = next.gameObject.AddComponent<Outline>();
            outline.effectColor = previewMutedOutlineColor;
            outline.effectDistance = previewOutlineDistance;
            nextIcon = Graphic(next.transform, "Icon", new Vector2(.5f, .5f), iconSize * previewScale, new Vector2(0, cardSize.y * previewScale * .17f), textColor);
            nextIcon.preserveAspect = true;
            nextLabel = Label(next.transform, "Label", new Vector2(.5f, .5f), new Vector2(cardSize.x, 36) * previewScale, new Vector2(0, -cardSize.y * previewScale * .28f), Mathf.Max(1, Mathf.RoundToInt(labelFontSize * previewScale)));
            feedback = Label(root, "Feedback", new Vector2(.5f, .5f), feedbackSize, Vector2.zero, feedbackFontSize);
            foreach (Health health in Health.Active)
                if (health != null && health.IsStructure && health.GetComponentInChildren<HealthIndicators>() == null)
                    health.gameObject.AddComponent<HealthIndicators>();
        }

        public void ShowResult(PlayResult result)
        {
            if (result != PlayResult.Ok) GetComponent<MatchAudio>()?.Error();
            if (feedback == null) return;
            feedback.text = result switch
            {
                PlayResult.NotEnoughEnergy => "Not enough energy",
                PlayResult.InvalidZone => "Invalid placement zone",
                PlayResult.MatchNotRunning => "Match ended",
                _ => ""
            };
            feedbackUntil = Time.unscaledTime + feedbackDuration;
        }

        private void Update()
        {
            if (status == null || match == null || energy == null || cards == null) return;
            if (match.State != MatchState.Playing) ClearSelection();
            int seconds = Mathf.CeilToInt(match.TimeRemaining);
            status.text = $"{seconds / 60:00}:{seconds % 60:00}";
            energyFill.rectTransform.sizeDelta = new Vector2(energySize.x * Mathf.Clamp01(energy.Current / energy.Capacity), energySize.y);
            energyLabel.text = $"{Mathf.FloorToInt(energy.Current)}/{energy.Capacity}";
            feedback.enabled = Time.unscaledTime < feedbackUntil;
            for (int i = 0; i < CardSystem.HandSize; i++)
            {
                CardData card = cards.GetCard(i);
                labels[i].text = card == null ? "" : $"{card.displayName}  {card.cost}";
                icons[i].sprite = card != null ? card.icon : null;
                icons[i].enabled = icons[i].sprite != null;
                buttons[i].interactable = match.State == MatchState.Playing && card != null && energy.CanSpend(card.cost);
                buttons[i].image.color = selected == i ? selectedColor : card != null ? card.accent : panelColor;
            }
            CardData next = cards.PeekQueue(0);
            nextIcon.sprite = next != null ? next.icon : null;
            nextIcon.enabled = nextIcon.sprite != null;
            Color background = previewColor;
            background.a *= previewBackgroundOpacity;
            nextBackground.color = background;
            nextLabel.text = next != null ? $"{next.displayName} {next.cost}" : "";
        }
    }
}
