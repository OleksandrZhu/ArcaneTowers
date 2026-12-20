using UnityEngine;
using UnityEngine.UI;

namespace ArcaneTowers
{
    public class MatchResultView : MonoBehaviour
    {
        [SerializeField] private GameManager match;
        [SerializeField] private Vector2 titleSize = new Vector2(400, 80);
        [SerializeField] private Vector2 summarySize = new Vector2(420, 45);
        [SerializeField] private Vector2 buttonSize = new Vector2(180, 55);
        [SerializeField] private Vector2 titleOffset = new Vector2(0, 60);
        [SerializeField] private Vector2 summaryOffset = new Vector2(0, 5);
        [SerializeField] private Vector2 buttonOffset = new Vector2(0, -60);
        [SerializeField, Min(1)] private int titleFontSize = 42;
        [SerializeField, Min(1)] private int summaryFontSize = 20;
        [SerializeField, Min(1)] private int buttonFontSize = 24;
        [SerializeField] private Color panelColor = new Color(.04f, .07f, .12f, .85f);
        [SerializeField] private Color buttonColor = new Color(.15f, .3f, .5f);
        [SerializeField] private Color textColor = Color.white;
        private GameObject panel;
        private Text title;
        private Text summary;
        private CardSystem playerCards;
        private int cardsPlayed;

        private void OnEnable()
        {
            if (match != null) match.Finished += Show;
        }

        private void OnDisable()
        {
            if (match != null) match.Finished -= Show;
        }

        private void Start()
        {
            var hud = FindAnyObjectByType<MatchHud>();
            playerCards = hud != null ? hud.Cards : null;
            if (playerCards != null) playerCards.Changed += CountCard;
            if (hud == null) return;
            Canvas canvas = hud.Canvas;
            panel = new GameObject("ResultPanel", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)panel.transform;
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = panelColor;
            var text = new GameObject("Title", typeof(RectTransform), typeof(Text));
            var tr = (RectTransform)text.transform;
            tr.SetParent(rect, false); tr.anchorMin = tr.anchorMax = new Vector2(.5f,.5f);
            tr.sizeDelta = titleSize; tr.anchoredPosition = titleOffset;
            title = text.GetComponent<Text>(); title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title.fontSize = titleFontSize; title.color = textColor; title.alignment = TextAnchor.MiddleCenter;
            var details = new GameObject("Summary", typeof(RectTransform), typeof(Text));
            var dr = (RectTransform)details.transform;
            dr.SetParent(rect, false); dr.anchorMin = dr.anchorMax = new Vector2(.5f,.5f);
            dr.sizeDelta = summarySize; dr.anchoredPosition = summaryOffset;
            summary = details.GetComponent<Text>(); summary.font = title.font;
            summary.fontSize = summaryFontSize; summary.color = textColor; summary.alignment = TextAnchor.MiddleCenter;
            var button = new GameObject("Restart", typeof(RectTransform), typeof(Image), typeof(Button));
            var br = (RectTransform)button.transform;
            br.SetParent(rect, false); br.anchorMin = br.anchorMax = new Vector2(.5f,.5f);
            br.sizeDelta = buttonSize; br.anchoredPosition = buttonOffset;
            button.GetComponent<Image>().color = buttonColor;
            var b = button.GetComponent<Button>(); b.targetGraphic = button.GetComponent<Image>();
            b.onClick.AddListener(() => match.Restart());
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var lr = (RectTransform)label.transform; lr.SetParent(br, false);
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = lr.offsetMax = Vector2.zero;
            var lt = label.GetComponent<Text>(); lt.font = title.font; lt.fontSize = buttonFontSize;
            lt.color = textColor; lt.alignment = TextAnchor.MiddleCenter; lt.text = "Restart";
            panel.SetActive(false);
            if (match != null && match.State == MatchState.Finished) Show(match.Result);
        }

        private void CountCard() => cardsPlayed++;

        private void OnDestroy()
        {
            if (playerCards != null) playerCards.Changed -= CountCard;
        }

        private void Show(MatchResult result)
        {
            if (panel == null) return;
            title.text = result.ToString();
            if (summary != null) summary.text = $"Cards played: {cardsPlayed}";
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
        }
    }
}
