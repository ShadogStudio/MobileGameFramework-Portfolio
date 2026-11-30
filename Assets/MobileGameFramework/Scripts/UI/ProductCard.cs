using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MobileGameFramework.UI
{
    public sealed class ProductCard : MonoBehaviour
    {
        public TMP_Text title, rewards, price;
        public TMP_Text status, badge;
        [HideInInspector] public int columnSpan = 1;
        [HideInInspector] public bool newRow;
        public Image icon, background;
        public Button buy;
    }
}
