using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.PC
{
    /// <summary>
    /// "VitaPulse Companion", Vito's app on the investigator's PC (Days 2-4).
    /// A chat head sits above the taskbar, ambient bubbles pop up while the PC is open, and the chat window runs
    /// Vito's objection rounds: the player answers each claim by attaching an evidence card. Day 4: Vito takes over
    /// the whole screen. After the final round the app can be removed in Defender.
    /// Points, rumor and DHLI stay with the day controllers (callbacks).
    /// </summary>
    public class VitoCompanion : MonoBehaviour
    {
        public sealed class ObjectionRound
        {
            public string Claim;
            public string CorrectId;
            public string Objection;     // what the investigator says when right
            public string Reaction;      // Vito after the objection
            public string NearMissId;
            public string NearMissReply;
            public string WrongReply = "Hehe, that has nothing to do with it! Try again, friend! :)";
            public string[] Filter;      // evidence ids shown in the picker (null = all)
        }

        public static VitoCompanion Instance { get; private set; }

        private static readonly Color VitoViolet = new Color(0.45f, 0.24f, 0.85f, 1f);
        private static readonly Color VitoPink = new Color(0.96f, 0.42f, 0.66f, 1f);
        private static readonly Color VitoTeal = new Color(0.18f, 0.78f, 0.74f, 1f);
        private static readonly Color ChatBg = new Color(0.98f, 0.97f, 1f, 1f);
        private static readonly Color PlayerBubble = new Color(0.39f, 0.12f, 0.17f, 1f);
        private static readonly Color VitoBubble = new Color(0.93f, 0.90f, 1f, 1f);

        private Case01DesktopOS os;
        private Font font;
        private RectTransform layer;
        private RectTransform chatHead;
        private GameObject chatHeadBadge;
        private RectTransform bubble;
        private Text bubbleText;
        private RectTransform chatWindow;
        private RectTransform chatList;
        private ScrollRect chatScroll;
        private Text chatStatus;
        private Text chatTitle;
        private Button attachBtn;
        private RectTransform choiceRow;
        private RectTransform takeoverDim;
        private Text takeoverBanner;
        private RectTransform splash;
        private Text splashText;
        private EvidencePicker picker;
        private Texture2D vitoTex;

        private Vector2 chatDockSize = new Vector2(560f, 680f);
        private float bubbleHideAt;
        private float nextAmbientAt;
        private float mutedUntil;
        private string[] ambientLines = new string[0];
        private int ambientCursor;
        private bool wasPcOpen;

        // objection state
        private ObjectionRound[] rounds;
        private int roundIndex;
        private int firstTryCount;
        private int mistakes;
        private bool missedThisRound;
        private int wrongThisRound;
        private bool guidedHints;
        private Action<int, int> onRoundsDone;
        private Action<int> onCorrect;
        private Action<int, string> onWrong;
        private bool busy;

        public bool IsInstalled { get; private set; }
        public bool IsChatOpen => chatWindow != null && chatWindow.gameObject.activeInHierarchy;
        public bool IsRoundActive => rounds != null;
        public bool IsTakeover { get; private set; }
        public bool IsPickerOpen => picker != null && picker.IsOpen;
        public bool IsMuted => Time.unscaledTime < mutedUntil;

        /// <summary>Creates the Companion on the HealthOS desktop (null when there is no HealthOS, e.g. test scenes).</summary>
        public static VitoCompanion EnsureExists()
        {
            if (Instance != null) return Instance;
            Case01DesktopOS desk = Case01DesktopOS.Instance;
            if (desk == null || desk.DesktopRoot == null) return null;
            VitoCompanion v = desk.gameObject.AddComponent<VitoCompanion>();
            return v;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            os = GetComponent<Case01DesktopOS>();
            font = os != null ? os.UiFont : null;
            vitoTex = Resources.Load<Texture2D>("Portraits/Avatars/vito");
            Build();
            Case01DesktopOS.EscapeInterceptors.Add(TryConsumeEscape);
            Case01DesktopOS.OnDefenderOpened += HandleDefenderOpened;
        }

        private void OnDestroy()
        {
            Case01DesktopOS.EscapeInterceptors.Remove(TryConsumeEscape);
            Case01DesktopOS.OnDefenderOpened -= HandleDefenderOpened;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Shows the Companion on the PC (Day 2 morning: IT installed it).</summary>
        public void Install()
        {
            IsInstalled = true;
            if (CampaignStateManager.Instance != null)
            {
                CampaignStateManager.Instance.CompanionInstalled = true;
                CampaignStateManager.Instance.CompanionRemoved = false;
            }
            layer.gameObject.SetActive(true);
            chatHead.gameObject.SetActive(true);
            nextAmbientAt = Time.unscaledTime + 25f;
        }

        /// <summary>Removes the app (Defender, Day 4): a short shrink animation, then it is gone for good.</summary>
        public void Uninstall(Action onDone = null)
        {
            if (!IsInstalled) { onDone?.Invoke(); return; }
            StartCoroutine(UninstallRoutine(onDone));
        }

        public void SetAmbientLines(params string[] lines)
        {
            ambientLines = lines ?? new string[0];
            ambientCursor = 0;
        }

        /// <summary>Ambient bubble above the chat head. Queued visually only while the PC is open.</summary>
        public void Notify(string line, float seconds = 5.5f)
        {
            if (!IsInstalled || string.IsNullOrEmpty(line)) return;
            // everything Vito says is also in his chat history.
            AddMessage(line, false, null);
            bubbleText.text = "<b>Vito</b>   " + line;
            bubble.gameObject.SetActive(true);
            bubble.SetAsLastSibling();
            bubbleHideAt = Time.unscaledTime + seconds;
            if (chatHeadBadge != null && !IsChatOpen) chatHeadBadge.SetActive(true);
            SoundManager.Instance?.Play("ui_click", 0.35f);
        }

        public void Mute(float seconds)
        {
            mutedUntil = Time.unscaledTime + seconds;
            bubble.gameObject.SetActive(false);
        }

        public void OpenChat()
        {
            if (!IsInstalled) return;
            chatWindow.gameObject.SetActive(true);
            chatWindow.SetAsLastSibling();
            bubble.gameObject.SetActive(false);
            if (chatHeadBadge != null) chatHeadBadge.SetActive(false);
            ScrollToBottom();
        }

        public void CloseChat()
        {
            if (IsTakeover) return;
            if (picker != null) picker.Close();
            chatWindow.gameObject.SetActive(false);
        }

        public void ClearChat()
        {
            foreach (Transform c in chatList) Destroy(c.gameObject);
        }

        public void VitoSays(string text) => AddMessage(text, false, null);
        public void PlayerSays(string text) => AddMessage(text, true, null);

        public void SetStatus(string text, Color? color = null)
        {
            chatStatus.text = text ?? "";
            chatStatus.color = color ?? new Color(0.36f, 0.30f, 0.48f, 1f);
        }

        public void ClearChoices()
        {
            foreach (Transform c in choiceRow) Destroy(c.gameObject);
        }

        public void AddChoice(string label, Action onClick)
        {
            RectTransform rt = Box(choiceRow, "Choice", VitoViolet);
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Mathf.Max(150f, label.Length * 10f + 40f); le.preferredHeight = 46f;
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = rt.GetComponent<Image>();
            b.onClick.AddListener(() => { SoundManager.Instance?.Play("ui_click", 0.45f); onClick?.Invoke(); });
            Text t = Label(rt, "<b>" + label + "</b>", 17, Color.white, TextAnchor.MiddleCenter);
            Stretch(t.rectTransform, 8f);
        }

        /// <summary>
        /// Runs Vito's objection rounds in the chat. onDone(firstTryCount, mistakes). onCorrect(round) and
        /// onWrong(round, evidenceId) let the day controller apply rumor, DHLI and shift mistakes.
        /// </summary>
        public void RunObjection(ObjectionRound[] objectionRounds, bool guided, Action<int, int> done,
                                 Action<int> correct = null, Action<int, string> wrong = null, string introLine = null)
        {
            if (objectionRounds == null || objectionRounds.Length == 0) { done?.Invoke(0, 0); return; }
            if (!IsInstalled) Install();
            rounds = objectionRounds;
            roundIndex = 0;
            firstTryCount = 0;
            mistakes = 0;
            guidedHints = guided;
            onRoundsDone = done;
            onCorrect = correct;
            onWrong = wrong;
            ClearChoices();
            OpenChat();
            StartCoroutine(BeginRoundsRoutine(introLine));
        }

        /// <summary>Day 4: Vito takes over the whole HealthOS screen (glitch, centred chat, Esc locked).</summary>
        public void SetTakeover(bool on)
        {
            IsTakeover = on;
            if (os != null) os.IsTakeoverActive = on;
            takeoverDim.gameObject.SetActive(on);
            if (on)
            {
                if (!IsInstalled) Install();
                takeoverDim.SetAsLastSibling();
                chatWindow.anchorMin = chatWindow.anchorMax = new Vector2(0.5f, 0.5f);
                chatWindow.pivot = new Vector2(0.5f, 0.5f);
                chatWindow.sizeDelta = new Vector2(960f, 760f);
                chatWindow.anchoredPosition = new Vector2(0f, 20f);
                OpenChat();
                StartCoroutine(GlitchRoutine());
            }
            else
            {
                DockChat();
            }
        }

        // ------------------------------------------------------------------ rounds

        private IEnumerator BeginRoundsRoutine(string intro)
        {
            busy = true;
            attachBtn.interactable = false;
            if (!string.IsNullOrEmpty(intro))
            {
                yield return TypeThen(intro);
                yield return new WaitForSecondsRealtime(0.5f);
            }
            yield return ShowClaim();
        }

        private IEnumerator ShowClaim()
        {
            busy = true;
            missedThisRound = false;
            wrongThisRound = 0;
            ObjectionRound r = rounds[roundIndex];
            yield return TypeThen(r.Claim);
            SetStatus(rounds.Length > 1
                ? $"Claim {roundIndex + 1} of {rounds.Length}.  Attach the evidence that answers Vito."
                : "Attach the evidence that answers Vito.");
            attachBtn.interactable = true;
            busy = false;
        }

        private void OpenPicker()
        {
            if (!IsRoundActive || busy) return;
            ObjectionRound r = rounds[roundIndex];
            picker.Open(r.Filter, PresentEvidence, "ATTACH EVIDENCE  ·  ANSWER VITO");
        }

        private void PresentEvidence(string evidenceId)
        {
            if (!IsRoundActive || busy) return;
            StartCoroutine(PresentRoutine(evidenceId));
        }

        private IEnumerator PresentRoutine(string evidenceId)
        {
            busy = true;
            attachBtn.interactable = false;
            ObjectionRound r = rounds[roundIndex];
            EvidenceItem def = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(evidenceId) : null;
            AddMessage("📄  <b>" + (def != null ? def.title : evidenceId) + "</b>", true, null, true);
            yield return new WaitForSecondsRealtime(0.35f);

            if (evidenceId == r.CorrectId)
            {
                if (!missedThisRound) firstTryCount++;
                yield return PlaySplash("OBJECTION!");
                PlayerSays(r.Objection);
                onCorrect?.Invoke(roundIndex);
                yield return new WaitForSecondsRealtime(0.6f);
                yield return TypeThen(r.Reaction);
                yield return new WaitForSecondsRealtime(0.9f);
                roundIndex++;
                if (roundIndex >= rounds.Length)
                {
                    Action<int, int> done = onRoundsDone;
                    int ft = firstTryCount, mk = mistakes;
                    rounds = null;
                    onRoundsDone = null;
                    SetStatus("");
                    busy = false;
                    done?.Invoke(ft, mk);
                    yield break;
                }
                yield return ShowClaim();
                yield break;
            }

            missedThisRound = true;
            wrongThisRound++;
            mistakes++;
            SoundManager.Instance?.Play("wrong_buzz", 0.55f);
            onWrong?.Invoke(roundIndex, evidenceId);
            string reply = evidenceId == r.NearMissId && !string.IsNullOrEmpty(r.NearMissReply) ? r.NearMissReply : r.WrongReply;
            yield return TypeThen(reply);
            string hint = "That card doesn't answer this claim. Read what Vito is saying.";
            if (guidedHints || wrongThisRound >= 2)
            {
                EvidenceItem need = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(r.CorrectId) : null;
                if (need != null) hint = $"Hint: look for \"{need.title}\".";
            }
            SetStatus(hint, new Color(0.62f, 0.15f, 0.18f, 1f));
            attachBtn.interactable = true;
            busy = false;
        }

        private IEnumerator TypeThen(string text)
        {
            RectTransform typing = AddMessage("<i>Vito is typing...</i>", false, null);
            ScrollToBottom();
            yield return new WaitForSecondsRealtime(Mathf.Clamp(0.25f + (text ?? "").Length * 0.012f, 0.45f, 1.2f));
            if (typing != null) Destroy(typing.gameObject);
            VitoSays(text);
            SoundManager.Instance?.Play("ui_click", 0.3f);
        }

        private IEnumerator PlaySplash(string text)
        {
            splashText.text = text;
            splash.gameObject.SetActive(true);
            splash.SetAsLastSibling();
            SoundManager.Instance?.Play("objection_sting", 0.9f);
            float t = 0f;
            while (t < 0.18f)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1.8f, 1f, t / 0.18f);
                splash.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            splash.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(0.9f);
            splash.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ update, escape, defender

        private void Update()
        {
            if (layer == null) return;
            bool pcOpen = os != null && os.IsOpen;
            if (pcOpen && !wasPcOpen) nextAmbientAt = Mathf.Max(nextAmbientAt, Time.unscaledTime + 18f);
            wasPcOpen = pcOpen;

            if (bubble.gameObject.activeSelf && Time.unscaledTime > bubbleHideAt) bubble.gameObject.SetActive(false);

            if (!IsInstalled || !pcOpen || IsChatOpen || IsRoundActive || IsMuted || ambientLines.Length == 0) return;
            if (Time.unscaledTime < nextAmbientAt) return;
            Notify(ambientLines[ambientCursor % ambientLines.Length]);
            ambientCursor++;
            nextAmbientAt = Time.unscaledTime + UnityEngine.Random.Range(60f, 85f);
        }

        private bool TryConsumeEscape()
        {
            if (this == null) return false;
            if (picker != null && picker.IsOpen) { picker.Close(); return true; }
            if (IsTakeover) return true;
            if (IsChatOpen) { CloseChat(); return true; }
            return false;
        }

        /// <summary>Raised by Defender; Day 4 offers the removal there.</summary>
        public event Action OnDefenderOpenedWhileInstalled;

        private void HandleDefenderOpened()
        {
            if (IsInstalled) OnDefenderOpenedWhileInstalled?.Invoke();
        }

        private RectTransform removalCard;

        /// <summary>Defender card: "Unwanted app found: VitaPulse Companion". Remove runs the uninstall animation.</summary>
        public void ShowRemovalOffer(Action onRemoved)
        {
            if (!IsInstalled) return;
            if (removalCard != null) Destroy(removalCard.gameObject);
            removalCard = Box(layer, "RemovalOffer", new Color(0.10f, 0.13f, 0.19f, 0.98f));
            removalCard.anchorMin = removalCard.anchorMax = new Vector2(0.5f, 0.5f);
            removalCard.pivot = new Vector2(0.5f, 0.5f);
            removalCard.sizeDelta = new Vector2(720f, 300f);
            Outline o = removalCard.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.96f, 0.42f, 0.42f, 1f); o.effectDistance = new Vector2(2f, -2f);
            Text t = Label(removalCard,
                "<b><color=#FCA5A5>HEALTHOS DEFENDER  ·  UNWANTED APP FOUND</color></b>\n\n" +
                "<b>VitaPulse Companion</b> (Vito)\nShows ads, asks for data, keeps talking.\n\nIT says it can go now.",
                19, new Color(0.90f, 0.93f, 0.97f, 1f), TextAnchor.UpperLeft);
            RectTransform tr = t.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(28f, 80f); tr.offsetMax = new Vector2(-28f, -24f);

            RectTransform rem = Box(removalCard, "Remove", new Color(0.72f, 0.16f, 0.20f, 1f));
            rem.anchorMin = rem.anchorMax = new Vector2(1f, 0f); rem.pivot = new Vector2(1f, 0f);
            rem.sizeDelta = new Vector2(260f, 52f); rem.anchoredPosition = new Vector2(-24f, 20f);
            Button rb = rem.gameObject.AddComponent<Button>();
            rb.targetGraphic = rem.GetComponent<Image>();
            rb.onClick.AddListener(() =>
            {
                Destroy(removalCard.gameObject);
                removalCard = null;
                SoundManager.Instance?.Play("evidence_unlock", 0.6f);
                Uninstall(onRemoved);
            });
            Text rt = Label(rem, "<b>Remove VitaPulse Companion</b>", 17, Color.white, TextAnchor.MiddleCenter);
            Stretch(rt.rectTransform, 0f);

            RectTransform keep = Box(removalCard, "Later", new Color(0.24f, 0.28f, 0.36f, 1f));
            keep.anchorMin = keep.anchorMax = new Vector2(1f, 0f); keep.pivot = new Vector2(1f, 0f);
            keep.sizeDelta = new Vector2(120f, 52f); keep.anchoredPosition = new Vector2(-296f, 20f);
            Button kb = keep.gameObject.AddComponent<Button>();
            kb.targetGraphic = keep.GetComponent<Image>();
            kb.onClick.AddListener(() => { Destroy(removalCard.gameObject); removalCard = null; });
            Text kt = Label(keep, "Later", 17, Color.white, TextAnchor.MiddleCenter);
            Stretch(kt.rectTransform, 0f);
            removalCard.SetAsLastSibling();
        }

        private IEnumerator UninstallRoutine(Action onDone)
        {
            CloseChat();
            bubble.gameObject.SetActive(false);
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1f, 0f, t / 0.5f);
                chatHead.localScale = new Vector3(s, s, 1f);
                chatHead.localRotation = Quaternion.Euler(0f, 0f, t * 540f);
                yield return null;
            }
            chatHead.gameObject.SetActive(false);
            chatHead.localScale = Vector3.one;
            chatHead.localRotation = Quaternion.identity;
            IsInstalled = false;
            if (CampaignStateManager.Instance != null) CampaignStateManager.Instance.CompanionRemoved = true;
            onDone?.Invoke();
        }

        private IEnumerator GlitchRoutine()
        {
            Image img = takeoverDim.GetComponent<Image>();
            Color[] cols =
            {
                new Color(0.25f, 0.05f, 0.40f, 0.92f), new Color(0.02f, 0.30f, 0.32f, 0.70f),
                new Color(0.40f, 0.08f, 0.30f, 0.90f), new Color(0.12f, 0.05f, 0.25f, 0.82f)
            };
            SoundManager.Instance?.Play("wrong_buzz", 0.35f);
            for (int i = 0; i < 8 && IsTakeover; i++)
            {
                img.color = cols[i % cols.Length];
                os?.ShakeDesktop(6f, 0.08f);
                yield return new WaitForSecondsRealtime(0.07f + (i % 3) * 0.03f);
            }
            if (IsTakeover) img.color = new Color(0.12f, 0.05f, 0.25f, 0.82f);
        }

        // ------------------------------------------------------------------ UI building

        private void DockChat()
        {
            chatWindow.anchorMin = chatWindow.anchorMax = new Vector2(1f, 0f);
            chatWindow.pivot = new Vector2(1f, 0f);
            chatWindow.sizeDelta = chatDockSize;
            chatWindow.anchoredPosition = new Vector2(-28f, 164f);
        }

        private void Build()
        {
            RectTransform desk = os.DesktopRoot;
            GameObject lg = new GameObject("VitoCompanionLayer", typeof(RectTransform));
            lg.transform.SetParent(desk, false);
            layer = lg.GetComponent<RectTransform>();
            Stretch(layer, 0f);
            // Above windows and pop-ups, below the OS toast (the toast moves itself to the top when shown).
            layer.SetAsLastSibling();

            // Takeover dim
            takeoverDim = Box(layer, "TakeoverDim", new Color(0.12f, 0.05f, 0.25f, 0.82f));
            takeoverDim.GetComponent<Image>().sprite = null;
            Stretch(takeoverDim, 0f);
            takeoverBanner = Label(takeoverDim, "<b>VITAPULSE COMPANION HAS TAKEN OVER THIS SCREEN</b>", 26, new Color(1f, 0.85f, 0.95f, 1f), TextAnchor.UpperCenter);
            RectTransform tbr = takeoverBanner.rectTransform;
            tbr.anchorMin = new Vector2(0f, 1f); tbr.anchorMax = new Vector2(1f, 1f); tbr.pivot = new Vector2(0.5f, 1f);
            tbr.sizeDelta = new Vector2(0f, 60f); tbr.anchoredPosition = new Vector2(0f, -40f);
            takeoverDim.gameObject.SetActive(false);

            // Chat head
            chatHead = Box(layer, "VitoChatHead", VitoViolet);
            chatHead.anchorMin = chatHead.anchorMax = new Vector2(1f, 0f);
            chatHead.pivot = new Vector2(0.5f, 0.5f);
            chatHead.sizeDelta = new Vector2(78f, 78f);
            chatHead.anchoredPosition = new Vector2(-70f, 116f);
            Outline cho = chatHead.gameObject.AddComponent<Outline>();
            cho.effectColor = VitoPink; cho.effectDistance = new Vector2(3f, -3f);
            Button chb = chatHead.gameObject.AddComponent<Button>();
            chb.targetGraphic = chatHead.GetComponent<Image>();
            chb.onClick.AddListener(() => { if (IsChatOpen) CloseChat(); else OpenChat(); });
            chatHead.gameObject.AddComponent<UIHoverFX>().Configure(1.08f);
            AddPortrait(chatHead, 64f);
            RectTransform badge = Box(chatHead, "Badge", new Color(0.90f, 0.15f, 0.25f, 1f), false);
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f); badge.pivot = new Vector2(0.5f, 0.5f);
            badge.sizeDelta = new Vector2(24f, 24f); badge.anchoredPosition = new Vector2(-8f, -8f);
            Text bt = Label(badge, "<b>1</b>", 14, Color.white, TextAnchor.MiddleCenter);
            Stretch(bt.rectTransform, 0f);
            chatHeadBadge = badge.gameObject;
            chatHeadBadge.SetActive(false);
            chatHead.gameObject.SetActive(false);

            // Ambient bubble
            bubble = Box(layer, "VitoBubble", new Color(1f, 1f, 1f, 0.98f));
            bubble.anchorMin = bubble.anchorMax = new Vector2(1f, 0f);
            bubble.pivot = new Vector2(1f, 0.5f);
            bubble.sizeDelta = new Vector2(520f, 92f);
            bubble.anchoredPosition = new Vector2(-122f, 116f);
            Outline bo = bubble.gameObject.AddComponent<Outline>();
            bo.effectColor = VitoViolet; bo.effectDistance = new Vector2(2f, -2f);
            Button bb = bubble.gameObject.AddComponent<Button>();
            bb.targetGraphic = bubble.GetComponent<Image>();
            bb.onClick.AddListener(OpenChat);
            bubbleText = Label(bubble, "", 17, new Color(0.22f, 0.14f, 0.38f, 1f), TextAnchor.MiddleLeft);
            RectTransform btr = bubbleText.rectTransform;
            btr.anchorMin = Vector2.zero; btr.anchorMax = Vector2.one;
            btr.offsetMin = new Vector2(18f, 8f); btr.offsetMax = new Vector2(-118f, -8f);
            RectTransform mute = Box(bubble, "Mute", new Color(0.88f, 0.86f, 0.94f, 1f));
            mute.anchorMin = mute.anchorMax = new Vector2(1f, 0.5f); mute.pivot = new Vector2(1f, 0.5f);
            mute.sizeDelta = new Vector2(96f, 38f); mute.anchoredPosition = new Vector2(-12f, 0f);
            Button mb = mute.gameObject.AddComponent<Button>();
            mb.targetGraphic = mute.GetComponent<Image>();
            mb.onClick.AddListener(() =>
            {
                bool first = !IsMuted;
                Mute(3600f * 0.04f); // one in-game hour of a shift is about two and a half real minutes
                if (first) PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 1);
                os?.ShowOSToast("Vito muted", "No more Companion bubbles for the next hour.", false, null);
            });
            Text mt = Label(mute, "Mute 1h", 15, new Color(0.30f, 0.22f, 0.48f, 1f), TextAnchor.MiddleCenter);
            Stretch(mt.rectTransform, 0f);
            bubble.gameObject.SetActive(false);

            // Chat window
            chatWindow = Box(layer, "VitoChat", ChatBg);
            DockChat();
            Outline cwo = chatWindow.gameObject.AddComponent<Outline>();
            cwo.effectColor = VitoViolet; cwo.effectDistance = new Vector2(2f, -2f);

            RectTransform head = Box(chatWindow, "Head", VitoViolet, false);
            head.anchorMin = new Vector2(0f, 1f); head.anchorMax = new Vector2(1f, 1f); head.pivot = new Vector2(0.5f, 1f);
            head.sizeDelta = new Vector2(0f, 74f); head.anchoredPosition = Vector2.zero;
            RectTransform av = Box(head, "Avatar", VitoPink, false);
            av.anchorMin = av.anchorMax = new Vector2(0f, 0.5f); av.pivot = new Vector2(0f, 0.5f);
            av.sizeDelta = new Vector2(54f, 54f); av.anchoredPosition = new Vector2(14f, 0f);
            AddPortrait(av, 46f);
            chatTitle = Label(head, "<b>VitaPulse Companion</b>\n<size=14><color=#E9D5FF>Vito  ·  online  ·  sandboxed by DHIO IT</color></size>", 20, Color.white, TextAnchor.MiddleLeft);
            RectTransform ctr = chatTitle.rectTransform;
            ctr.anchorMin = Vector2.zero; ctr.anchorMax = Vector2.one; ctr.offsetMin = new Vector2(80f, 0f); ctr.offsetMax = new Vector2(-70f, 0f);
            RectTransform close = Box(head, "Close", new Color(1f, 1f, 1f, 0.18f));
            close.anchorMin = close.anchorMax = new Vector2(1f, 0.5f); close.pivot = new Vector2(1f, 0.5f);
            close.sizeDelta = new Vector2(44f, 40f); close.anchoredPosition = new Vector2(-14f, 0f);
            Button clb = close.gameObject.AddComponent<Button>();
            clb.targetGraphic = close.GetComponent<Image>();
            clb.onClick.AddListener(CloseChat);
            Text clt = Label(close, "<b>—</b>", 20, Color.white, TextAnchor.MiddleCenter);
            Stretch(clt.rectTransform, 0f);

            GameObject sv = new GameObject("Messages", typeof(RectTransform));
            sv.transform.SetParent(chatWindow, false);
            RectTransform svRt = sv.GetComponent<RectTransform>();
            svRt.anchorMin = Vector2.zero; svRt.anchorMax = Vector2.one;
            svRt.offsetMin = new Vector2(12f, 170f); svRt.offsetMax = new Vector2(-12f, -82f);
            sv.AddComponent<RectMask2D>();
            chatScroll = sv.AddComponent<ScrollRect>();
            chatScroll.horizontal = false; chatScroll.scrollSensitivity = 30f;
            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(sv.transform, false);
            chatList = content.GetComponent<RectTransform>();
            chatList.anchorMin = new Vector2(0f, 1f); chatList.anchorMax = new Vector2(1f, 1f); chatList.pivot = new Vector2(0.5f, 1f);
            chatList.sizeDelta = Vector2.zero;
            VerticalLayoutGroup v = content.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10; v.padding = new RectOffset(6, 6, 8, 8);
            v.childControlWidth = true; v.childForceExpandWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            chatScroll.content = chatList;
            chatScroll.viewport = svRt;

            // Footer: status, choices, attach
            chatStatus = Label(chatWindow, "", 15, new Color(0.36f, 0.30f, 0.48f, 1f), TextAnchor.MiddleLeft);
            RectTransform cs = chatStatus.rectTransform;
            cs.anchorMin = new Vector2(0f, 0f); cs.anchorMax = new Vector2(1f, 0f); cs.pivot = new Vector2(0.5f, 0f);
            cs.sizeDelta = new Vector2(-28f, 48f); cs.anchoredPosition = new Vector2(0f, 116f);

            GameObject cr = new GameObject("Choices", typeof(RectTransform));
            cr.transform.SetParent(chatWindow, false);
            choiceRow = cr.GetComponent<RectTransform>();
            choiceRow.anchorMin = new Vector2(0f, 0f); choiceRow.anchorMax = new Vector2(1f, 0f); choiceRow.pivot = new Vector2(0.5f, 0f);
            choiceRow.sizeDelta = new Vector2(-28f, 48f); choiceRow.anchoredPosition = new Vector2(0f, 66f);
            HorizontalLayoutGroup ch = cr.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 10; ch.childControlWidth = true; ch.childForceExpandWidth = false; ch.childControlHeight = true; ch.childForceExpandHeight = true;
            ch.childAlignment = TextAnchor.MiddleRight;

            RectTransform att = Box(chatWindow, "Attach", PlayerBubble);
            att.anchorMin = new Vector2(0f, 0f); att.anchorMax = new Vector2(1f, 0f); att.pivot = new Vector2(0.5f, 0f);
            att.sizeDelta = new Vector2(-28f, 50f); att.anchoredPosition = new Vector2(0f, 12f);
            attachBtn = att.gameObject.AddComponent<Button>();
            attachBtn.targetGraphic = att.GetComponent<Image>();
            attachBtn.onClick.AddListener(OpenPicker);
            att.gameObject.AddComponent<UIHoverFX>().Configure(1.02f);
            Text at = Label(att, "<b>📎  Attach evidence</b>", 19, Color.white, TextAnchor.MiddleCenter);
            Stretch(at.rectTransform, 0f);
            attachBtn.interactable = false;
            chatWindow.gameObject.SetActive(false);

            // OBJECTION splash
            splash = Box(layer, "ObjectionSplash", new Color(0.49f, 0.12f, 0.16f, 0.95f), false);
            splash.anchorMin = splash.anchorMax = new Vector2(0.5f, 0.5f);
            splash.pivot = new Vector2(0.5f, 0.5f);
            splash.sizeDelta = new Vector2(820f, 200f);
            splash.localRotation = Quaternion.Euler(0f, 0f, -6f);
            Outline so = splash.gameObject.AddComponent<Outline>();
            so.effectColor = new Color(0.96f, 0.82f, 0.46f, 1f); so.effectDistance = new Vector2(5f, -5f);
            splashText = Label(splash, "OBJECTION!", 96, new Color(1f, 0.95f, 0.85f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(splashText.rectTransform, 0f);
            splash.gameObject.SetActive(false);

            picker = EvidencePicker.Create(layer, font);

            layer.gameObject.SetActive(true);
        }

        private RectTransform AddMessage(string text, bool fromPlayer, Texture2D image, bool card = false)
        {
            GameObject rowGo = new GameObject(fromPlayer ? "MsgYou" : "MsgVito", typeof(RectTransform));
            rowGo.transform.SetParent(chatList, false);
            HorizontalLayoutGroup h = rowGo.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = fromPlayer ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true; h.childForceExpandHeight = false;
            h.padding = fromPlayer ? new RectOffset(80, 0, 0, 0) : new RectOffset(0, 80, 0, 0);

            Color bg = fromPlayer ? (card ? new Color(0.97f, 0.93f, 0.80f, 1f) : PlayerBubble) : VitoBubble;
            Color fg = fromPlayer ? (card ? new Color(0.25f, 0.16f, 0.10f, 1f) : Color.white) : new Color(0.20f, 0.12f, 0.34f, 1f);
            RectTransform b = Box(rowGo.transform, "Bubble", bg, false);
            VerticalLayoutGroup bv = b.gameObject.AddComponent<VerticalLayoutGroup>();
            bv.padding = new RectOffset(16, 16, 10, 10);
            bv.childControlWidth = true; bv.childControlHeight = true; bv.childForceExpandWidth = true; bv.childForceExpandHeight = false;
            ContentSizeFitter f = b.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Mathf.Min(IsTakeover ? 700f : 400f, 60f + (text ?? "").Length * 9f);
            Text t = Label(b, text, 17, fg, TextAnchor.UpperLeft);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            ScrollToBottom();
            return rowGo.GetComponent<RectTransform>();
        }

        private void ScrollToBottom()
        {
            if (chatScroll == null || !isActiveAndEnabled) return;
            StartCoroutine(ScrollNextFrame());
        }

        private IEnumerator ScrollNextFrame()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (chatScroll != null) chatScroll.verticalNormalizedPosition = 0f;
        }

        private void AddPortrait(RectTransform parent, float size)
        {
            if (vitoTex != null)
            {
                GameObject go = new GameObject("Portrait", typeof(RectTransform));
                go.transform.SetParent(parent, false);
                RawImage ri = go.AddComponent<RawImage>();
                ri.texture = vitoTex; ri.raycastTarget = false;
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(size, size);
            }
            else
            {
                Text t = Label(parent, "<b>V</b>", Mathf.RoundToInt(size * 0.6f), Color.white, TextAnchor.MiddleCenter);
                Stretch(t.rectTransform, 0f);
            }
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

        private static void Stretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}
