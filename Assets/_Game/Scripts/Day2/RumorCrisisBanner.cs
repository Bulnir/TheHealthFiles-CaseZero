using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// "BREAKING" news strip shown the moment the Rumor Meter reaches 100% (Days 2-3). It appears at once, even
    /// over an open conversation, so the player sees that the mistakes had a consequence. Hides itself after a few
    /// seconds; it never blocks clicks.
    /// </summary>
    public class RumorCrisisBanner : MonoBehaviour
    {
        private static readonly Color BreakingRed = new Color(0.62f, 0.09f, 0.12f, 0.97f);
        private static readonly Color TickerDark = new Color(0.08f, 0.06f, 0.07f, 0.95f);

        /// <summary>Shows the strip on top of the given canvas for a few seconds.</summary>
        public static void Show(Transform canvasRoot, string headline, string ticker, float seconds = 7f)
        {
            if (canvasRoot == null) return;
            RectTransform root = CaseUI.MakePanel(canvasRoot, "RumorCrisisBanner", new Color(0f, 0f, 0f, 0f), false);
            root.anchorMin = new Vector2(0f, 1f);
            root.anchorMax = new Vector2(1f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(0f, 92f);
            root.anchoredPosition = new Vector2(0f, -70f);
            root.SetAsLastSibling();

            RectTransform tag = CaseUI.MakePanel(root, "BreakingTag", BreakingRed, false);
            tag.anchorMin = new Vector2(0f, 0.42f);
            tag.anchorMax = new Vector2(1f, 1f);
            tag.offsetMin = tag.offsetMax = Vector2.zero;
            Text head = CaseUI.MakeText(tag, "<b>BREAKING  ·  </b>" + headline, 22, Color.white, TextAnchor.MiddleCenter);
            CaseUI.Fill(head.rectTransform, 8f);

            RectTransform bar = CaseUI.MakePanel(root, "Ticker", TickerDark, false);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0.42f);
            bar.offsetMin = bar.offsetMax = Vector2.zero;
            Text tick = CaseUI.MakeText(bar, ticker, 15, new Color(0.96f, 0.85f, 0.55f, 1f), TextAnchor.MiddleCenter);
            CaseUI.Fill(tick.rectTransform, 6f);

            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            RumorCrisisBanner banner = root.gameObject.AddComponent<RumorCrisisBanner>();
            banner.StartCoroutine(banner.Run(group, root, seconds));
        }

        private IEnumerator Run(CanvasGroup group, RectTransform root, float seconds)
        {
            // Slide down + flash, hold, fade out.
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.35f);
                root.anchoredPosition = new Vector2(0f, Mathf.Lerp(30f, -70f, 1f - (1f - k) * (1f - k)));
                group.alpha = k;
                yield return null;
            }
            for (int i = 0; i < 3; i++)
            {
                group.alpha = 0.55f;
                yield return new WaitForSecondsRealtime(0.08f);
                group.alpha = 1f;
                yield return new WaitForSecondsRealtime(0.12f);
            }
            yield return new WaitForSecondsRealtime(Mathf.Max(1f, seconds));
            t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.5f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
