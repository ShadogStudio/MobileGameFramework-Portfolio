using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MobileGameFramework.UI
{
    public static class Match3Motion
    {
        public static IEnumerator Exchange(Match3Gem a, Match3Gem b, bool reverse)
        {
            Vector3 delta = a.transform.parent.InverseTransformVector(b.transform.position - a.transform.position);
            Vector3 other = b.transform.parent.InverseTransformVector(a.transform.position - b.transform.position);
            yield return MovePair(a.rectTransform, b.rectTransform, delta, other, false);
            if (reverse) yield return MovePair(a.rectTransform, b.rectTransform, delta, other, true);
        }

        static IEnumerator MovePair(RectTransform a, RectTransform b, Vector3 delta, Vector3 other, bool reverse)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .18f)
            {
                float k = Mathf.SmoothStep(0, 1, t); if (reverse) k = 1 - k;
                a.anchoredPosition = delta * k; b.anchoredPosition = other * k;
                yield return null;
            }
            a.anchoredPosition = reverse ? Vector2.zero : (Vector2)delta;
            b.anchoredPosition = reverse ? Vector2.zero : (Vector2)other;
        }

        public static IEnumerator Remove(Match3Gem[] gems, HashSet<int> matches)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .16f)
            {
                foreach (int i in matches) gems[i].transform.localScale = Vector3.one * (1 - t);
                yield return null;
            }
        }

        public static IEnumerator Fall(Match3Gem[] gems, int[] distances, float pitch)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .32f)
            {
                float k = 1 - Mathf.SmoothStep(0, 1, t);
                for (int i = 0; i < gems.Length; i++)
                    gems[i].rectTransform.anchoredPosition = Vector2.up * (distances[i] * pitch * k);
                yield return null;
            }
            foreach (var gem in gems) gem.rectTransform.anchoredPosition = Vector2.zero;
        }
    }
}
