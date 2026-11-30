using UnityEngine;
using UnityEngine.UI;

namespace MobileGameFramework.UI
{
    /// <summary>
    /// Portrait에서는 좌우 사이드 버튼을 1열, Landscape에서는 2열로 배치합니다.
    /// Canvas Rect 비율 기준으로 판정하며, 해상도/방향이 바뀔 때만 갱신합니다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ResponsiveSideLayout : MonoBehaviour
    {
        [SerializeField] GridLayoutGroup leftGrid;
        [SerializeField] GridLayoutGroup rightGrid;
        [SerializeField] int portraitColumns = 1;
        [SerializeField] int landscapeColumns = 2;
        [SerializeField] float portraitSideWidth = 180f;
        [SerializeField] float landscapeSideWidth = 310f;

        float _lastWidth = -1f;
        float _lastHeight = -1f;

        RectTransform LayoutRoot => (transform.Find("SafeArea") ?? transform) as RectTransform;

        void OnEnable()
        {
            ApplyIfNeeded(force: true);
        }

        void OnRectTransformDimensionsChange()
        {
            ApplyIfNeeded(force: false);
        }

        void LateUpdate()
        {
            // SafeArea is a child of this Canvas, so its resize does not notify us.
            ApplyIfNeeded(force: false);
        }

        void ApplyIfNeeded(bool force)
        {
            GetReferenceSize(out float width, out float height);
            if (!force && Mathf.Approximately(width, _lastWidth) && Mathf.Approximately(height, _lastHeight))
                return;

            _lastWidth = width;
            _lastHeight = height;

            bool landscape = width > height;
            ApplyOrientation(landscape);
        }

        void GetReferenceSize(out float width, out float height)
        {
            var rt = LayoutRoot;
            if (rt != null)
            {
                var rect = rt.rect;
                if (rect.width > 1f && rect.height > 1f)
                {
                    width = rect.width;
                    height = rect.height;
                    return;
                }
            }

            width = Screen.width;
            height = Screen.height;
        }

        static void ApplyColumns(GridLayoutGroup grid, int columns)
        {
            if (grid == null)
                return;

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Mathf.Max(1, columns);
            LayoutRebuilder.MarkLayoutForRebuild(grid.transform as RectTransform);
        }

        void ApplySideWidth(GridLayoutGroup grid, float width)
        {
            if (grid == null)
                return;

            var rt = grid.transform as RectTransform;
            var size = rt.sizeDelta;
            size.x = width;
            rt.sizeDelta = size;
        }

        void ApplyCenterOffsets(float sideWidth)
        {
            var main = LayoutRoot.Find("MainContent");
            if (main == null)
                return;

            var center = main.Find("CenterContent") as RectTransform;
            if (center == null)
                return;

            if ((leftGrid != null && leftGrid.transform.IsChildOf(center)) ||
                (rightGrid != null && rightGrid.transform.IsChildOf(center)))
                return; // Event columns belong to Home; keep shared tab margins intact.

            // Prefer offsets for side gutters; clear leftover sizeDelta.x from older layouts
            var size = center.sizeDelta;
            size.x = 0f;
            center.sizeDelta = size;
            center.offsetMin = new Vector2(sideWidth, center.offsetMin.y);
            center.offsetMax = new Vector2(-sideWidth, center.offsetMax.y);
        }

        public void SetGrids(GridLayoutGroup left, GridLayoutGroup right)
        {
            leftGrid = left;
            rightGrid = right;
            ApplyIfNeeded(force: true);
        }

        /// <summary>테스트/에디터 검증용: 명시적으로 Portrait/Landscape 열 수를 적용합니다.</summary>
        public void ApplyOrientation(bool landscape)
        {
            int columns = landscape ? landscapeColumns : portraitColumns;
            float sideWidth = landscape ? landscapeSideWidth : portraitSideWidth;
            ApplyColumns(leftGrid, columns);
            ApplyColumns(rightGrid, columns);
            ApplySideWidth(leftGrid, sideWidth);
            ApplySideWidth(rightGrid, sideWidth);
            ApplyCenterOffsets(sideWidth);
        }
    }
}
