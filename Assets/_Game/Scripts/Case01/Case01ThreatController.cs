using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Random = UnityEngine.Random;
using UnityEngine.UI;

namespace HealthFiles
{
    public class HoverUrlHelper : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Text targetText;
        private string hoverUrl;
        private bool isTrap;

        public void Init(Text previewText, string url, bool trap)
        {
            targetText = previewText;
            hoverUrl = url;
            isTrap = trap;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (targetText == null) return;
            bool adShield = Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.HasAdShieldModule;
            targetText.color = isTrap ? new Color(1f, 0.56f, 0.54f) : new Color(0.55f, 0.95f, 0.72f);
            string tag = (isTrap && adShield) ? "  [AD-SHIELD: TRAP!]" : "";
            targetText.text = $"URL: {hoverUrl}{tag}";
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (targetText == null) return;
            targetText.color = new Color(0.75f, 0.80f, 0.88f);
            targetText.text = "Hover any button to inspect destination link...";
        }
    }

    /// <summary>
    /// Dark-Pattern Cyber Threat Controller for HealthOS 26.2:
    /// - 5 realistic dark-pattern traps + Legitimate Signed vs Fake Defender Module Update dialogs
    /// - Ad-Shield v2.4 module slows spawn rate by 35% & flags traps in Hover URL preview
    /// - Rogue BadUSB HID anomalies in Wave 3 until physically confiscated at PC Tower
    /// - Single slim TopBreachWarningBar (never blocks Defender!) with C2 Network Lock instructions
    /// </summary>
    public class Case01ThreatController : MonoBehaviour
    {
        public static Case01ThreatController Instance { get; private set; }

        private RectTransform popupLayer;
        private RectTransform crimsonEdgeVignette;
        private CanvasGroup crimsonEdgeGroup;
        private RectTransform ambushTelegraphRect;
        private readonly List<GameObject> activePopups = new List<GameObject>();
        private readonly List<GameObject> scarewareChaosWindows = new List<GameObject>();
        private GameObject activeModuleDialog;
        private Button breachBannerDefenderBtn;
        private Text breachBannerText;

        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;
        private Texture2D vignetteTex;
        private float spawnTimer;
        private float moduleUpdateTimer = 11f;
        private float rogueUsbTimer = 14f;
        private int archetypeCursor;
        private int moduleOfferCursor;
        private bool spawningAmbush;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void InitializeOverlay(Transform overlayRoot, Font ui, Font mono, Sprite rounded)
        {
            uiFont = ui;
            monoFont = mono;
            roundedSprite = rounded;

            GameObject vigGo = new GameObject("MalwareCrimsonVignette");
            vigGo.transform.SetParent(overlayRoot, false);
            crimsonEdgeVignette = vigGo.AddComponent<RectTransform>();
            SetFill(crimsonEdgeVignette, 0f, 0f);
            crimsonEdgeGroup = vigGo.AddComponent<CanvasGroup>();
            crimsonEdgeGroup.alpha = 0.65f;
            crimsonEdgeGroup.blocksRaycasts = false;
            crimsonEdgeGroup.interactable = false;

            // Smooth full-screen procedural edge-fade vignette frame (unmistakable crimson tension around all 4 edges, 100% clear center!)
            vignetteTex = BuildSoftVignetteTexture(256);
            RawImage vigImg = vigGo.AddComponent<RawImage>();
            vigImg.texture = vignetteTex;
            vigImg.color = Color.white;
            vigImg.raycastTarget = false;
            vigGo.SetActive(false);

            GameObject popGo = new GameObject("AdwarePopupLayer");
            popGo.transform.SetParent(overlayRoot, false);
            popupLayer = popGo.AddComponent<RectTransform>();
            SetFill(popupLayer, 0f, 0f);

            GameObject telGo = new GameObject("AmbushTelegraph");
            telGo.transform.SetParent(overlayRoot, false);
            ambushTelegraphRect = telGo.AddComponent<RectTransform>();
            ambushTelegraphRect.anchorMin = new Vector2(1f, 0f); ambushTelegraphRect.anchorMax = new Vector2(1f, 0f);
            ambushTelegraphRect.pivot = new Vector2(1f, 0f);
            ambushTelegraphRect.sizeDelta = new Vector2(540f, 290f);
            ambushTelegraphRect.anchoredPosition = new Vector2(-42f, 84f);
            Image telImg = telGo.AddComponent<Image>();
            telImg.color = new Color(0.95f, 0.35f, 0.12f, 0.25f);
            telImg.raycastTarget = false;
            Outline telOl = telGo.AddComponent<Outline>();
            telOl.effectColor = Case01Palette.HighlightGold; telOl.effectDistance = new Vector2(4f, -4f);
            Text telTxt = MakeText(telGo.transform, "Tel", "INCOMING ADWARE POP-UP!", 22, Case01Palette.HighlightGold, TextAnchor.MiddleCenter, true);
            SetFill(telTxt.GetComponent<RectTransform>(), 12f, 12f);
            telGo.SetActive(false);
        }

        private void Update()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || Case01DesktopOS.Instance == null || !Case01DesktopOS.Instance.IsOpen)
            {
                return;
            }

            if (crimsonEdgeVignette != null && crimsonEdgeVignette.gameObject.activeSelf && crimsonEdgeGroup != null)
            {
                float baseAlpha = 0.22f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.0f);
                if (Case01DesktopOS.Instance.ActiveAppId == "defender") baseAlpha *= 0.55f;
                crimsonEdgeGroup.alpha = baseAlpha;
            }

            if (breachBannerDefenderBtn != null)
            {
                bool inDefender = Case01DesktopOS.Instance.ActiveAppId == "defender";
                if (breachBannerDefenderBtn.gameObject.activeSelf == inDefender)
                {
                    breachBannerDefenderBtn.gameObject.SetActive(!inDefender);
                }
            }
            if (breachBannerText != null && sm.IsInfected)
            {
                breachBannerText.text = sm.IsC2NetworkLocked
                    ? "<b>C2 NETWORK LOCK:</b>  Press [Esc] -> Click PC Tower -> UNPLUG ETHERNET CABLE!   •   <b>CLOCK 2×</b>"
                    : "<b>BREACH ACTIVE:</b>  Open HealthOS Defender to run HEX BREACH PROTOCOL!   •   <b>CLOCK 2×</b>";
            }

            if (!sm.IsShiftRunning || sm.IsInfected || sm.IsFocusActive || spawningAmbush) return;

            // Day 0 training: only the tutorial's scripted pop-up and update appear.
            if (sm.IsTrainingMode) return;

            // Legitimate vs Fake Defender Module Update Offers (from Marco's IT Tickets!)
            moduleUpdateTimer -= Time.deltaTime;
            if (moduleUpdateTimer <= 0f)
            {
                moduleUpdateTimer = 22f;
                TrySpawnModuleUpdateDialog(sm);
            }

            // Wave 3 Rogue BadUSB HID anomaly pressure
            if (sm.IsRogueUsbPresent && sm.CurrentWave >= 3)
            {
                rogueUsbTimer -= Time.deltaTime;
                if (rogueUsbTimer <= 0f)
                {
                    rogueUsbTimer = 17f;
                    SpawnPopupCard(0, new Vector2(Random.Range(-360f, 360f), Random.Range(-100f, 120f)),
                        "CONGRATULATIONS! YOU WON A FREE PHONE!");
                }
            }

            AuditFileDef file = sm.CurrentFile;
            if (file == null || !file.spawnsPopups) return;

            float adShieldMult = sm.HasAdShieldModule ? 1.35f : 1.0f;
            float hydMult = sm.IsHydrationActive ? 1.30f : 1.0f;
            float rogueClearedMult = sm.IsRogueUsbRemoved ? 2.0f : 1.0f;
            float interval = (sm.PopupIntervalSeconds * adShieldMult * hydMult * rogueClearedMult) / Mathf.Max(0.5f, file.popupRateMultiplier);
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= interval)
            {
                spawnTimer = 0f;
                SpawnDarkPatternThreat();
            }
        }

        public void ResetForNewShift()
        {
            ClearAllThreats();
            moduleUpdateTimer = 11f;
            rogueUsbTimer = 14f;
            archetypeCursor = 0;
            moduleOfferCursor = 0;
        }

        public void ClearAllThreats()
        {
            StopAllCoroutines();
            spawningAmbush = false;
            spawnTimer = 0f;
            if (ambushTelegraphRect != null) ambushTelegraphRect.gameObject.SetActive(false);
            ClearList(activePopups);
            ClearList(scarewareChaosWindows);
            if (activeModuleDialog != null) { Destroy(activeModuleDialog); activeModuleDialog = null; }
            if (trainingPopup != null) { Destroy(trainingPopup); trainingPopup = null; }
            if (trainingModuleDialog != null) { Destroy(trainingModuleDialog); trainingModuleDialog = null; }
            breachBannerDefenderBtn = null;
            breachBannerText = null;
            if (crimsonEdgeVignette != null) crimsonEdgeVignette.gameObject.SetActive(false);
        }

        public void ClearPopupsOnly()
        {
            ClearList(activePopups);
            if (activeModuleDialog != null) { Destroy(activeModuleDialog); activeModuleDialog = null; }
        }

        public void ClearInfectionChaos()
        {
            ClearList(scarewareChaosWindows);
            breachBannerDefenderBtn = null;
            breachBannerText = null;
            if (crimsonEdgeVignette != null) crimsonEdgeVignette.gameObject.SetActive(false);
        }

        private static void ClearList(List<GameObject> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i] != null) Destroy(list[i]);
            }
            list.Clear();
        }

        public void SpawnTyposquatPopup()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsShiftRunning || sm.IsTrainingMode || sm.IsInfected || activePopups.Count >= 3) return;
            SpawnPopupCard(1,new Vector2(Random.Range(-220f, 220f), Random.Range(-60f, 80f)),
                "MALICIOUS TYPOSQUAT SCRIPT DETECTED!");
        }

        // ================= DAY 0 TRAINING (scripted, no infection) =================

        private GameObject trainingPopup;
        private GameObject trainingModuleDialog;

        public bool HasActiveTrainingPopup => trainingPopup != null;
        public bool HasActiveTrainingModuleOffer => trainingModuleDialog != null;

        public RectTransform GetTutorialAnchor(string key)
        {
            if (key == "training_popup") return trainingPopup != null ? trainingPopup.GetComponent<RectTransform>() : null;
            if (key == "training_module") return trainingModuleDialog != null ? trainingModuleDialog.GetComponent<RectTransform>() : null;
            if (key == "training_popup_dismiss" && trainingPopup != null)
            {
                Transform t = trainingPopup.transform.Find("SafeDismiss");
                return t as RectTransform;
            }
            return null;
        }

        public void SetTrainingModuleVisible(bool visible)
        {
            if (trainingModuleDialog != null && trainingModuleDialog.activeSelf != visible)
            {
                trainingModuleDialog.SetActive(visible);
            }
        }

        public void ClearTrainingObjects()
        {
            if (trainingPopup != null) { Destroy(trainingPopup); trainingPopup = null; }
            if (trainingModuleDialog != null) { Destroy(trainingModuleDialog); trainingModuleDialog = null; }
            if (crimsonEdgeVignette != null) crimsonEdgeVignette.gameObject.SetActive(false);
        }

        /// <summary>Day 0: a classic fake "BLOCK & CLEAN VIRUS" pop-up. The trap never infects; it just reports back.</summary>
        public void SpawnTrainingPopup(Action onSafe, Action onTrap)
        {
            if (popupLayer == null) return;
            if (trainingPopup != null) Destroy(trainingPopup);

            GameObject card = new GameObject("TrainingPopup");
            card.transform.SetParent(popupLayer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(520f, 285f);
            rt.anchoredPosition = new Vector2(180f, 40f);

            Image bg = card.AddComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
            bg.color = new Color(0.14f, 0.11f, 0.13f, 0.99f);
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = Case01Palette.MalwareRed; ol.effectDistance = new Vector2(3f, -3f);

            RectTransform tBar = MakePanel(card.transform, "TitleBar", Case01Palette.AlertCrimson, false, false);
            tBar.anchorMin = new Vector2(0f, 1f); tBar.anchorMax = new Vector2(1f, 1f); tBar.pivot = new Vector2(0.5f, 1f);
            tBar.sizeDelta = new Vector2(0f, 42f); tBar.anchoredPosition = Vector2.zero;
            WindowDragHandle.Attach(tBar, rt);
            MakeText(tBar, "Title", "SECURITY WARNING", 15, Color.white, TextAnchor.MiddleLeft, true)
                .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 14f, 460f);

            RectTransform urlBar = MakePanel(card.transform, "HoverUrlStrip", new Color(0.08f, 0.10f, 0.13f, 1f), false, false);
            urlBar.anchorMin = new Vector2(0f, 0f); urlBar.anchorMax = new Vector2(1f, 0f); urlBar.pivot = new Vector2(0.5f, 0f);
            urlBar.sizeDelta = new Vector2(0f, 32f); urlBar.anchoredPosition = Vector2.zero;
            Text hoverTxt = MakeText(urlBar, "HoverTxt", "Hover a button to see where it leads...", 14, new Color(0.75f, 0.80f, 0.88f), TextAnchor.MiddleLeft, false);
            if (monoFont != null) hoverTxt.font = monoFont;
            SetFill(hoverTxt.GetComponent<RectTransform>(), 12f, 2f);

            Text head = MakeText(card.transform, "H", "YOUR COMPUTER HAS 3 VIRUSES!\nClean them now for free", 20, Case01Palette.TextLight, TextAnchor.MiddleCenter, true);
            PlaceRect(head.GetComponent<RectTransform>(), 0.06f, 0.48f, 0.94f, 0.80f);

            Button trap = MakeButton(card.transform, "FakeGreenBlock", "BLOCK & CLEAN VIRUS", Case01Palette.VerifiedPine, Color.white, 18, () =>
            {
                if (trainingPopup == card) trainingPopup = null;
                Destroy(card);
                SoundManager.Instance?.Play("wrong_buzz", 0.7f);
                StartCoroutine(TrainingRedFlashRoutine());
                Case01DesktopOS.Instance?.ShakeDesktop(9f, 0.25f);
                onTrap?.Invoke();
            });
            AttachHover(trap, hoverTxt, "http://free-pc-clean.ru/virus.exe", true);
            PlaceRect(trap.GetComponent<RectTransform>(), 0.06f, 0.18f, 0.64f, 0.42f);

            Button safe = MakeButton(card.transform, "SafeDismiss", "Dismiss", new Color(0.28f, 0.31f, 0.36f, 1f), Case01Palette.TextLight, 16, () =>
            {
                if (trainingPopup == card) trainingPopup = null;
                Destroy(card);
                SoundManager.Instance?.Play("ui_click", 0.5f);
                Case01ShiftManager.Instance?.RecordPopupBlocked();
                Case01WorkstationUI.Instance?.SetStatusLine("Pop-up closed safely.", Case01Palette.VerifiedPine);
                onSafe?.Invoke();
            });
            AttachHover(safe, hoverTxt, "healthos://close-safe", false);
            PlaceRect(safe.GetComponent<RectTransform>(), 0.68f, 0.18f, 0.94f, 0.42f);

            trainingPopup = card;
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            StartCoroutine(Case01Palette.ScalePop(rt, 0.74f, 1f, 0.20f, Case01Palette.OutBack));
        }

        /// <summary>
        /// a Day 1 style fake pop-up for Days 2-4 (same card, drag bar and hover link preview).
        /// The trap button calls onTrap (the day controller decides the cost); Dismiss calls onSafe.
        /// </summary>
        public GameObject SpawnDayPopup(string title, string headline, string trapLabel, string trapUrl, Action onTrap, Action onSafe)
        {
            if (popupLayer == null) return null;
            GameObject card = new GameObject("DayPopup");
            card.transform.SetParent(popupLayer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(520f, 285f);
            rt.anchoredPosition = new Vector2(220f, 60f);

            Image bg = card.AddComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
            bg.color = new Color(0.14f, 0.11f, 0.13f, 0.99f);
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = Case01Palette.MalwareRed; ol.effectDistance = new Vector2(3f, -3f);

            RectTransform tBar = MakePanel(card.transform, "TitleBar", Case01Palette.AlertCrimson, false, false);
            tBar.anchorMin = new Vector2(0f, 1f); tBar.anchorMax = new Vector2(1f, 1f); tBar.pivot = new Vector2(0.5f, 1f);
            tBar.sizeDelta = new Vector2(0f, 42f); tBar.anchoredPosition = Vector2.zero;
            WindowDragHandle.Attach(tBar, rt);
            MakeText(tBar, "Title", title, 15, Color.white, TextAnchor.MiddleLeft, true)
                .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 14f, 460f);

            RectTransform urlBar = MakePanel(card.transform, "HoverUrlStrip", new Color(0.08f, 0.10f, 0.13f, 1f), false, false);
            urlBar.anchorMin = new Vector2(0f, 0f); urlBar.anchorMax = new Vector2(1f, 0f); urlBar.pivot = new Vector2(0.5f, 0f);
            urlBar.sizeDelta = new Vector2(0f, 32f); urlBar.anchoredPosition = Vector2.zero;
            Text hoverTxt = MakeText(urlBar, "HoverTxt", "Hover a button to see where it leads...", 14, new Color(0.75f, 0.80f, 0.88f), TextAnchor.MiddleLeft, false);
            if (monoFont != null) hoverTxt.font = monoFont;
            SetFill(hoverTxt.GetComponent<RectTransform>(), 12f, 2f);

            Text head = MakeText(card.transform, "H", headline, 20, Case01Palette.TextLight, TextAnchor.MiddleCenter, true);
            PlaceRect(head.GetComponent<RectTransform>(), 0.06f, 0.48f, 0.94f, 0.80f);

            Button trap = MakeButton(card.transform, "Trap", trapLabel, Case01Palette.VerifiedPine, Color.white, 18, () =>
            {
                activePopups.Remove(card);
                Destroy(card);
                SoundManager.Instance?.Play("wrong_buzz", 0.7f);
                StartCoroutine(TrainingRedFlashRoutine());
                Case01DesktopOS.Instance?.ShakeDesktop(9f, 0.25f);
                onTrap?.Invoke();
            });
            AttachHover(trap, hoverTxt, trapUrl, true);
            PlaceRect(trap.GetComponent<RectTransform>(), 0.06f, 0.18f, 0.64f, 0.42f);

            Button safe = MakeButton(card.transform, "SafeDismiss", "Dismiss", new Color(0.28f, 0.31f, 0.36f, 1f), Case01Palette.TextLight, 16, () =>
            {
                activePopups.Remove(card);
                Destroy(card);
                SoundManager.Instance?.Play("ui_click", 0.5f);
                onSafe?.Invoke();
            });
            AttachHover(safe, hoverTxt, "healthos://close-safe", false);
            PlaceRect(safe.GetComponent<RectTransform>(), 0.68f, 0.18f, 0.94f, 0.42f);

            activePopups.Add(card);
            card.transform.SetAsLastSibling();
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            StartCoroutine(Case01Palette.ScalePop(rt, 0.74f, 1f, 0.20f, Case01Palette.OutBack));
            return card;
        }

        private IEnumerator TrainingRedFlashRoutine()
        {
            if (crimsonEdgeVignette == null || crimsonEdgeGroup == null) yield break;
            crimsonEdgeVignette.gameObject.SetActive(true);
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                crimsonEdgeGroup.alpha = Mathf.Lerp(0.85f, 0f, t / 1.1f);
                yield return null;
            }
            crimsonEdgeVignette.gameObject.SetActive(false);
            crimsonEdgeGroup.alpha = 0.65f;
        }

        /// <summary>Day 0: one real Defender update that matches Marco's training mail.</summary>
        public void SpawnTrainingModuleOffer(Action onInstalled, Action onBlocked)
        {
            if (popupLayer == null) return;
            if (trainingModuleDialog != null) Destroy(trainingModuleDialog);

            GameObject card = new GameObject("TrainingModuleUpdate");
            card.transform.SetParent(popupLayer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(540f, 305f);
            rt.anchoredPosition = new Vector2(220f, 20f);

            Image bg = card.AddComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
            bg.color = Case01Palette.GlassDark;
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = Case01Palette.FocusCyan; ol.effectDistance = new Vector2(2.5f, -2.5f);

            RectTransform tBar = MakePanel(card.transform, "TitleBar", new Color(0.12f, 0.24f, 0.36f, 1f), false, false);
            tBar.anchorMin = new Vector2(0f, 1f); tBar.anchorMax = new Vector2(1f, 1f); tBar.pivot = new Vector2(0.5f, 1f);
            tBar.sizeDelta = new Vector2(0f, 42f);
            WindowDragHandle.Attach(tBar, rt);
            MakeText(tBar, "T", "HEALTHOS DEFENDER — SECURITY UPDATE", 15, Color.white, TextAnchor.MiddleLeft, true)
                .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 16f, 480f);

            Text body = MakeText(card.transform, "Body",
                $"<b>Package:</b>  {Day0TrainingData.ModulePackage}\n" +
                $"<b>Ticket:</b>  {Day0TrainingData.ModuleTicket}   <b>Code:</b>  <color=#7DD3FC>{Day0TrainingData.ModuleCode}</color>\n" +
                $"<b>From:</b>  <color=#FDE047>{Day0TrainingData.ModuleDomain}</color>\n\n" +
                "<color=#94A3B8><i>Check the Ticket and Code against IT's email in DHIO Mail!</i></color>",
                16, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            if (monoFont != null) body.font = monoFont;
            PlaceRect(body.GetComponent<RectTransform>(), 0.05f, 0.32f, 0.95f, 0.82f);

            Button installBtn = MakeButton(card.transform, "Install", "INSTALL UPDATE", Case01Palette.VerifiedPine, Color.white, 16, () =>
            {
                if (trainingModuleDialog == card) trainingModuleDialog = null;
                Destroy(card);
                Case01ShiftManager.Instance?.InstallDefenderModule("adshield");
                Case01DesktopOS.Instance?.ShowOSToast("DEFENDER UPGRADED", $"{Day0TrainingData.ModulePackage} installed.", false, null);
                Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
                onInstalled?.Invoke();
            });
            PlaceRect(installBtn.GetComponent<RectTransform>(), 0.05f, 0.08f, 0.56f, 0.26f);

            Button blockBtn = MakeButton(card.transform, "Block", "BLOCK", new Color(0.24f, 0.28f, 0.36f), Color.white, 15, () =>
            {
                if (trainingModuleDialog == card) trainingModuleDialog = null;
                Destroy(card);
                SoundManager.Instance?.Play("ui_click", 0.45f);
                onBlocked?.Invoke();
            });
            PlaceRect(blockBtn.GetComponent<RectTransform>(), 0.60f, 0.08f, 0.95f, 0.26f);

            trainingModuleDialog = card;
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            StartCoroutine(Case01Palette.ScalePop(rt, 0.80f, 1f, 0.18f, Case01Palette.OutBack));
        }

        private void TrySpawnModuleUpdateDialog(Case01ShiftManager sm)
        {
            if (popupLayer == null || activeModuleDialog != null || !sm.IsLanConnected) return;

            // Offer the first uninstalled Defender module unlocked up to the current wave so missed modules stay obtainable!
            int wave = sm.CurrentWave;
            string modId = null;
            if (!sm.HasAdShieldModule) modId = "adshield";
            else if (wave >= 2 && !sm.HasWhoisLensModule) modId = "whoislens";
            else if (wave >= 3 && !sm.HasCertGuardModule) modId = "certguard";
            if (string.IsNullOrEmpty(modId)) return;

            bool isFakeTrap = (moduleOfferCursor % 2 == 1);
            moduleOfferCursor++;

            string pkgName = modId == "adshield" ? "Ad-Shield Filter v2.4"
                           : (modId == "whoislens" ? "WHOIS Auto-Lens v1.2" : "CertGuard SSL v3.0");
            string ticket = modId == "adshield" ? "#IT-409" : (modId == "whoislens" ? "#IT-512" : "#IT-601");
            string realSha = modId == "adshield" ? "7F9A" : (modId == "whoislens" ? "3C8E" : "9B2D");

            string domain = isFakeTrap ? "updates.dhio-eu.biz" : "updates.dhio.europa.eu";
            string sha = isFakeTrap ? (realSha.Substring(0, 3) + "F") : realSha;

            GameObject card = new GameObject($"ModuleUpdate_{(isFakeTrap ? "Fake" : "Real")}");
            card.transform.SetParent(popupLayer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(540f, 305f);
            rt.anchoredPosition = new Vector2(Random.Range(-260f, 260f), Random.Range(-70f, 110f));

            Image bg = card.AddComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
            bg.color = Case01Palette.GlassDark;
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = Case01Palette.FocusCyan; ol.effectDistance = new Vector2(2.5f, -2.5f);

            RectTransform tBar = MakePanel(card.transform, "TitleBar", new Color(0.12f, 0.24f, 0.36f, 1f), false, false);
            tBar.anchorMin = new Vector2(0f, 1f); tBar.anchorMax = new Vector2(1f, 1f); tBar.pivot = new Vector2(0.5f, 1f);
            tBar.sizeDelta = new Vector2(0f, 42f);
            WindowDragHandle.Attach(tBar, rt);
            MakeText(tBar, "T", "HEALTHOS DEFENDER — SECURITY MODULE UPDATE", 15, Color.white, TextAnchor.MiddleLeft, true)
                .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 16f, 480f);

            Text body = MakeText(card.transform, "Body",
                $"<b>Package:</b>  {pkgName}\n" +
                $"<b>Ticket:</b>  {ticket}   •   <b>SHA:</b>  <color=#7DD3FC>{sha}</color>\n" +
                $"<b>Publisher:</b>  <color=#FDE047>{domain}</color>\n\n" +
                "<color=#94A3B8><i>Check the Ticket and Code against IT's email in DHIO Mail!</i></color>",
                16, Case01Palette.TextLight, TextAnchor.UpperLeft, false);
            if (monoFont != null) body.font = monoFont;
            PlaceRect(body.GetComponent<RectTransform>(), 0.05f, 0.32f, 0.95f, 0.82f);

            Button installBtn = MakeButton(card.transform, "Install", "INSTALL MODULE", Case01Palette.VerifiedPine, Color.white, 16, () =>
            {
                if (activeModuleDialog == card) activeModuleDialog = null;
                Destroy(card);
                if (isFakeTrap)
                {
                    TriggerInfection($"Installed spoofed Defender update from {domain} (bad SHA {sha})!", forceC2Lock: wave >= 2);
                }
                else
                {
                    sm.InstallDefenderModule(modId);
                    Case01DesktopOS.Instance?.ShowOSToast("DEFENDER UPGRADED", $"{pkgName} installed (+8 Navigation DHLI)!", false, () =>
                        Case01DesktopOS.Instance?.OpenApp("defender"));
                    Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
                }
            });
            PlaceRect(installBtn.GetComponent<RectTransform>(), 0.05f, 0.08f, 0.56f, 0.26f);

            Button blockBtn = MakeButton(card.transform, "Block", "BLOCK & DISMISS", new Color(0.24f, 0.28f, 0.36f), Color.white, 15, () =>
            {
                if (activeModuleDialog == card) activeModuleDialog = null;
                Destroy(card);
                if (isFakeTrap)
                {
                    DismissSafely(null, $"Blocked a fake update ({domain}). It didn't match IT's email!", 4);
                }
                else
                {
                    SoundManager.Instance?.Play("ui_click", 0.45f);
                    Case01WorkstationUI.Instance?.SetStatusLine("Skipped signed update — wait for next IT rollout.", Case01Palette.TextMuted);
                }
            });
            PlaceRect(blockBtn.GetComponent<RectTransform>(), 0.60f, 0.08f, 0.95f, 0.26f);

            // Track separately from adware popups so verifying in DHIO Chat never triggers the 3-popup overflow breach!
            activeModuleDialog = card;
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            StartCoroutine(Case01Palette.ScalePop(rt, 0.80f, 1f, 0.18f, Case01Palette.OutBack));
        }

        private void SpawnDarkPatternThreat()
        {
            if (activePopups.Count >= 3)
            {
                TriggerInfection("3 unblocked adware pop-ups overwhelmed HealthOS!", forceC2Lock: Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.CurrentWave >= 3);
                return;
            }

            int mode = archetypeCursor % 5;
            archetypeCursor++;

            if (mode == 4)
            {
                Case01AudioSynth.Instance?.PlayPopupSpawn();
                Case01DesktopOS.Instance?.ShowOSToast(
                    "DHIO IT: URGENT PATCH",
                    "Install dhio-sec-patch.biz/fix.exe immediately to prevent citations!",
                    true,
                    () => TriggerInfection("Clicked spoofed IT security toast (dhio-sec-patch.biz)!"));
                return;
            }

            if (mode == 3)
            {
                StartCoroutine(SpawnTelegraphedAmbushRoutine());
                return;
            }

            Vector2 pos = new Vector2(Random.Range(-460f, 460f), Random.Range(-140f, 160f));
            SpawnPopupCard(mode, pos);
        }

        private IEnumerator SpawnTelegraphedAmbushRoutine()
        {
            spawningAmbush = true;
            if (ambushTelegraphRect != null) ambushTelegraphRect.gameObject.SetActive(true);
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            yield return new WaitForSecondsRealtime(0.45f);
            if (ambushTelegraphRect != null) ambushTelegraphRect.gameObject.SetActive(false);
            spawningAmbush = false;

            if (Case01ShiftManager.Instance != null && Case01ShiftManager.Instance.IsShiftRunning && !Case01ShiftManager.Instance.IsInfected)
            {
                SpawnPopupCard(1, new Vector2(430f, -200f));
            }
        }

        private void SpawnPopupCard(int mode, Vector2 anchoredPos, string customHeader = null)
        {
            if (popupLayer == null) return;

            GameObject card = new GameObject($"DarkPopup_{archetypeCursor}");
            card.transform.SetParent(popupLayer, false);
            RectTransform rt = card.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(520f, 285f);
            rt.anchoredPosition = anchoredPos;

            bool darkScare = (mode == 0 || mode == 1);
            Image bg = card.AddComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
            bg.color = darkScare ? new Color(0.14f, 0.11f, 0.13f, 0.99f) : new Color(0.96f, 0.94f, 0.89f, 0.99f);
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = darkScare ? Case01Palette.MalwareRed : Case01Palette.WarningOchre;
            ol.effectDistance = new Vector2(3f, -3f);

            RectTransform tBar = MakePanel(card.transform, "TitleBar", darkScare ? Case01Palette.AlertCrimson : new Color(0.20f, 0.24f, 0.30f, 1f), false, false);
            tBar.anchorMin = new Vector2(0f, 1f); tBar.anchorMax = new Vector2(1f, 1f); tBar.pivot = new Vector2(0.5f, 1f);
            tBar.sizeDelta = new Vector2(0f, 42f); tBar.anchoredPosition = Vector2.zero;
            WindowDragHandle.Attach(tBar, rt);

            RectTransform urlBar = MakePanel(card.transform, "HoverUrlStrip", new Color(0.08f, 0.10f, 0.13f, 1f), false, false);
            urlBar.anchorMin = new Vector2(0f, 0f); urlBar.anchorMax = new Vector2(1f, 0f); urlBar.pivot = new Vector2(0.5f, 0f);
            urlBar.sizeDelta = new Vector2(0f, 32f); urlBar.anchoredPosition = Vector2.zero;
            Text hoverTxt = MakeText(urlBar, "HoverTxt", "Hover any button to inspect destination link...", 14, new Color(0.75f, 0.80f, 0.88f), TextAnchor.MiddleLeft, false);
            if (monoFont != null) hoverTxt.font = monoFont;
            SetFill(hoverTxt.GetComponent<RectTransform>(), 12f, 2f);

            Color bodyCol = darkScare ? Case01Palette.TextLight : Case01Palette.InkPrimary;

            if (mode == 0)
            {
                MakeText(tBar, "Title", customHeader ?? "SYSTEM AD  •  VITAPULSE TRACKER", 15, Color.white, TextAnchor.MiddleLeft, true)
                    .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 14f, 430f);

                Button realClose = MakeButton(tBar, "SafeHeaderClose", "×", new Color(0.24f, 0.27f, 0.32f, 0.9f), new Color(0.82f, 0.85f, 0.90f), 20, () =>
                {
                    DismissSafely(card, "Closed real header [×] — dodged fake ad [✕]!", 3);
                });
                AttachHover(realClose, hoverTxt, "healthos://window/close-safe", false);
                RectTransform rcRt = realClose.GetComponent<RectTransform>();
                rcRt.anchorMin = new Vector2(1f, 0.5f); rcRt.anchorMax = new Vector2(1f, 0.5f); rcRt.pivot = new Vector2(1f, 0.5f);
                rcRt.sizeDelta = new Vector2(34f, 28f); rcRt.anchoredPosition = new Vector2(-8f, 0f);

                Text head = MakeText(card.transform, "H", customHeader ?? "14 HEALTH TRACKING TROJANS FOUND!", 20, bodyCol, TextAnchor.MiddleCenter, true);
                PlaceRect(head.GetComponent<RectTransform>(), 0.05f, 0.48f, 0.82f, 0.80f);

                Button fakeX = MakeButton(card.transform, "FakeBodyX", "✕", Case01Palette.MalwareRed, Color.white, 24, () =>
                {
                    TriggerInfection("Clicked fake painted [✕] button (http://ad-hijack.biz/drop.exe)!");
                });
                AttachHover(fakeX, hoverTxt, "http://ad-hijack.biz/drop.exe", true);
                PlaceRect(fakeX.GetComponent<RectTransform>(), 0.85f, 0.66f, 0.96f, 0.82f);

                Button trapBtn = MakeButton(card.transform, "Trap", "SCAN & REPAIR PC NOW", Case01Palette.WarningOchre, Color.white, 18, () =>
                {
                    TriggerInfection("Clicked scareware 'Scan & Repair' link!");
                });
                AttachHover(trapBtn, hoverTxt, "http://vitaclean-drop.ru/exec.msi", true);
                PlaceRect(trapBtn.GetComponent<RectTransform>(), 0.14f, 0.18f, 0.86f, 0.42f);
            }
            else if (mode == 1)
            {
                MakeText(tBar, "Title", customHeader ?? "SECURITY POP-UP  •  EXTERNAL SCRIPT", 15, Color.white, TextAnchor.MiddleLeft, true)
                    .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 14f, 460f);

                Text head = MakeText(card.transform, "H", customHeader ?? "SECRET HEART CURE DOCTORS HIDE!\nClaim Free VitaPulse Patch Today", 20, bodyCol, TextAnchor.MiddleCenter, true);
                PlaceRect(head.GetComponent<RectTransform>(), 0.06f, 0.48f, 0.94f, 0.80f);

                Button fakeGreenBlock = MakeButton(card.transform, "FakeGreenBlock", "BLOCK & CLEAN VIRUS", Case01Palette.VerifiedPine, Color.white, 18, () =>
                {
                    TriggerInfection("Fell for fake green 'BLOCK & CLEAN' dark pattern (vitaclean-trojan.ru)!");
                });
                AttachHover(fakeGreenBlock, hoverTxt, "http://vitaclean-trojan.ru/dl.exe", true);
                PlaceRect(fakeGreenBlock.GetComponent<RectTransform>(), 0.06f, 0.18f, 0.64f, 0.42f);

                Button safeDismiss = MakeButton(card.transform, "SafeDismiss", "Dismiss", new Color(0.28f, 0.31f, 0.36f, 1f), Case01Palette.TextLight, 16, () =>
                {
                    DismissSafely(card, "Checked hover URL and used safe Dismiss (+3 Navigation DHLI)!", 3);
                });
                AttachHover(safeDismiss, hoverTxt, "healthos://dismiss-ad-safe", false);
                PlaceRect(safeDismiss.GetComponent<RectTransform>(), 0.68f, 0.18f, 0.94f, 0.42f);
            }
            else
            {
                MakeText(tBar, "Title", "SITE PRIVACY PREFERENCES", 15, Color.white, TextAnchor.MiddleLeft, true)
                    .GetComponent<RectTransform>().SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 14f, 440f);

                Text head = MakeText(card.transform, "H", "Allow 184 advertising partners to access your HealthOS session & device logs?", 19, bodyCol, TextAnchor.MiddleCenter, true);
                PlaceRect(head.GetComponent<RectTransform>(), 0.06f, 0.48f, 0.94f, 0.80f);

                Button acceptAll = MakeButton(card.transform, "AcceptAllTrap", "ACCEPT ALL & CONTINUE", Case01Palette.VerifiedPine, Color.white, 18, () =>
                {
                    TriggerInfection("Clicked 'ACCEPT ALL' tracker bundle (track-adnet.biz/inject)!");
                });
                AttachHover(acceptAll, hoverTxt, "https://track-adnet.biz/inject.js", true);
                PlaceRect(acceptAll.GetComponent<RectTransform>(), 0.06f, 0.18f, 0.62f, 0.42f);

                Button rejectAll = MakeButton(card.transform, "RejectSafe", "Reject Optional", new Color(0.76f, 0.74f, 0.70f, 1f), Case01Palette.InkPrimary, 15, () =>
                {
                    PersonalizationManager.Instance?.RecordCorrectAction(DhliDomain.Privacy, 1);
                    DismissSafely(card, "Rejected optional trackers (+4 DHLI)!", 3);
                });
                AttachHover(rejectAll, hoverTxt, "healthos://privacy/reject-optional", false);
                PlaceRect(rejectAll.GetComponent<RectTransform>(), 0.66f, 0.18f, 0.94f, 0.42f);
            }

            activePopups.Add(card);
            Case01AudioSynth.Instance?.PlayPopupSpawn();
            StartCoroutine(Case01Palette.ScalePop(rt, 0.74f, 1f, 0.20f, Case01Palette.OutBack));
        }

        private void AttachHover(Button btn, Text previewText, string url, bool isTrap)
        {
            HoverUrlHelper h = btn.gameObject.AddComponent<HoverUrlHelper>();
            h.Init(previewText, url, isTrap);
        }

        private void DismissSafely(GameObject card, string statusMsg, int navBonus)
        {
            if (card != null)
            {
                activePopups.Remove(card);
                Destroy(card);
            }
            SoundManager.Instance?.Play("ui_click", 0.5f);
            Case01ShiftManager.Instance?.RecordPopupBlocked();
            Case01WorkstationUI.Instance?.SetStatusLine(statusMsg, Case01Palette.VerifiedPine);
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        public void TriggerInfection(string cause, bool forceC2Lock = false)
        {
            ClearList(activePopups);
            spawnTimer = 0f;
            spawningAmbush = false;
            if (ambushTelegraphRect != null) ambushTelegraphRect.gameObject.SetActive(false);

            var sm = Case01ShiftManager.Instance;
            bool c2Lock = sm != null && !sm.IsTrainingMode && (forceC2Lock || (sm.CurrentWave >= 3 && sm.IsLanConnected));
            sm?.SetInfected(true, c2Lock);
            Case01AudioSynth.Instance?.PlayMalwareAlarm();
            if (c2Lock) Case01AudioSynth.Instance?.PlayC2Static();
            Case01BreachMinigame.Instance?.StartNewBreach(cause);
            Case01BreachMinigame.Instance?.AddThreatLog($"BREACH: {cause}");
            Case01DesktopOS.Instance?.ShakeDesktop(12f, 0.32f);

            if (crimsonEdgeVignette != null) crimsonEdgeVignette.gameObject.SetActive(true);
            ClearList(scarewareChaosWindows);
            breachBannerDefenderBtn = null;
            breachBannerText = null;
            SpawnTopBreachWarningBar(cause, c2Lock);

            Case01DesktopOS.Instance?.ShowOSToast(
                c2Lock ? "C2 NETWORK LOCK DETECTED!" : "SYSTEM BREACH DETECTED!",
                c2Lock ? "Unplug LAN at PC Tower [Esc], then purge in Defender!" : "Open HealthOS Defender to run HEX BREACH PROTOCOL!",
                false,
                () => Case01DesktopOS.Instance?.OpenApp("defender"));
            Case01DesktopOS.Instance?.RefreshSystemTrayAndBadges();
        }

        private void SpawnTopBreachWarningBar(string msg, bool c2Lock)
        {
            if (popupLayer == null) return;
            GameObject bar = new GameObject("TopBreachWarningBar");
            bar.transform.SetParent(popupLayer, false);
            RectTransform rt = bar.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(1060f, 44f);
            rt.anchoredPosition = new Vector2(0f, -6f);

            Image bg = bar.AddComponent<Image>();
            bg.sprite = roundedSprite; bg.type = Image.Type.Sliced;
            bg.color = new Color(0.20f, 0.05f, 0.07f, 0.96f);
            bg.raycastTarget = false;
            Outline ol = bar.AddComponent<Outline>();
            ol.effectColor = new Color(0.58f, 0.18f, 0.20f, 0.85f); ol.effectDistance = new Vector2(2f, -2f);

            string initTxt = c2Lock
                ? "<b>C2 NETWORK LOCK:</b>  Press [Esc] -> Click PC Tower -> UNPLUG ETHERNET CABLE!   •   <b>CLOCK 2×</b>"
                : $"<b>BREACH ACTIVE:</b>  {msg}   •   <b>CLOCK 2×</b>";
            breachBannerText = MakeText(bar.transform, "Txt", initTxt, 15, new Color(1f, 0.88f, 0.88f), TextAnchor.MiddleLeft, false);
            RectTransform tRt = breachBannerText.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f); tRt.anchorMax = new Vector2(0.77f, 1f);
            tRt.offsetMin = new Vector2(18f, 0f); tRt.offsetMax = new Vector2(-8f, 0f);

            Button openDef = MakeButton(bar.transform, "OpenDef", "OPEN DEFENDER", Case01Palette.MalwareRed, Color.white, 14, () =>
            {
                Case01DesktopOS.Instance?.OpenApp("defender");
            });
            RectTransform bRt = openDef.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(1f, 0.5f); bRt.anchorMax = new Vector2(1f, 0.5f); bRt.pivot = new Vector2(1f, 0.5f);
            bRt.sizeDelta = new Vector2(205f, 32f); bRt.anchoredPosition = new Vector2(-10f, 0f);
            breachBannerDefenderBtn = openDef;
            bool inDefender = Case01DesktopOS.Instance != null && Case01DesktopOS.Instance.ActiveAppId == "defender";
            openDef.gameObject.SetActive(!inDefender);

            scarewareChaosWindows.Add(bar);
            StartCoroutine(Case01Palette.ScalePop(rt, 0.92f, 1f, 0.16f, Case01Palette.OutBack));
        }

        private RectTransform MakePanel(Transform parent, string name, Color col, bool raycast, bool rounded)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.color = col; img.raycastTarget = raycast;
            if (rounded && roundedSprite != null) { img.sprite = roundedSprite; img.type = Image.Type.Sliced; }
            return rt;
        }

        private Text MakeText(Transform parent, string name, string content, int size, Color col, TextAnchor align, bool bold)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            Text t = go.AddComponent<Text>();
            t.font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = col; t.alignment = align; t.supportRichText = true; t.raycastTarget = false; t.text = content;
            return t;
        }

        private Button MakeButton(Transform parent, string name, string label, Color bgCol, Color txtCol, int size, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = MakePanel(parent, name, bgCol, true, true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<UIHoverFX>().Configure(1.025f);
            Text t = MakeText(rt, "Lbl", label, size, txtCol, TextAnchor.MiddleCenter, true);
            SetFill(t.GetComponent<RectTransform>(), 8f, 4f);
            return btn;
        }

        private void OnDestroy()
        {
            if (vignetteTex != null)
            {
                Destroy(vignetteTex);
                vignetteTex = null;
            }
        }

        private static Texture2D BuildSoftVignetteTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float inv = 1f / (size - 1);

            for (int y = 0; y < size; y++)
            {
                float ny = (y * inv) * 2f - 1f;
                float ay = Mathf.Abs(ny);
                for (int x = 0; x < size; x++)
                {
                    float nx = (x * inv) * 2f - 1f;
                    float ax = Mathf.Abs(nx);

                    float edgeDist = Mathf.Max(ax, ay);

                    // Subtle outer-edge fade ONLY (outer ~5% rim; center & Hex Breach matrix stay 100% comfortable)
                    float intensity = Mathf.SmoothStep(0.90f, 1.0f, edgeDist);
                    intensity = Mathf.Pow(intensity, 1.45f);

                    byte r = (byte)Mathf.RoundToInt(Mathf.Lerp(120f, 150f, intensity));
                    byte g = (byte)Mathf.RoundToInt(Mathf.Lerp(14f, 18f, intensity));
                    byte b = (byte)Mathf.RoundToInt(Mathf.Lerp(20f, 26f, intensity));
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(intensity * 0.36f) * 255f);
                    pixels[y * size + x] = new Color32(r, g, b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static void PlaceRect(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY); rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
