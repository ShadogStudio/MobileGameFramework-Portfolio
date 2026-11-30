using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    // Presentation only. All progression and spending decisions stay in Match3Game.
    public sealed class Match3RoundPanel
    {
        public RectTransform Root { get; }
        public RectTransform Card { get; }
        public TMP_Text Heading { get; }
        public TMP_Text Metric { get; }
        public TMP_Text Detail { get; }
        public TMP_Text Status { get; }
        public Button Primary { get; }
        public Button Secondary { get; }
        readonly TMP_Text caption, primaryLabel, secondaryLabel;
        readonly Image accent;
        public bool Visible => Root.gameObject.activeSelf;

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false); rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }

        public Match3RoundPanel(RectTransform parent, TMP_FontAsset font, TMP_Text template)
        {
            Root = Rect("RoundOverlay", parent, Vector2.zero, Vector2.one);
            Root.gameObject.AddComponent<Image>().color = new Color(0.02f, .04f, .09f, .94f);
            Card = Rect("RoundCard", Root, Vector2.one * .5f, Vector2.one * .5f);
            Card.gameObject.AddComponent<Image>().color = new Color32(27, 39, 65, 255);
            accent = Rect("Accent", Card, new Vector2(0, .985f), Vector2.one).gameObject.AddComponent<Image>();

            TMP_Text Label(string name, float bottom, float top, int size)
            {
                TMP_Text text;
                if (template != null) text = UnityEngine.Object.Instantiate(template, Card);
                else text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                text.transform.SetParent(Card, false); text.name = name;
                var r = text.rectTransform; r.anchorMin = new Vector2(.07f, bottom); r.anchorMax = new Vector2(.93f, top);
                r.offsetMin = r.offsetMax = Vector2.zero;
                text.font = font; text.text = ""; text.fontSize = size; text.fontSizeMax = size; text.fontSizeMin = 18;
                text.enableAutoSizing = true; text.alignment = TextAlignmentOptions.Center;
                text.color = new Color32(236, 241, 255, 255); text.raycastTarget = false;
                text.gameObject.SetActive(true); return text;
            }

            caption = Label("Caption", .89f, .95f, 24);
            Heading = Label("Heading", .77f, .88f, 52);
            Metric = Label("Metric", .58f, .74f, 54);
            Detail = Label("Detail", .37f, .55f, 29);
            Status = Label("Status", .25f, .36f, 25);

            Button ActionButton(string name, float bottom, float top, out TMP_Text label)
            {
                var rect = Rect(name, Card, new Vector2(.09f, bottom), new Vector2(.91f, top));
                var image = rect.gameObject.AddComponent<Image>();
                var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                var colors = button.colors; colors.highlightedColor = new Color(.85f, .95f, 1);
                colors.pressedColor = new Color(.65f, .78f, .86f); colors.disabledColor = new Color(.45f, .48f, .53f);
                button.colors = colors;
                label = Label(name + "Label", 0, 1, 30); label.transform.SetParent(rect, false);
                label.rectTransform.anchorMin = new Vector2(.04f, .05f); label.rectTransform.anchorMax = new Vector2(.96f, .95f);
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                return button;
            }
            Primary = ActionButton("Primary", .12f, .23f, out primaryLabel);
            Secondary = ActionButton("Secondary", .02f, .10f, out secondaryLabel);
            Secondary.image.color = new Color32(44, 58, 88, 255);
            Hide();
        }

        public void Show(string stage, string heading, string metric, string detail, string status,
            Color tint, string primary, Action action, string secondary = null, Action secondaryAction = null)
        {
            caption.text = stage; Heading.text = heading; Metric.text = metric; Detail.text = detail; Status.text = status;
            accent.color = tint; Metric.color = tint; Primary.image.color = tint;
            primaryLabel.color = new Color32(15, 29, 43, 255);
            primaryLabel.text = primary; secondaryLabel.text = secondary ?? "";
            Primary.onClick.RemoveAllListeners(); Secondary.onClick.RemoveAllListeners();
            Primary.onClick.AddListener(() => action?.Invoke());
            Secondary.onClick.AddListener(() => secondaryAction?.Invoke());
            Primary.interactable = action != null;
            Secondary.gameObject.SetActive(secondaryAction != null);
            Root.gameObject.SetActive(true); Root.SetAsLastSibling();
        }

        public void Arrange(Vector2 available)
        {
            Card.sizeDelta = new Vector2(Mathf.Min(880, available.x * .90f), Mathf.Min(900, available.y * .88f));
        }
        public void Hide() { Root.gameObject.SetActive(false); }
    }
}
