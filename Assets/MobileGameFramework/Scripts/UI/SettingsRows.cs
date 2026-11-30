using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MobileGameFramework.UI
{
    public sealed class SettingsRows : MonoBehaviour
    {
        public Slider music, effects;
        public Toggle vibration;
        public TMP_Text version;
        public Button help, contact, terms, privacy;
        public Button account;
        [System.NonSerialized] public bool allowAccount;
        void Awake() { allowAccount = account != null && account.gameObject.activeSelf; }
    }
}
