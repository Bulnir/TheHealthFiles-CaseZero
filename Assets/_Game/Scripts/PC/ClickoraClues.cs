using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HealthFiles.PC
{
    /// <summary>
    /// five hidden "Clickora trail" clues across Days 1-3. Optional: each one found gives +1 bonus,
    /// shows up on the Day 4 board and adds a little to the final score.
    /// </summary>
    public static class ClickoraClues
    {
        public const string D1DecoyFooter = "clk_d1_decoy_footer";
        public const string D2BioLink = "clk_d2_bio_link";
        public const string D2AccountFooter = "clk_d2_account_footer";
        public const string D3FakeCert = "clk_d3_fake_cert";
        public const string D3FileInfo = "clk_d3_file_info";

        public static readonly string[] All = { D1DecoyFooter, D2BioLink, D2AccountFooter, D3FakeCert, D3FileInfo };

        /// <summary>Short line for the Day 4 board note.</summary>
        public static string Describe(string id)
        {
            switch (id)
            {
                case D1DecoyFooter: return "Fake site footer: \"Traffic by CLK Media Network\"";
                case D2BioLink: return "Giulia's bio link goes through clickora.media";
                case D2AccountFooter: return "VitaPulse's data partner programme: Clickora Media";
                case D3FakeCert: return "Fake San Rocco portal: certificate issued to Clickora Media";
                case D3FileInfo: return "Screenshot edited with Clickora Studio by VP Ambassador #114";
                default: return id;
            }
        }

        /// <summary>Pins a clue (once). Shows the "+1 BONUS" notification. Returns true the first time.</summary>
        public static bool Collect(string id)
        {
            CampaignStateManager cs = CampaignStateManager.Instance;
            if (cs == null || !cs.FoundClue(id)) return false;
            int day = Mathf.Max(1, cs.ActiveDay);
            if (day >= 2) cs.AddBonus(day, 1, "Clickora clue pinned");
            else Case01ShiftManager.Instance?.AddBonus(1, "Clickora clue pinned");
            SoundManager.Instance?.Play("evidence_unlock", 0.6f);
            string msg = $"{Describe(id)}.  Trail {cs.ClueCount}/{CampaignStateManager.ClickoraClueTotal}";
            Case01DesktopOS os = Case01DesktopOS.Instance;
            if (os != null && os.IsOpen) os.ShowOSToast("+1 BONUS  ·  CLUE PINNED: THE CLICKORA TRAIL", msg, false, null);
            else CaseZeroHUD.Instance?.ShowToast("Clue pinned: the Clickora trail. " + msg);
            Case01DesktopApps.Instance?.AppendCaseNote("Clickora trail: " + Describe(id));
            return true;
        }
    }

    /// <summary>
    /// Makes a UI element a hidden clue: a soft golden glow and a magnifier hint on hover, click to pin it.
    /// Needs a Graphic with raycastTarget on the same object.
    /// </summary>
    public class ClueHotspot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private string clueId;
        private Graphic graphic;
        private Color baseColor;
        private Text hintText;

        public static ClueHotspot Attach(GameObject go, string clueId)
        {
            if (go == null) return null;
            ClueHotspot h = go.GetComponent<ClueHotspot>();
            if (h == null) h = go.AddComponent<ClueHotspot>();
            h.clueId = clueId;
            h.graphic = go.GetComponent<Graphic>();
            if (h.graphic != null)
            {
                h.graphic.raycastTarget = true;
                h.baseColor = h.graphic.color;
            }
            return h;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (graphic == null) return;
            bool found = CampaignStateManager.Instance != null && CampaignStateManager.Instance.HasClue(clueId);
            graphic.color = found ? baseColor : Color.Lerp(baseColor, new Color(0.85f, 0.62f, 0.16f, 1f), 0.55f);
            if (!found && hintText == null)
            {
                GameObject g = new GameObject("ClueHint", typeof(RectTransform));
                g.transform.SetParent(transform, false);
                hintText = g.AddComponent<Text>();
                Text src = graphic as Text;
                hintText.font = src != null ? src.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                hintText.fontSize = src != null ? Mathf.Max(10, src.fontSize - 2) : 12;
                hintText.color = new Color(0.85f, 0.62f, 0.16f, 1f);
                hintText.alignment = TextAnchor.MiddleRight;
                hintText.raycastTarget = false;
                hintText.text = "🔍 click to pin";
                RectTransform rt = hintText.rectTransform;
                rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(140f, 0f); rt.anchoredPosition = new Vector2(6f, 0f);
            }
            if (hintText != null) hintText.gameObject.SetActive(!found);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (graphic != null) graphic.color = baseColor;
            if (hintText != null) hintText.gameObject.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (ClickoraClues.Collect(clueId) && hintText != null) hintText.gameObject.SetActive(false);
        }
    }
}
