using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MobileGameFramework.UI
{
    [AddComponentMenu("Layout/Shop Section Layout")]
    public sealed class ShopSectionLayout : LayoutGroup
    {
        [Min(1)] public int portraitColumns = 1, landscapeColumns = 2;
        [Min(0)] public float spacing = 16;
        readonly List<Vector4> placements = new List<Vector4>();
        int orientation;
        void Update()
        {
            int value = Screen.width > Screen.height ? 1 : 0;
            if (orientation != value) { orientation = value; SetDirty(); }
        }
        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(padding.horizontal, padding.horizontal, 1, 0);
        }
        float Arrange()
        {
            placements.Clear();
            int columns = Mathf.Max(1, Screen.width > Screen.height ? landscapeColumns : portraitColumns);
            float cell = Mathf.Max(0, (rectTransform.rect.width - padding.horizontal - spacing * (columns - 1)) / columns);
            int column = 0; float y = padding.top, rowHeight = 0;
            foreach (var child in rectChildren)
            {
                var card = child.GetComponent<ProductCard>();
                int span = Mathf.Clamp(card != null ? card.columnSpan : 1, 1, columns);
                if (column > 0 && (column + span > columns || (card != null && card.newRow)))
                { y += rowHeight + spacing; column = 0; rowHeight = 0; }
                float height = Mathf.Max(1, LayoutUtility.GetPreferredHeight(child));
                placements.Add(new Vector4(padding.left + column * (cell + spacing), y, cell * span + spacing * (span - 1), height));
                rowHeight = Mathf.Max(rowHeight, height); column += span;
            }
            return y + rowHeight + padding.bottom;
        }
        public override void CalculateLayoutInputVertical() { float height = Arrange(); SetLayoutInputForAxis(height, height, 0, 1); }
        public override void SetLayoutHorizontal()
        {
            Arrange();
            for (int i = 0; i < rectChildren.Count; i++) SetChildAlongAxis(rectChildren[i], 0, placements[i].x, placements[i].z);
        }
        public override void SetLayoutVertical()
        {
            Arrange();
            for (int i = 0; i < rectChildren.Count; i++) SetChildAlongAxis(rectChildren[i], 1, placements[i].y, placements[i].w);
        }
    }
}
