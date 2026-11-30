using UnityEngine;
using UnityEngine.EventSystems;

namespace MobileGameFramework.UI
{
    // Button keeps tap/keyboard handling. A drag cancels its pending click.
    public sealed class Match3TileInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Match3Game game;
        public int cell;
        int pointer;
        bool tracking, dragged, sent;
        Vector2 start;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || tracking) return;
            if (!game.TryBeginPointer(e.pointerId)) { e.eligibleForClick = false; return; }
            pointer = e.pointerId; tracking = true; dragged = sent = false; start = e.position;
        }

        public void OnBeginDrag(PointerEventData e) { if (tracking && pointer == e.pointerId) dragged = true; }
        public void OnDrag(PointerEventData e)
        {
            if (!tracking || pointer != e.pointerId) return;
            dragged = true; e.eligibleForClick = false;
            if (sent) return;
            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, start, e.pressEventCamera, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out var b);
            Vector2 delta = b - a;
            float threshold = Mathf.Max(12, Mathf.Min(rect.rect.width, rect.rect.height) * .25f);
            if (Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) < threshold) return;
            sent = true;
            int dx = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? (delta.x > 0 ? 1 : -1) : 0;
            int dy = dx == 0 ? (delta.y > 0 ? -1 : 1) : 0;
            game.Swipe(cell, dx, dy);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!tracking || pointer != e.pointerId) { e.eligibleForClick = false; return; }
            if (dragged) e.eligibleForClick = false;
            tracking = false; game.EndPointer(pointer);
        }
        public void OnEndDrag(PointerEventData e) { OnPointerUp(e); }
        void OnDisable() { if (tracking && game != null) game.EndPointer(pointer); tracking = false; }
    }
}
