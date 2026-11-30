using UnityEngine;

namespace MobileGameFramework.UI
{
    /// <summary>Attach to a stretch RectTransform directly under a screen-space root Canvas.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaPanel : MonoBehaviour
    {
        RectTransform panel;
        Canvas rootCanvas;
        Rect lastSafeArea;
        Rect lastViewport;
        bool applied;

        void OnEnable()
        {
            panel = (RectTransform)transform;
            var canvas = GetComponentInParent<Canvas>();
            rootCanvas = canvas != null ? canvas.rootCanvas : null;
            applied = false;
            Refresh();
        }

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (panel == null || rootCanvas == null || rootCanvas.renderMode == RenderMode.WorldSpace)
                return;

            Apply(Screen.safeArea, rootCanvas.pixelRect);
        }

        // Kept separate so Editor verification can exercise asymmetric cutouts without a device.
        void Apply(Rect safeArea, Rect viewport)
        {
            if (viewport.width <= 0f || viewport.height <= 0f || safeArea.width <= 0f || safeArea.height <= 0f)
                return; // Ignore transient invalid sizes during rotation.
            if (applied && lastSafeArea == safeArea && lastViewport == viewport)
                return;

            var min = new Vector2(
                Mathf.Clamp01((safeArea.xMin - viewport.xMin) / viewport.width),
                Mathf.Clamp01((safeArea.yMin - viewport.yMin) / viewport.height));
            var max = new Vector2(
                Mathf.Clamp01((safeArea.xMax - viewport.xMin) / viewport.width),
                Mathf.Clamp01((safeArea.yMax - viewport.yMin) / viewport.height));
            if (max.x <= min.x || max.y <= min.y)
                return;

            applied = true;
            lastSafeArea = safeArea;
            lastViewport = viewport;
            panel.anchorMin = min;
            panel.anchorMax = max;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
        }
    }
}
