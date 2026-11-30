using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MobileGameFramework.UI
{
    public sealed class ProfileRows : MonoBehaviour
    {
        public TMP_Text nickname, playerId, stage, storage;
        public Button copy;
        public Button account;
        [System.NonSerialized] public bool allowAccount;
        void Awake() { allowAccount = account != null && account.gameObject.activeSelf; }
    }
}
