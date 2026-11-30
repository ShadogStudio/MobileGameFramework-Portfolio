using UnityEngine;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    /// <summary>
    /// Start 버튼·좌우 이벤트는 홈 탭 전용 크롬입니다.
    /// 홈이 아니면 숨기고, 가운데(CenterContent)가 그 자리를 채우도록 레이아웃을 넓힙니다.
    /// Home Toggle.onValueChanged → SetHomeActive(bool)
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyHomeChrome : MonoBehaviour
    {
        [SerializeField] GameObject startButton;
        [SerializeField] GameObject leftUI;
        [SerializeField] GameObject rightUI;
        [SerializeField] RectTransform mainContent;
        [SerializeField] RectTransform centerContent;
        [SerializeField] ResponsiveSideLayout sideLayout;
        [SerializeField] Toggle homeToggle;

        [SerializeField] float topBarHeight = 160f;
        [SerializeField] float homeBottomInset = 310f; // BottomBar with Start
        [SerializeField] float otherBottomInset = 130f; // NavBar only
        [SerializeField] float otherSideInset = 12f; // small margin when sides hidden

        void Start()
        {
            if (homeToggle != null)
                SetHomeActive(homeToggle.isOn);
        }

        public void SetHomeActive(bool home)
        {
            if (startButton != null)
                startButton.SetActive(home);
            if (leftUI != null)
                leftUI.SetActive(home);
            if (rightUI != null)
                rightUI.SetActive(home);

            ApplyMainInsets(home ? homeBottomInset : otherBottomInset);
            ApplyCenterSides(home);
        }

        void ApplyMainInsets(float bottomInset)
        {
            if (mainContent == null)
                return;

            mainContent.anchorMin = Vector2.zero;
            mainContent.anchorMax = Vector2.one;
            mainContent.pivot = new Vector2(0.5f, 0.5f);
            mainContent.offsetMin = new Vector2(0f, bottomInset);
            mainContent.offsetMax = new Vector2(0f, -topBarHeight);
        }

        void ApplyCenterSides(bool home)
        {
            if (centerContent == null)
                return;

            // The current scene places the event columns inside Tab_Home itself.
            // Reserving their width on the shared parent would also shrink Shop/Rank.
            if ((leftUI != null && leftUI.transform.IsChildOf(centerContent)) ||
                (rightUI != null && rightUI.transform.IsChildOf(centerContent)))
            {
                float padding = home ? 0f : otherSideInset;
                centerContent.offsetMin = new Vector2(padding, centerContent.offsetMin.y);
                centerContent.offsetMax = new Vector2(-padding, centerContent.offsetMax.y);
                return;
            }

            if (home && sideLayout != null)
            {
                bool landscape = IsLandscape();
                sideLayout.ApplyOrientation(landscape);
                return;
            }

            float inset = otherSideInset;
            centerContent.offsetMin = new Vector2(inset, centerContent.offsetMin.y);
            centerContent.offsetMax = new Vector2(-inset, centerContent.offsetMax.y);
        }

        bool IsLandscape()
        {
            var root = transform as RectTransform;
            if (root != null && root.rect.width > 1f && root.rect.height > 1f)
                return root.rect.width > root.rect.height;
            return Screen.width > Screen.height;
        }

#if UNITY_EDITOR
        public void EditorBind(
            GameObject start,
            GameObject left,
            GameObject right,
            RectTransform main,
            RectTransform center,
            ResponsiveSideLayout layout)
        {
            startButton = start;
            leftUI = left;
            rightUI = right;
            mainContent = main;
            centerContent = center;
            sideLayout = layout;
        }
#endif
    }
}
