using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    /// <summary>
    /// 좌우 이벤트 아이콘 프리팹 뷰.
    /// 배경 / 아이콘 / 띠(Band) / 텍스트를 교체해서 재사용합니다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class EventIconView : MonoBehaviour
    {
        public GameObject claimIndicator;
        [SerializeField] Image background;
        [SerializeField] Image icon;
        [SerializeField] Image band;
        [SerializeField] TextMeshProUGUI label;
        [SerializeField] Button button;

        public Image Background => background;
        public Image Icon => icon;
        public Image Band => band;
        public TextMeshProUGUI Label => label;
        public Button Button => button != null ? button : GetComponent<Button>();

        void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
            if (background == null)
                background = GetComponent<Image>();
        }

        void OnValidate()
        {
            if (button == null)
                button = GetComponent<Button>();
            if (background == null)
                background = GetComponent<Image>();
            if (icon == null)
            {
                var t = transform.Find("Icon");
                if (t != null)
                    icon = t.GetComponent<Image>();
            }
            if (band == null)
            {
                var t = transform.Find("Band");
                if (t != null)
                    band = t.GetComponent<Image>();
            }
            if (label == null)
            {
                var t = transform.Find("Label");
                if (t != null)
                    label = t.GetComponent<TextMeshProUGUI>();
            }
        }

        public void SetBackground(Sprite sprite)
        {
            if (background == null)
                return;
            background.sprite = sprite;
            background.enabled = sprite != null;
        }

        public void SetIcon(Sprite sprite)
        {
            if (icon == null)
                return;
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.preserveAspect = true;
        }

        public void SetBand(Sprite sprite)
        {
            if (band == null)
                return;
            band.sprite = sprite;
            band.enabled = sprite != null;
            band.type = Image.Type.Sliced;
        }

        public void SetText(string text)
        {
            if (label == null)
                return;
            label.text = text ?? string.Empty;
            label.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }

        public void Apply(Sprite backgroundSprite, Sprite iconSprite, Sprite bandSprite, string text)
        {
            SetBackground(backgroundSprite);
            SetIcon(iconSprite);
            SetBand(bandSprite);
            SetText(text);
        }

        /// <summary>배경/아이콘/텍스트만 바꿀 때 (띠는 유지).</summary>
        public void Apply(Sprite backgroundSprite, Sprite iconSprite, string text)
        {
            SetBackground(backgroundSprite);
            SetIcon(iconSprite);
            SetText(text);
        }
    }
}
