using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.PC
{
    /// <summary>
    /// a light version of the Day 0 coach for Days 2-4. While a mail with an unopened link (or attachment)
    /// is waiting, a bouncing arrow points at the Mail button, then at the mail in the list, then at its link.
    /// No mask, nothing blocked: just an arrow and a short label.
    /// </summary>
    public class PcGuideArrow : MonoBehaviour
    {
        public static PcGuideArrow Instance { get; private set; }

        private Case01DesktopOS os;
        private RectTransform root;
        private RectTransform arrow;
        private Text label;
        private RectTransform labelBox;
        private Outline pulse;
        private RectTransform pulsed;

        public static PcGuideArrow EnsureExists()
        {
            if (Instance != null) return Instance;
            Case01DesktopOS desk = Case01DesktopOS.Instance;
            if (desk == null || desk.DesktopRoot == null) return null;
            return desk.gameObject.AddComponent<PcGuideArrow>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            os = GetComponent<Case01DesktopOS>();
            Build();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Build()
        {
            GameObject go = new GameObject("PcGuideArrow", typeof(RectTransform));
            go.transform.SetParent(os.DesktopRoot, false);
            root = go.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(10f, 10f);

            labelBox = MakeBox(root, "Label", new Color(0.39f, 0.12f, 0.17f, 0.97f));
            labelBox.pivot = new Vector2(0.5f, 0f);
            labelBox.sizeDelta = new Vector2(320f, 40f);
            Outline lo = labelBox.gameObject.AddComponent<Outline>();
            lo.effectColor = new Color(0.96f, 0.82f, 0.46f, 1f); lo.effectDistance = new Vector2(2f, -2f);
            GameObject lg = new GameObject("T", typeof(RectTransform));
            lg.transform.SetParent(labelBox, false);
            label = lg.AddComponent<Text>();
            label.font = os.UiFont != null ? os.UiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 18; label.fontStyle = FontStyle.Bold; label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            RectTransform lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.offsetMin = new Vector2(10f, 0f); lr.offsetMax = new Vector2(-10f, 0f);

            GameObject ag = new GameObject("Arrow", typeof(RectTransform));
            ag.transform.SetParent(root, false);
            Text at = ag.AddComponent<Text>();
            at.font = label.font; at.fontSize = 46; at.color = new Color(0.96f, 0.82f, 0.46f, 1f);
            at.alignment = TextAnchor.MiddleCenter; at.raycastTarget = false; at.text = "▼";
            arrow = at.rectTransform;
            arrow.sizeDelta = new Vector2(60f, 50f);
            root.gameObject.SetActive(false);
        }

        private static RectTransform MakeBox(Transform parent, string name, Color c)
        {
            GameObject g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            Image img = g.AddComponent<Image>();
            img.color = c; img.raycastTarget = false;
            Sprite s = Case01IconLibrary.CrispCardSprite;
            if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; }
            return g.GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            RectTransform target = null;
            string text = null;
            bool pointDown = true;
            int day = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ActiveDay : 1;
            Case01DesktopApps apps = Case01DesktopApps.Instance;

            if (day >= 2 && os != null && os.IsOpen && !os.IsTransitioning && !os.IsTakeoverActive && apps != null)
            {
                string mailId = apps.PendingLinkMailId;
                if (!string.IsNullOrEmpty(mailId))
                {
                    string sender = apps.SenderOf(mailId);
                    string first = string.IsNullOrEmpty(sender) ? "New mail" : sender.Split(' ')[0];
                    if (os.ActiveAppId != "mail" && os.ActiveAppId != "browser" && !HostedAppActive())
                    {
                        target = os.GetTutorialAnchor("taskbar:mail");
                        text = $"New mail from {first}: open Mail";
                    }
                    else if (os.ActiveAppId == "mail")
                    {
                        if (apps.SelectedMailId != mailId)
                        {
                            target = apps.GetTutorialAnchor("mail_item:" + mailId);
                            text = $"Open {first}'s mail";
                            pointDown = false;
                        }
                        else
                        {
                            target = apps.FirstLinkButton;
                            text = "Click the link";
                        }
                    }
                }
            }

            SetPulse(text == "Click the link" ? target : null);
            if (target == null || string.IsNullOrEmpty(text))
            {
                if (root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            root.SetAsLastSibling();
            label.text = text;
            labelBox.sizeDelta = new Vector2(Mathf.Max(220f, text.Length * 10.5f + 40f), 40f);

            // Place above (or to the right of) the target, in the desktop root's local space.
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            RectTransform parent = os.DesktopRoot;
            Vector2 topCenter = parent.InverseTransformPoint((corners[1] + corners[2]) * 0.5f);
            Vector2 rightMid = parent.InverseTransformPoint((corners[2] + corners[3]) * 0.5f);
            float bob = Mathf.Sin(Time.unscaledTime * 6f) * 7f;
            root.anchoredPosition = Vector2.zero;
            if (pointDown)
            {
                ((RectTransform)root).localPosition = new Vector3(topCenter.x, topCenter.y, 0f);
                arrow.localRotation = Quaternion.identity;
                arrow.anchoredPosition = new Vector2(0f, 30f + bob);
                labelBox.anchoredPosition = new Vector2(0f, 58f + bob);
            }
            else
            {
                ((RectTransform)root).localPosition = new Vector3(rightMid.x, rightMid.y, 0f);
                arrow.localRotation = Quaternion.Euler(0f, 0f, -90f);
                arrow.anchoredPosition = new Vector2(34f + bob, 0f);
                labelBox.anchoredPosition = new Vector2(64f + labelBox.sizeDelta.x * 0.5f + bob, -20f);
            }
        }

        private bool HostedAppActive() => os != null && os.HasHostedApp(os.ActiveAppId);

        private void SetPulse(RectTransform target)
        {
            if (pulsed != target && pulse != null) { Destroy(pulse); pulse = null; }
            pulsed = target;
            if (target == null) return;
            if (pulse == null) pulse = target.gameObject.AddComponent<Outline>();
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            pulse.effectColor = new Color(0.96f, 0.82f, 0.46f, 0.35f + 0.65f * k);
            pulse.effectDistance = new Vector2(3f, -3f);
        }
    }
}
