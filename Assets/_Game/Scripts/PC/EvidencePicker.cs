using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.PC
{
    /// <summary>
    /// "Attach evidence" chooser used by Vito's chat. Lists the collected evidence cards (optionally filtered),
    /// one click selects, SEND attaches. Built on the HealthOS desktop canvas (1920x1080).
    /// </summary>
    public class EvidencePicker : MonoBehaviour
    {
        private RectTransform panel;
        private RectTransform listRoot;
        private Text titleText;
        private Button sendBtn;
        private Font font;
        private Action<string> onSend;
        private string selectedId;
        private readonly List<(string id, Image bg)> rows = new List<(string, Image)>();

        public bool IsOpen => panel != null && panel.gameObject.activeInHierarchy;

        public static EvidencePicker Create(RectTransform parent, Font uiFont)
        {
            GameObject go = new GameObject("EvidencePicker", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            EvidencePicker p = go.AddComponent<EvidencePicker>();
            p.font = uiFont;
            p.Build(go.GetComponent<RectTransform>());
            return p;
        }

        private Text Label(Transform parent, string text, int size, Color col, TextAnchor a, FontStyle st = FontStyle.Normal)
        {
            GameObject go = new GameObject("T", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.color = col; t.alignment = a; t.fontStyle = st;
            t.supportRichText = true; t.raycastTarget = false; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        private static RectTransform Box(Transform parent, string name, Color c, bool raycast = true)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = c; img.raycastTarget = raycast;
            Sprite s = Case01IconLibrary.CrispCardSprite;
            if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; }
            return go.GetComponent<RectTransform>();
        }

        private void Build(RectTransform root)
        {
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            // Full-screen click blocker so nothing behind the picker reacts.
            RectTransform blocker = Box(root, "Blocker", new Color(0f, 0f, 0f, 0.45f));
            blocker.anchorMin = Vector2.zero; blocker.anchorMax = Vector2.one;
            blocker.offsetMin = blocker.offsetMax = Vector2.zero;
            blocker.GetComponent<Image>().sprite = null;

            panel = Box(root, "Panel", new Color(0.97f, 0.95f, 0.91f, 1f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(760f, 640f);
            Outline ol = panel.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.76f, 0.60f, 0.28f, 1f); ol.effectDistance = new Vector2(2f, -2f);

            RectTransform head = Box(panel, "Head", new Color(0.39f, 0.12f, 0.17f, 1f), false);
            head.anchorMin = new Vector2(0f, 1f); head.anchorMax = new Vector2(1f, 1f); head.pivot = new Vector2(0.5f, 1f);
            head.sizeDelta = new Vector2(0f, 64f); head.anchoredPosition = Vector2.zero;
            titleText = Label(head, "<b>ATTACH EVIDENCE</b>", 22, Color.white, TextAnchor.MiddleLeft);
            RectTransform tr = titleText.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(24f, 0f); tr.offsetMax = new Vector2(-24f, 0f);

            // Scroll list
            GameObject sv = new GameObject("Scroll", typeof(RectTransform));
            sv.transform.SetParent(panel, false);
            RectTransform svRt = sv.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero; svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(20f, 92f); svRt.offsetMax = new Vector2(-20f, -78f);
            sv.AddComponent<RectMask2D>();
            ScrollRect sr = sv.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.scrollSensitivity = 30f;
            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(sv.transform, false);
            listRoot = content.GetComponent<RectTransform>();
            listRoot.anchorMin = new Vector2(0f, 1f); listRoot.anchorMax = new Vector2(1f, 1f); listRoot.pivot = new Vector2(0.5f, 1f);
            listRoot.sizeDelta = Vector2.zero;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10; v.childControlWidth = true; v.childForceExpandWidth = true; v.childControlHeight = false; v.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = listRoot;
            sr.viewport = svRt;

            sendBtn = MakeBtn(panel, "<b>SEND</b>", new Color(0.12f, 0.35f, 0.27f, 1f), new Vector2(-150f, 20f), Send);
            MakeBtn(panel, "Cancel", new Color(0.45f, 0.40f, 0.36f, 1f), new Vector2(-20f, 20f), Close);

            gameObject.SetActive(false);
        }

        private Button MakeBtn(Transform parent, string label, Color c, Vector2 pos, Action click)
        {
            RectTransform rt = Box(parent, "Btn", c);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(120f, 52f); rt.anchoredPosition = pos;
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(() => click?.Invoke());
            Text t = Label(rt, label, 18, Color.white, TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
            return b;
        }

        /// <summary>Opens the chooser. filter = evidence ids to show (null = all collected cards).</summary>
        public void Open(ICollection<string> filter, Action<string> send, string title = null)
        {
            onSend = send;
            selectedId = null;
            titleText.text = "<b>" + (string.IsNullOrEmpty(title) ? "ATTACH EVIDENCE" : title) + "</b>";
            foreach (Transform c in listRoot) Destroy(c.gameObject);
            rows.Clear();

            EvidenceManager em = EvidenceManager.Instance;
            var shown = new List<EvidenceItem>();
            if (em != null)
            {
                if (filter != null)
                {
                    foreach (string id in filter)
                    {
                        EvidenceItem def = em.HasEvidence(id) ? em.GetDefinition(id) : null;
                        if (def != null) shown.Add(def);
                    }
                }
                else shown.AddRange(em.CollectedEvidence);
            }

            if (shown.Count == 0)
            {
                Text none = Label(listRoot, "No evidence cards here yet. Keep investigating.", 18, new Color(0.35f, 0.30f, 0.28f, 1f), TextAnchor.MiddleCenter);
                none.rectTransform.sizeDelta = new Vector2(0f, 80f);
            }
            foreach (EvidenceItem item in shown)
            {
                string id = item.id;
                RectTransform row = Box(listRoot, "Ev_" + id, Color.white);
                row.sizeDelta = new Vector2(0f, 84f);
                Outline rol = row.gameObject.AddComponent<Outline>();
                rol.effectColor = new Color(0.80f, 0.74f, 0.64f, 1f); rol.effectDistance = new Vector2(1f, -1f);
                Button b = row.gameObject.AddComponent<Button>();
                b.targetGraphic = row.GetComponent<Image>();
                b.onClick.AddListener(() => Select(id));
                string sub = !string.IsNullOrEmpty(item.summary) ? item.summary : item.claim;
                Text t = Label(row, $"<b>📄  {item.title}</b>\n<size=15><color=#5A5248>{sub}</color></size>", 18, new Color(0.15f, 0.10f, 0.10f, 1f), TextAnchor.MiddleLeft);
                t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = new Vector2(18f, 6f); t.rectTransform.offsetMax = new Vector2(-18f, -6f);
                rows.Add((id, row.GetComponent<Image>()));
            }
            sendBtn.interactable = false;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            SoundManager.Instance?.Play("paper_rustle", 0.5f);
        }

        private void Select(string id)
        {
            selectedId = id;
            foreach (var (rid, bg) in rows)
                if (bg != null) bg.color = rid == id ? new Color(0.98f, 0.90f, 0.62f, 1f) : Color.white;
            sendBtn.interactable = true;
            SoundManager.Instance?.Play("ui_click", 0.4f);
        }

        private void Send()
        {
            if (string.IsNullOrEmpty(selectedId)) return;
            string id = selectedId;
            Close();
            onSend?.Invoke(id);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || string.IsNullOrEmpty(selectedId)) return;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) Send();
#endif
        }
    }
}
