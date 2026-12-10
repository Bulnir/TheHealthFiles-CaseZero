using System;
using System.Collections;
using System.Collections.Generic;
using HealthFiles.WP4;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4, scene 4.3: the evidence board. The player drags red string between two cards (or clicks one card, then
    /// another). A pair from the same connection (A-D in FinalDayData) stays pinned; a wrong pair snaps back with a
    /// short reason. A connection is complete when all of its cards are joined. When D clicks into place, the word
    /// "Clickora" is highlighted on its three cards.
    ///
    /// Cards that the player never collected are shown greyed out ("not in your files") and cannot be linked:
    /// the missing link lowers the ending, as the spec says.
    /// </summary>
    public class FinalBoardPanel : MonoBehaviour
    {
        private const float CardW = 216f;
        private const float CardH = 112f;

        public int WrongLinks { get; private set; }
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>(connection key) fired once per connection when it is complete.</summary>
        public event Action<string> OnConnectionCompleted;
        /// <summary>(reason) fired on every wrong pair.</summary>
        public event Action<string> OnWrongLink;
        /// <summary>Fired when the player presses "Board done".</summary>
        public event Action OnFinished;

        private readonly Dictionary<string, BoardCard> cards = new Dictionary<string, BoardCard>();
        private readonly HashSet<string> linkedPairs = new HashSet<string>();
        private readonly HashSet<string> completed = new HashSet<string>();
        private readonly Dictionary<string, string> unionParent = new Dictionary<string, string>();
        private readonly Dictionary<string, Text> slotTexts = new Dictionary<string, Text>();
        private readonly Dictionary<string, Image> slotImages = new Dictionary<string, Image>();

        private RectTransform cork;
        private RectTransform stringLayer;
        private RectTransform cardLayer;
        private RectTransform dragLine;
        private Image dragLineImage;
        private Text feedback;
        private Text progressText;
        private Text finishLabel;
        private GameObject clickoraBanner;
        private BoardCard selected;
        private BoardCard dragFrom;
        private bool finishWarned;
        private bool guided;

        public int CompletedCount => completed.Count;
        public bool IsComplete(string key) => completed.Contains(key);

        public static FinalBoardPanel Create(Transform canvasRoot)
        {
            RectTransform dim = WP4UI.MakePanel(canvasRoot, "Day4_BoardPanel", new Color(0.04f, 0.03f, 0.02f, 0.82f));
            WP4UI.Fill(dim);
            FinalBoardPanel panel = dim.gameObject.AddComponent<FinalBoardPanel>();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        // ------------------------------------------------------------------ building

        private void Build(RectTransform root)
        {
            RectTransform window = WP4UI.MakePanel(root, "Window", new Color(0.20f, 0.13f, 0.08f, 1f));
            WP4UI.Center(window, new Vector2(1240f, 690f));

            RectTransform header = WP4UI.MakePanel(window, "Header", WP4UI.AccentBurgundy, false);
            WP4UI.TopBand(header, 40f);
            Text title = WP4UI.MakeText(header,
                "<b>ROOM 504  ·  EVIDENCE BOARD</b>   ·   Drag red string from one card to another (or click two cards). Make 4 connections.",
                14, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            WP4UI.Fill(title.rectTransform, 12f);

            // Cork area (left)
            cork = WP4UI.MakePanel(window, "Cork", new Color(0.66f, 0.49f, 0.32f, 1f));
            cork.anchorMin = new Vector2(0f, 0f);
            cork.anchorMax = new Vector2(0f, 1f);
            cork.pivot = new Vector2(0.5f, 0.5f); // pivot at the centre: pointer, strings and cards share one space
            cork.offsetMin = new Vector2(14f, 64f);
            cork.offsetMax = new Vector2(14f + 940f, -52f);
            AddCorkSpeckles(cork);

            stringLayer = WP4UI.MakeEmpty(cork, "Strings");
            WP4UI.Fill(stringLayer);
            cardLayer = WP4UI.MakeEmpty(cork, "Cards");
            WP4UI.Fill(cardLayer);

            dragLine = WP4UI.MakePanel(cork, "DragString", new Color(0.80f, 0.10f, 0.10f, 0.85f), false);
            dragLine.pivot = new Vector2(0f, 0.5f);
            dragLine.anchorMin = dragLine.anchorMax = new Vector2(0.5f, 0.5f);
            dragLineImage = dragLine.GetComponent<Image>();
            dragLine.gameObject.SetActive(false);

            // Feedback line under the cork
            feedback = WP4UI.MakeText(window, "", 14, WP4UI.PaperWhite, TextAnchor.MiddleLeft);
            RectTransform fb = feedback.rectTransform;
            fb.anchorMin = new Vector2(0f, 0f);
            fb.anchorMax = new Vector2(0f, 0f);
            fb.pivot = new Vector2(0f, 0f);
            fb.sizeDelta = new Vector2(940f, 50f);
            fb.anchoredPosition = new Vector2(16f, 8f);

            // Connection list (right)
            RectTransform side = WP4UI.MakePanel(window, "Side", WP4UI.PaperBase);
            side.anchorMin = new Vector2(1f, 0f);
            side.anchorMax = new Vector2(1f, 1f);
            side.pivot = new Vector2(1f, 0.5f);
            side.sizeDelta = new Vector2(266f, 0f);
            side.offsetMin = new Vector2(side.offsetMin.x, 14f);
            side.offsetMax = new Vector2(-14f, -52f);
            WP4UI.AddVertical(side.gameObject, 8, 10);

            Text sideTitle = WP4UI.MakeText(side, "<b>THE FOUR CONNECTIONS</b>", 15, WP4UI.AccentBurgundy);
            WP4UI.SetLayout(sideTitle.gameObject, 22f);
            progressText = WP4UI.MakeText(side, "", 13, WP4UI.InkMuted);
            WP4UI.SetLayout(progressText.gameObject, 18f);

            foreach (FinalDayData.Connection c in FinalDayData.Connections)
            {
                RectTransform slot = WP4UI.MakeCard(side, WP4UI.PaperCard, 2, 8);
                WP4UI.SetLayout(slot.gameObject, 98f);
                slotImages[c.Key] = slot.GetComponent<Image>();
                Text t = WP4UI.MakeText(slot, "", 13, WP4UI.InkPrimary);
                WP4UI.SetLayout(t.gameObject, 80f);
                slotTexts[c.Key] = t;
            }

            Button finish = WP4UI.MakeButton(side, "Board done  →", WP4UI.AccentSage, Color.white, PressFinish, 40f, 15);
            finishLabel = finish.GetComponentInChildren<Text>();

            Button close = WP4UI.MakeButton(header, "Step back  ✕", new Color(0f, 0f, 0f, 0.25f), WP4UI.PaperWhite, Close, 30f, 12);
            RectTransform crt = close.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.sizeDelta = new Vector2(130f, 30f);
            crt.anchoredPosition = new Vector2(-8f, 0f);

            BuildClickoraBanner();
        }

        private static void AddCorkSpeckles(RectTransform parent)
        {
            System.Random rng = new System.Random(504);
            for (int i = 0; i < 70; i++)
            {
                float s = 3f + (float)rng.NextDouble() * 5f;
                RectTransform dot = WP4UI.MakePanel(parent, "Speck", new Color(0.45f, 0.31f, 0.19f, 0.35f), false);
                dot.anchorMin = dot.anchorMax = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
                dot.sizeDelta = new Vector2(s, s);
            }
        }

        private void BuildClickoraBanner()
        {
            RectTransform banner = WP4UI.MakePanel(cork, "ClickoraBanner", new Color(0.08f, 0.05f, 0.04f, 0.86f), false);
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.5f);
            banner.sizeDelta = new Vector2(560f, 130f);
            Text t = WP4UI.MakeText(banner,
                "<size=54><b>CLICKORA</b></size>\n<size=15>Same agency, both sides: the paid hype and the paid fear.</size>",
                20, new Color(1f, 0.82f, 0.36f, 1f), TextAnchor.MiddleCenter);
            WP4UI.Fill(t.rectTransform, 8f);
            clickoraBanner = banner.gameObject;
            clickoraBanner.SetActive(false);
        }

        /// <summary>Lays out the cards. Call once, when Day 4 starts (the inventory is final by then).</summary>
        public void Populate(bool guidedMode)
        {
            guided = guidedMode;
            WP4UI.Clear(cardLayer);
            WP4UI.Clear(stringLayer);
            cards.Clear();
            linkedPairs.Clear();
            completed.Clear();
            unionParent.Clear();
            WrongLinks = 0;

            const float cellW = 940f / 4f;
            float cellH = (cork.rect.height > 10f ? cork.rect.height : 574f) / 4f;
            System.Random rng = new System.Random(1204);

            for (int i = 0; i < FinalDayData.BoardLayout.Length; i++)
            {
                string id = FinalDayData.BoardLayout[i];
                if (string.IsNullOrEmpty(id)) continue;
                int col = i % 4;
                int row = i / 4;
                Vector2 pos = new Vector2(-470f + cellW * (col + 0.5f), (cellH * 2f) - cellH * (row + 0.5f));
                pos += new Vector2((float)rng.NextDouble() * 14f - 7f, (float)rng.NextDouble() * 10f - 5f);
                float tilt = (float)rng.NextDouble() * 5f - 2.5f;

                bool collected = EvidenceManager.Instance == null || EvidenceManager.Instance.HasEvidence(id);
                BoardCard card = BoardCard.Create(this, cardLayer, id, pos, tilt, collected);
                cards[id] = card;
                unionParent[id] = id;
            }
            dragLine.SetAsLastSibling();
            clickoraBanner.transform.SetAsLastSibling();
            clickoraBanner.SetActive(false);
            feedback.text = "Start anywhere. Ask yourself: which two cards prove the same thing?";
            RefreshSide();
        }

        // ------------------------------------------------------------------ open / close

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            finishWarned = false;
            RefreshSide();
            SoundManager.Instance?.Play("paper_rustle", 0.7f);
        }

        public void Close()
        {
            Deselect();
            CancelDrag();
            gameObject.SetActive(false);
        }

        private void PressFinish()
        {
            int missing = FinalDayData.Connections.Length - completed.Count;
            if (missing > 0 && !finishWarned)
            {
                finishWarned = true;
                SetFeedback($"<color=#FFB74D><b>{missing} connection(s) still missing.</b></color> Missing links lower the ending. Press \"Board done\" again to move on anyway.");
                finishLabel.text = "Move on anyway  →";
                return;
            }
            Close();
            OnFinished?.Invoke();
        }

        // ------------------------------------------------------------------ linking

        internal void CardClicked(BoardCard card)
        {
            if (!card.Collected)
            {
                SetFeedback("This card is not in your files: it was never collected this week.");
                SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                return;
            }
            if (selected == null)
            {
                selected = card;
                card.SetSelected(true);
                SoundManager.Instance?.Play("ui_click", 0.5f);
                SetFeedback($"Red string tied to <b>{card.Title}</b>. Now click the card it belongs with.");
                return;
            }
            if (selected == card)
            {
                Deselect();
                return;
            }
            BoardCard from = selected;
            Deselect();
            TryLink(from, card);
        }

        internal void BeginDrag(BoardCard card)
        {
            if (!card.Collected) return;
            Deselect();
            dragFrom = card;
            card.SetSelected(true);
            dragLine.gameObject.SetActive(true);
            dragLine.SetAsLastSibling();
            dragLineImage.color = new Color(0.80f, 0.10f, 0.10f, 0.85f);
        }

        internal void Drag(PointerEventData e)
        {
            if (dragFrom == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(cork, e.position, e.pressEventCamera, out Vector2 local))
                PlaceLine(dragLine, dragFrom.PinPosition, local, 4f);
        }

        internal void EndDrag(PointerEventData e)
        {
            if (dragFrom == null) return;
            BoardCard from = dragFrom;
            CancelDrag();

            GameObject hit = e.pointerCurrentRaycast.gameObject;
            BoardCard target = hit != null ? hit.GetComponentInParent<BoardCard>() : null;
            if (target == null || target == from) return;
            if (!target.Collected)
            {
                SetFeedback("That card is not in your files: it was never collected this week.");
                SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                return;
            }
            TryLink(from, target);
        }

        private void CancelDrag()
        {
            if (dragFrom != null) dragFrom.SetSelected(false);
            dragFrom = null;
            if (dragLine != null) dragLine.gameObject.SetActive(false);
        }

        private void Deselect()
        {
            if (selected != null) selected.SetSelected(false);
            selected = null;
        }

        private void TryLink(BoardCard a, BoardCard b)
        {
            string key = string.CompareOrdinal(a.Id, b.Id) < 0 ? a.Id + "|" + b.Id : b.Id + "|" + a.Id;
            if (linkedPairs.Contains(key))
            {
                SetFeedback("Those two are already tied together.");
                return;
            }

            FinalDayData.Connection ca = FinalDayData.ConnectionOf(a.Id);
            FinalDayData.Connection cb = FinalDayData.ConnectionOf(b.Id);

            if (ca == null || cb == null || ca != cb)
            {
                WrongLinks++;
                string reason = WrongReason(a, b, ca, cb);
                SetFeedback("<color=#FF8A80><b>Snap!</b></color>  " + reason);
                StartCoroutine(SnapBack(a.PinPosition, b.PinPosition));
                a.Shake();
                b.Shake();
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                OnWrongLink?.Invoke(reason);
                return;
            }

            linkedPairs.Add(key);
            RectTransform line = WP4UI.MakePanel(stringLayer, "String_" + key, new Color(0.72f, 0.06f, 0.08f, 1f), false);
            line.pivot = new Vector2(0f, 0.5f);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            PlaceLine(line, a.PinPosition, b.PinPosition, 4f);
            Union(a.Id, b.Id);
            SoundManager.Instance?.Play("ui_click", 0.8f);
            EvidenceBoardVisual.Instance?.LinkEvidenceCards(a.Id, b.Id); // the 3D cork board in the office gets the string too

            if (!completed.Contains(ca.Key) && IsConnectionJoined(ca))
            {
                completed.Add(ca.Key);
                foreach (string id in ca.Cards)
                {
                    if (cards.TryGetValue(id, out BoardCard c)) c.MarkDone(ca.Key);
                }
                SetFeedback($"<color=#B9F6CA><b>Connection {ca.Key} - {ca.Title}:</b></color> {ca.Proves}");
                SoundManager.Instance?.Play("evidence_unlock", 0.85f);
                RefreshSide();
                if (ca.Key == "D") StartCoroutine(ClickoraReveal());
                OnConnectionCompleted?.Invoke(ca.Key);
            }
            else
            {
                SetFeedback($"Tied: <b>{a.Title}</b> and <b>{b.Title}</b>. " +
                            (ca.Cards.Length > 2 ? "This story has one more card." : ""));
                RefreshSide();
            }
        }

        private string WrongReason(BoardCard a, BoardCard b, FinalDayData.Connection ca, FinalDayData.Connection cb)
        {
            BoardCard loose = ca == null ? a : (cb == null ? b : null);
            if (loose != null)
            {
                switch (loose.Id)
                {
                    case "blog_unverified": return "The blog is already stamped Unverified. On its own it proves nothing about VitaPulse: look at who pays the blog instead.";
                    case "fake_engagement": return "The bots answered Sofia's \"millions\" on Wednesday. Today's question is different: what was paid, what was faked, who profits.";
                    case "letter_alex": return "Alex's letter opened his case, but it is his opinion, not proof.";
                    case "portal_verified": return "The real portal address helped Daniel find the guidance. The guidance itself is the proof.";
                }
            }
            string hint = $"Not the same story: \"{FinalDayData.Shows(a.Id)}\" and \"{FinalDayData.Shows(b.Id)}\" prove different things.";
            return hint;
        }

        private bool IsConnectionJoined(FinalDayData.Connection c)
        {
            string root = Find(c.Cards[0]);
            for (int i = 1; i < c.Cards.Length; i++)
            {
                if (Find(c.Cards[i]) != root) return false;
            }
            return true;
        }

        private string Find(string id)
        {
            if (!unionParent.ContainsKey(id)) unionParent[id] = id;
            while (unionParent[id] != id)
            {
                unionParent[id] = unionParent[unionParent[id]];
                id = unionParent[id];
            }
            return id;
        }

        private void Union(string a, string b)
        {
            string ra = Find(a);
            string rb = Find(b);
            if (ra != rb) unionParent[ra] = rb;
        }

        private IEnumerator SnapBack(Vector2 from, Vector2 to)
        {
            RectTransform line = WP4UI.MakePanel(stringLayer, "SnapString", new Color(0.85f, 0.15f, 0.15f, 0.9f), false);
            line.pivot = new Vector2(0f, 0.5f);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            Image img = line.GetComponent<Image>();
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.45f);
                // the string springs back towards the first card and fades
                Vector2 end = Vector2.Lerp(to, from, k * k);
                PlaceLine(line, from, end, 4f);
                img.color = new Color(0.85f, 0.15f, 0.15f, 0.9f * (1f - k));
                yield return null;
            }
            Destroy(line.gameObject);
        }

        private IEnumerator ClickoraReveal()
        {
            yield return new WaitForSecondsRealtime(0.4f);
            foreach (string id in FinalDayData.ClickoraCards)
            {
                if (cards.TryGetValue(id, out BoardCard c)) c.HighlightClickora();
            }
            clickoraBanner.SetActive(true);
            clickoraBanner.transform.SetAsLastSibling();
            RectTransform rt = clickoraBanner.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1.6f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
            SoundManager.Instance?.Play("objection_sting", 0.55f);
            yield return new WaitForSecondsRealtime(3.2f);
            clickoraBanner.SetActive(false);
        }

        private static void PlaceLine(RectTransform line, Vector2 a, Vector2 b, float thickness)
        {
            Vector2 d = b - a;
            line.anchoredPosition = a;
            line.sizeDelta = new Vector2(d.magnitude, thickness);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        private void SetFeedback(string text)
        {
            feedback.text = text;
        }

        private void RefreshSide()
        {
            if (progressText == null) return;
            progressText.text = $"Connected: {completed.Count} / {FinalDayData.Connections.Length}   ·   Snapped back: {WrongLinks}";
            foreach (FinalDayData.Connection c in FinalDayData.Connections)
            {
                bool done = completed.Contains(c.Key);
                int missingCards = 0;
                foreach (string id in c.Cards)
                {
                    if (cards.TryGetValue(id, out BoardCard card) && !card.Collected) missingCards++;
                }
                string status = done ? "<color=#1F5E48><b>✓ LINKED</b></color>"
                              : missingCards > 0 ? $"<color=#8C1D24>{missingCards} card(s) missing from your files</color>"
                              : (guided ? $"<color=#4D4A45>needs {c.Cards.Length} cards</color>" : "");
                slotTexts[c.Key].text = $"<b>{c.Key}  ·  {c.Title.ToUpperInvariant()}</b>\n<i>{c.Proves}</i>\n{status}";
                slotImages[c.Key].color = done ? new Color(0.78f, 0.88f, 0.78f, 1f) : WP4UI.PaperCard;
            }
            if (finishLabel != null && (!finishWarned || completed.Count == FinalDayData.Connections.Length))
            {
                finishWarned = false;
                finishLabel.text = "Board done  →";
            }
        }

        // ------------------------------------------------------------------ card

        /// <summary>One paper card with a red pin. Handles drag (red string) and click (select).</summary>
        public class BoardCard : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public string Id { get; private set; }
            public string Title { get; private set; }
            public bool Collected { get; private set; }
            public Vector2 PinPosition => rt.anchoredPosition + Rotate(new Vector2(0f, CardH * 0.5f - 12f), rt.localEulerAngles.z);

            private FinalBoardPanel owner;
            private RectTransform rt;
            private Image paper;
            private Image outline;
            private Text body;
            private Color baseColor;
            private bool done;

            public static BoardCard Create(FinalBoardPanel owner, RectTransform parent, string id, Vector2 pos, float tilt, bool collected)
            {
                EvidenceItem def = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(id) : null;
                string title = def != null ? def.title : id;
                string ownerTag = def != null && !string.IsNullOrEmpty(def.caseOwner) ? def.caseOwner.ToUpperInvariant() : "CLUE";

                RectTransform outlineRt = WP4UI.MakePanel(parent, "Card_" + id, new Color(0f, 0f, 0f, 0.35f));
                outlineRt.anchorMin = outlineRt.anchorMax = new Vector2(0.5f, 0.5f);
                outlineRt.sizeDelta = new Vector2(CardW, CardH);
                outlineRt.anchoredPosition = pos;
                outlineRt.localRotation = Quaternion.Euler(0f, 0f, tilt);

                BoardCard card = outlineRt.gameObject.AddComponent<BoardCard>();
                card.owner = owner;
                card.rt = outlineRt;
                card.Id = id;
                card.Title = title;
                card.Collected = collected;
                card.outline = outlineRt.GetComponent<Image>();

                Color paperColor = ownerTag switch
                {
                    "ALEX" => new Color(1.00f, 0.93f, 0.66f, 1f),
                    "SOFIA" => new Color(0.82f, 0.91f, 1.00f, 1f),
                    "DANIEL" => new Color(0.82f, 0.95f, 0.85f, 1f),
                    "LUCA" => new Color(0.98f, 0.84f, 0.76f, 1f),
                    "MARTA" => new Color(0.93f, 0.85f, 0.98f, 1f),
                    _ => new Color(0.96f, 0.95f, 0.90f, 1f)
                };
                if (!collected) paperColor = new Color(0.62f, 0.60f, 0.57f, 0.75f);
                card.baseColor = paperColor;

                RectTransform paperRt = WP4UI.MakePanel(outlineRt, "Paper", paperColor);
                WP4UI.Fill(paperRt, 3f);
                card.paper = paperRt.GetComponent<Image>();

                // red pushpin
                RectTransform pin = WP4UI.MakePanel(outlineRt, "Pin", new Color(0.78f, 0.08f, 0.10f, 1f), false);
                pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 1f);
                pin.sizeDelta = new Vector2(14f, 14f);
                pin.anchoredPosition = new Vector2(0f, -12f);

                string shows = FinalDayData.Shows(id);
                string text = collected
                    ? $"<size=10><color=#8C1A1A><b>[{ownerTag}]</b></color></size>\n<b>{title}</b>\n<size=11>{shows}</size>"
                    : $"<size=10><b>[{ownerTag}]</b></size>\n<b>{title}</b>\n<size=11><i>Not in your files.</i></size>";
                card.body = WP4UI.MakeText(paperRt, text, 12, WP4UI.InkPrimary, TextAnchor.UpperLeft);
                RectTransform brt = card.body.rectTransform;
                WP4UI.Fill(brt, 6f);
                brt.offsetMax = new Vector2(-6f, -18f);
                card.body.verticalOverflow = VerticalWrapMode.Truncate;
                return card;
            }

            public void SetSelected(bool on)
            {
                outline.color = on ? new Color(0.95f, 0.75f, 0.10f, 1f) : (done ? new Color(0.15f, 0.45f, 0.25f, 1f) : new Color(0f, 0f, 0f, 0.35f));
            }

            public void MarkDone(string key)
            {
                done = true;
                SetSelected(false);
            }

            public void HighlightClickora()
            {
                body.text = body.text.Replace("Clickora", "<color=#B71C1C><b><size=14>CLICKORA</size></b></color>");
                StartCoroutine(Pulse());
            }

            public void Shake()
            {
                if (isActiveAndEnabled) StartCoroutine(ShakeRoutine());
            }

            private IEnumerator Pulse()
            {
                float t = 0f;
                while (t < 1.6f)
                {
                    t += Time.unscaledDeltaTime;
                    float s = 1f + 0.08f * Mathf.Sin(t * 12f) * (1f - t / 1.6f);
                    rt.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                rt.localScale = Vector3.one;
                paper.color = new Color(1f, 0.88f, 0.80f, 1f);
            }

            private IEnumerator ShakeRoutine()
            {
                Vector2 basePos = rt.anchoredPosition;
                float t = 0f;
                while (t < 0.3f)
                {
                    t += Time.unscaledDeltaTime;
                    rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 70f) * 5f * (1f - t / 0.3f), 0f);
                    yield return null;
                }
                rt.anchoredPosition = basePos;
            }

            public void OnPointerClick(PointerEventData e)
            {
                if (e.dragging) return;
                owner.CardClicked(this);
            }

            public void OnBeginDrag(PointerEventData e) => owner.BeginDrag(this);
            public void OnDrag(PointerEventData e) => owner.Drag(e);
            public void OnEndDrag(PointerEventData e) => owner.EndDrag(e);

            private static Vector2 Rotate(Vector2 v, float degrees)
            {
                float r = degrees * Mathf.Deg2Rad;
                float c = Mathf.Cos(r), s = Mathf.Sin(r);
                return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
            }
        }
    }
}
