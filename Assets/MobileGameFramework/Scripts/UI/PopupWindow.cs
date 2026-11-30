using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    public sealed class PopupWindow : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text message;
        public Transform content;
        public Button close;
        public Button cancel;
        public Button confirm;
        public ScrollRect scroll;
        [System.NonSerialized] public System.Action onResume;

        public void SetMessage(string value) { message.text = value; message.gameObject.SetActive(!string.IsNullOrEmpty(value)); }
        public void SetConfirmLabel(string value) { confirm.GetComponentInChildren<TMP_Text>().text = value; }
    }
}
