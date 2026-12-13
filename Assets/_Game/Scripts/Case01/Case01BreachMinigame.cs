using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// HealthOS Defender app + 3-Tier Escalating HEX BREACH PROTOCOL minigame.
    /// - Clean Dashboard: Live ETH0 Hardware Link status, 3-slot Installed Defender Module Rack, and Threat Logs.
    /// - Tier 1 (Wave 1): 4x4 matrix, 3-token target, 4-slot buffer, 26s timer.
    /// - Tier 2 (Wave 2): 5x5 matrix, 3-token target + 2-token Optional Bonus Cache, 5-slot buffer, 2 corrupted cells, 24s timer.
    /// - Tier 3 (Wave 3): C2 Network-Lock Gate (must unplug RJ-45 LAN at PC Tower first!), 5x5 matrix, 4-token target + 2-token Bonus Cache, 6-slot buffer, 3 corrupted cells, 22s timer.
    /// </summary>
    public class Case01BreachMinigame : MonoBehaviour
    {
        public static Case01BreachMinigame Instance { get; private set; }

        private static readonly string[] HexPool = { "1C", "55", "BD", "E9", "7A", "FF" };
        private const int MaxGrid = 5;

        private Font uiFont;
        private Font monoFont;
        private Sprite roundedSprite;

        // Clean Dashboard UI
        private GameObject cleanPanel;
        private Text cleanTelemetryText;
        private Text modAdShieldText;
        private Text modWhoisText;
        private Text modCertGuardText;
        private Image modAdShieldBg;
        private Image modWhoisBg;
        private Image modCertGuardBg;
        private Text cleanLogText;

        // Breach Protocol UI
        private GameObject breachPanel;
        private GameObject c2LockGateObj;
        private RectTransform breachShakeRect;
        private Text breachHeaderText;
        private Text breachTimerText;
        private Image breachTimerFill;
        private Text breachRailHintText;
        private Text breachTargetText;
        private GameObject breachBonusBoxObj;
        private Text breachBonusText;
        private Text breachBufferText;
        private Text breachFeedbackText;
        private GridLayoutGroup matrixGridLayout;
        private readonly Button[,] matrixBtns = new Button[MaxGrid, MaxGrid];
        private readonly Image[,] matrixBgs = new Image[MaxGrid, MaxGrid];
        private readonly Text[,] matrixTexts = new Text[MaxGrid, MaxGrid];

        // Matrix Runtime State
        private readonly string[,] matrix = new string[MaxGrid, MaxGrid];
        private readonly bool[,] cellUsed = new bool[MaxGrid, MaxGrid];
        private readonly bool[,] cellCorrupted = new bool[MaxGrid, MaxGrid];
        private readonly List<string> targetSequence = new List<string>();
        private readonly List<string> bonusSequence = new List<string>();
        private readonly List<string> bufferTokens = new List<string>();
        private readonly List<string> threatLogs = new List<string>
        {
            "[08:52] Agency Firewall v2.1 initialized (Upgrade frozen — Executive budget order #44).",
            "[08:58] Sandbox Browser mounted for VitaPulse external domain inspection."
        };

        private int activeGridSize = 4;
        private bool selectingRow = true;
        private int activeIndex = 0;
        private int bufferCapacity = 4;
        private float activeTimeLimit = 26f;
        private float breachTimer;
        private bool isMatrixReady;
        private string activeCause = "Malware payload detected in HealthOS memory.";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnHardwareStateChanged += RefreshView;
                Case01ShiftManager.Instance.OnShiftStateChanged += RefreshView;
            }
        }

        private void OnDestroy()
        {
            if (Case01ShiftManager.Instance != null)
            {
                Case01ShiftManager.Instance.OnHardwareStateChanged -= RefreshView;
                Case01ShiftManager.Instance.OnShiftStateChanged -= RefreshView;
            }
        }

        public void ResetForNewShift()
        {
            isMatrixReady = false;
            threatLogs.Clear();
            threatLogs.Add("[08:52] Agency Firewall v2.1 initialized (Upgrade frozen — Executive budget order #44).");
            threatLogs.Add("[08:58] Sandbox Browser mounted for VitaPulse external domain inspection.");
            RefreshView();
        }

        public void AddThreatLog(string msg)
        {
            string stamp = Case01ShiftManager.Instance != null ? Case01ShiftManager.Instance.ShiftClockFormatted : "09:00";
            threatLogs.Insert(0, $"[{stamp}] {msg}");
            if (threatLogs.Count > 8) threatLogs.RemoveAt(threatLogs.Count - 1);
            RefreshView();
        }

        public void BuildInto(Transform parent, Font ui, Font mono, Sprite rounded)
        {
            uiFont = ui;
            monoFont = mono;
            roundedSprite = rounded;

            BuildCleanDashboard(parent);
            BuildBreachProtocolPanel(parent);
            RefreshView();
        }

        public void StartNewBreach(string cause)
        {
            activeCause = string.IsNullOrEmpty(cause) ? "Unsigned trojan hooked HealthOS." : cause;
            GenerateSolvableMatrix();
            RefreshView();
        }

        private void Update()
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsInfected || breachPanel == null || !breachPanel.activeInHierarchy) return;
            if (!isMatrixReady) GenerateSolvableMatrix();

            // Pause breach trace countdown while C2 Network Lock Gate requires physical PC Tower step-out
            if (sm.IsC2NetworkLocked) return;

            breachTimer = Mathf.Max(0f, breachTimer - Time.unscaledDeltaTime);
            if (breachTimerFill != null)
            {
                float frac = Mathf.Clamp01(breachTimer / Mathf.Max(1f, activeTimeLimit));
                breachTimerFill.rectTransform.anchorMax = new Vector2(frac, 1f);
                breachTimerFill.color = frac > 0.4f ? Case01Palette.FocusCyan : Case01Palette.MalwareRed;
            }
            if (breachTimerText != null)
            {
                breachTimerText.text = $"BREACH TRACE: {breachTimer:0.0}s";
            }

            if (breachTimer <= 0f)
            {
                HandleBreachAttemptFailed("TRACE TIMED OUT! (+6s shift penalty — regenerating hex matrix)");
            }
        }

        public void RefreshView()
        {
            if (cleanPanel == null || breachPanel == null) return;
            var sm = Case01ShiftManager.Instance;
            bool infected = sm != null && sm.IsInfected;

            cleanPanel.SetActive(!infected);
            breachPanel.SetActive(infected);

            if (!infected)
            {
                isMatrixReady = false;
                if (cleanTelemetryText != null)
                {
                    int blocked = sm != null ? sm.MalwareBlockedCount : 0;
                    int purged = sm != null ? sm.MalwarePurgedCount : 0;
                    bool lanOn = sm == null || sm.IsLanConnected;
                    string lanStr = lanOn ? "<color=#34D399><b>ONLINE (ETH0)</b></color>" : "<color=#FBBF24><b>AIR-GAPPED (OFFLINE)</b></color>";
                    cleanTelemetryText.text =
                        "<size=19><b>No current threats</b></size>   <color=#34D399><b>● PROTECTED</b></color>\n" +
                        $"<b>Network Link:</b> {lanStr}   •   <b>Blocked:</b> {blocked}   •   <b>Purged:</b> {purged}\n" +
                        "<color=#94A3B8><i>IT sends the Ticket and Code for each update to DHIO Mail. Check them before installing.</i></color>";
                }
                RefreshModuleCard(modAdShieldBg, modAdShieldText, "Ad-Shield Filter v2.4", "35% slower pop-ups + hover trap alerts", sm != null && sm.HasAdShieldModule, "#IT-409");
                RefreshModuleCard(modWhoisBg, modWhoisText, "WHOIS Auto-Lens v1.2", "Displays live Domain Age in Browser URL bar", sm != null && sm.HasWhoisLensModule, "#IT-512");
                RefreshModuleCard(modCertGuardBg, modCertGuardText, "CertGuard SSL v3.0", "Flashes Browser Padlock on invalid TLS certs", sm != null && sm.HasCertGuardModule, "#IT-601");

                if (cleanLogText != null) cleanLogText.text = string.Join("\n", threatLogs);
            }
            else
            {
                if (!isMatrixReady) GenerateSolvableMatrix();
                if (c2LockGateObj != null) c2LockGateObj.SetActive(sm != null && sm.IsC2NetworkLocked);
                RefreshMatrixVisuals();
            }
        }

        private static void RefreshModuleCard(Image bg, Text txt, string title, string desc, bool installed, string ticket)
        {
            if (bg == null || txt == null) return;
            bg.color = installed ? new Color(0.08f, 0.22f, 0.18f, 1f) : new Color(0.13f, 0.16f, 0.22f, 1f);
            Transform bar = bg.transform.Find("AccentBar");
            if (bar != null)
            {
                Image barImg = bar.GetComponent<Image>();
                if (barImg != null) barImg.color = installed ? new Color(0.18f, 0.78f, 0.54f, 1f) : new Color(0.92f, 0.68f, 0.20f, 1f);
            }
            string badge = installed ? "<color=#6EE7B7><b>✓ ACTIVE</b></color>" : $"<color=#FCD34D>▪ PENDING {ticket}</color>";
            txt.text = $"<size=16><b>{title}</b></size>\n{badge}\n<color=#CBD5E1>{desc}</color>";
        }

        private void GenerateSolvableMatrix()
        {
            var sm = Case01ShiftManager.Instance;
            int tier = sm != null ? Mathf.Clamp(sm.ActiveBreachTier, 1, 3) : 1;

            activeGridSize = tier == 1 ? 4 : 5;
            int targetLen = tier == 3 ? 4 : 3;
            bool hasBonus = tier >= 2;
            bufferCapacity = tier == 1 ? 4 : (tier == 2 ? 5 : 6);
            activeTimeLimit = (tier == 1 ? 26f : (tier == 2 ? 24f : 22f))
                + (sm != null && sm.HasBreachCheatCard ? 4f : 0f)
                + (sm != null && sm.IsHydrationActive ? 4f : 0f);
            if (sm != null && sm.IsTrainingMode) activeTimeLimit = 120f; // Day 0 practice: no time pressure
            int corruptCount = tier == 1 ? 0 : (tier == 2 ? 2 : 3);

            targetSequence.Clear();
            bonusSequence.Clear();
            bufferTokens.Clear();

            for (int r = 0; r < MaxGrid; r++)
            {
                for (int c = 0; c < MaxGrid; c++)
                {
                    cellUsed[r, c] = false;
                    cellCorrupted[r, c] = false;
                    matrix[r, c] = HexPool[UnityEngine.Random.Range(0, HexPool.Length)];
                }
            }

            // Pick distinct columns and rows so both Fast Path (p0->p1->p2[->p3]) AND Bonus Path (b0->b1->b2->p1->p2[->p3]) are 100% solvable!
            int c0 = UnityEngine.Random.Range(0, activeGridSize);
            int c2 = (c0 + UnityEngine.Random.Range(1, activeGridSize)) % activeGridSize;
            int r1 = UnityEngine.Random.Range(1, activeGridSize);

            var protectedCells = new HashSet<Vector2Int>();
            var mainPath = new List<Vector2Int>
            {
                new Vector2Int(0, c0),
                new Vector2Int(r1, c0),
                new Vector2Int(r1, c2)
            };
            if (targetLen >= 4)
            {
                var r3Candidates = new List<int>();
                for (int r = 1; r < activeGridSize; r++)
                {
                    if (r != r1) r3Candidates.Add(r);
                }
                int r3 = r3Candidates[UnityEngine.Random.Range(0, r3Candidates.Count)];
                mainPath.Add(new Vector2Int(r3, c2));
            }

            foreach (Vector2Int p in mainPath)
            {
                protectedCells.Add(p);
                string tok = HexPool[UnityEngine.Random.Range(0, HexPool.Length)];
                matrix[p.x, p.y] = tok;
                targetSequence.Add(tok);
            }

            if (hasBonus)
            {
                // Pick b0 on Row 1 (col cb != c0), b1 on Col cb (row rb != 0 && rb != r1), and b2 at (rb, c0) carrying targetSequence[0]!
                int cb = (c0 + 1) % activeGridSize;
                if (cb == c2 && activeGridSize >= 3) cb = (c0 + 2) % activeGridSize;
                int rb = 1;
                for (int r = 1; r < activeGridSize; r++)
                {
                    if (r != r1 && !protectedCells.Contains(new Vector2Int(r, c0))) { rb = r; break; }
                }

                Vector2Int b0 = new Vector2Int(0, cb);
                Vector2Int b1 = new Vector2Int(rb, cb);
                Vector2Int b2 = new Vector2Int(rb, c0);
                protectedCells.Add(b0);
                protectedCells.Add(b1);
                protectedCells.Add(b2);

                string tokB0 = HexPool[(Array.IndexOf(HexPool, targetSequence[0]) + 1) % HexPool.Length];
                string tokB1 = HexPool[UnityEngine.Random.Range(0, HexPool.Length)];
                matrix[b0.x, b0.y] = tokB0;
                matrix[b1.x, b1.y] = tokB1;
                matrix[b2.x, b2.y] = targetSequence[0];
                bonusSequence.Add(tokB0);
                bonusSequence.Add(tokB1);
            }

            // Place corrupted locked nodes ONLY on non-protected coordinates
            var nonProtected = new List<Vector2Int>();
            for (int r = 0; r < activeGridSize; r++)
            for (int c = 0; c < activeGridSize; c++)
            {
                Vector2Int cell = new Vector2Int(r, c);
                if (!protectedCells.Contains(cell)) nonProtected.Add(cell);
            }
            for (int i = 0; i < corruptCount && nonProtected.Count > 0; i++)
            {
                int pick = UnityEngine.Random.Range(0, nonProtected.Count);
                Vector2Int cc = nonProtected[pick];
                nonProtected.RemoveAt(pick);
                cellCorrupted[cc.x, cc.y] = true;
            }

            selectingRow = true;
            activeIndex = 0;
            breachTimer = activeTimeLimit;
            isMatrixReady = true;

            if (breachHeaderText != null)
            {
                breachHeaderText.text = $"HEX BREACH PROTOCOL  [TIER {tier}  •  {activeGridSize}×{activeGridSize}]  —  CLOCK 2×!";
            }
            if (breachFeedbackText != null)
            {
                breachFeedbackText.color = Case01Palette.HighlightGold;
                breachFeedbackText.text = $"{activeCause}  Upload TARGET DAEMON into Buffer before trace hits 0s!";
            }
        }

        private void OnMatrixCellClicked(int r, int c)
        {
            var sm = Case01ShiftManager.Instance;
            if (sm == null || !sm.IsInfected || sm.IsC2NetworkLocked) return;
            if (cellUsed[r, c] || cellCorrupted[r, c]) return;

            bool inActiveRail = selectingRow ? (r == activeIndex) : (c == activeIndex);
            if (!inActiveRail)
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                if (breachShakeRect != null) StartCoroutine(Case01Palette.ShakeRect(breachShakeRect, 6f, 0.16f));
                breachFeedbackText.color = new Color(1f, 0.58f, 0.54f);
                breachFeedbackText.text = selectingRow
                    ? $"Locked to ROW {activeIndex + 1}! Pick a glowing cyan cell in that row."
                    : $"Locked to COLUMN {activeIndex + 1}! Pick a glowing cyan cell in that column.";
                return;
            }

            cellUsed[r, c] = true;
            bufferTokens.Add(matrix[r, c]);
            Case01AudioSynth.Instance?.PlayPopupSpawn();

            if (IsSequenceInBuffer(targetSequence))
            {
                bool gotBonus = bonusSequence.Count > 0 && IsSequenceInBuffer(bonusSequence);
                Case01AudioSynth.Instance?.PlayFirewallPurge();
                isMatrixReady = false;
                bool rewarded = sm.RecordFirewallPurged(gotBonus);
                float refunded = gotBonus ? sm.RecoverClockSeconds(10f) : 0f;
                Case01ThreatController.Instance?.ClearInfectionChaos();
                string dhliNote = rewarded ? (gotBonus ? " (+4 Nav, +4 Privacy DHLI)" : " (+4 Nav DHLI)") : "";
                string bonusMsg = gotBonus
                    ? (refunded > 0.5f ? $" + BONUS CACHE (-{Mathf.RoundToInt(refunded)}s breach time refunded){dhliNote}!" : $" + BONUS CACHE{dhliNote}!")
                    : dhliNote;
                AddThreatLog($"HEX BREACH PROTOCOL succeeded — daemon purged{bonusMsg}");
                Case01DesktopApps.Instance?.AppendCaseNote($"BREACH PURGED: Neutralized malware daemon{bonusMsg}");
                Case01DesktopOS.Instance?.ShowOSToast("FIREWALL RESTORED", $"Breach daemon purged!{bonusMsg}", false, null);
                RefreshView();
                return;
            }

            if (bufferTokens.Count >= bufferCapacity)
            {
                HandleBreachAttemptFailed("BUFFER OVERFLOW! (+6s shift penalty — regenerating hex matrix)");
                return;
            }

            selectingRow = !selectingRow;
            activeIndex = selectingRow ? r : c;

            // Guard against corrupted-node rail deadlock so player is never stuck waiting for timeout!
            if (!HasAnyValidMoveOnActiveRail())
            {
                SoundManager.Instance?.Play("wrong_buzz", 0.5f);
                GenerateSolvableMatrix();
                if (breachFeedbackText != null)
                {
                    breachFeedbackText.color = Case01Palette.HighlightGold;
                    breachFeedbackText.text = "ACTIVE RAIL DEADLOCKED BY CORRUPTED NODES — Fresh hex matrix generated!";
                }
            }

            RefreshMatrixVisuals();
        }

        private bool HasAnyValidMoveOnActiveRail()
        {
            for (int i = 0; i < activeGridSize; i++)
            {
                int rr = selectingRow ? activeIndex : i;
                int cc = selectingRow ? i : activeIndex;
                if (!cellUsed[rr, cc] && !cellCorrupted[rr, cc]) return true;
            }
            return false;
        }

        private bool IsSequenceInBuffer(List<string> seq)
        {
            if (seq == null || seq.Count == 0 || bufferTokens.Count < seq.Count) return false;
            for (int start = 0; start <= bufferTokens.Count - seq.Count; start++)
            {
                bool all = true;
                for (int k = 0; k < seq.Count; k++)
                {
                    if (bufferTokens[start + k] != seq[k]) { all = false; break; }
                }
                if (all) return true;
            }
            return false;
        }

        private void HandleBreachAttemptFailed(string msg)
        {
            Case01AudioSynth.Instance?.PlayMalwareAlarm();
            Case01ShiftManager.Instance?.AddClockPenaltySeconds(6f);
            PersonalizationManager.Instance?.RecordMistake(DhliDomain.Navigation, 4);
            if (breachShakeRect != null) StartCoroutine(Case01Palette.ShakeRect(breachShakeRect, 12f, 0.28f));
            GenerateSolvableMatrix();
            if (breachFeedbackText != null)
            {
                breachFeedbackText.color = new Color(1f, 0.45f, 0.45f);
                breachFeedbackText.text = msg;
            }
            RefreshMatrixVisuals();
        }

        private void RefreshMatrixVisuals()
        {
            if (matrixGridLayout != null)
            {
                matrixGridLayout.constraintCount = activeGridSize;
                matrixGridLayout.cellSize = activeGridSize == 4 ? new Vector2(114f, 108f) : new Vector2(92f, 88f);
                matrixGridLayout.spacing = activeGridSize == 4 ? new Vector2(14f, 14f) : new Vector2(10f, 10f);
            }

            if (breachTargetText != null)
            {
                breachTargetText.text = "<b>TARGET DAEMON:</b>   " + string.Join("  →  ", targetSequence);
            }
            if (breachBonusBoxObj != null && breachBonusText != null)
            {
                bool showBonus = bonusSequence.Count > 0;
                breachBonusBoxObj.SetActive(showBonus);
                if (showBonus)
                {
                    breachBonusText.text = $"<b>BONUS CACHE (Refunds Breach Clock):</b>  {string.Join(" → ", bonusSequence)}  <i>(prepend before {targetSequence[0]})</i>";
                }
            }

            if (breachBufferText != null)
            {
                var slots = new List<string>();
                for (int i = 0; i < bufferCapacity; i++)
                {
                    slots.Add(i < bufferTokens.Count ? $"<color=#67E8F9><b>[{bufferTokens[i]}]</b></color>" : "<color=#5A6270>[ -- ]</color>");
                }
                breachBufferText.text = $"<b>BUFFER ({bufferTokens.Count}/{bufferCapacity}):</b>  " + string.Join(" ", slots);
            }

            if (breachRailHintText != null)
            {
                breachRailHintText.text = selectingRow
                    ? $"▶ ACTIVE RAIL: <b>ROW {activeIndex + 1}</b>  (Next pick switches to its COLUMN)"
                    : $"▼ ACTIVE RAIL: <b>COLUMN {activeIndex + 1}</b>  (Next pick switches to its ROW)";
            }

            for (int r = 0; r < MaxGrid; r++)
            {
                for (int c = 0; c < MaxGrid; c++)
                {
                    bool inBounds = r < activeGridSize && c < activeGridSize;
                    if (matrixBtns[r, c] != null) matrixBtns[r, c].gameObject.SetActive(inBounds);
                    if (!inBounds) continue;

                    bool used = cellUsed[r, c];
                    bool corrupt = cellCorrupted[r, c];
                    bool active = !used && !corrupt && (selectingRow ? r == activeIndex : c == activeIndex);

                    if (matrixBtns[r, c] != null) matrixBtns[r, c].interactable = !used && !corrupt;
                    if (matrixTexts[r, c] != null)
                    {
                        matrixTexts[r, c].fontSize = activeGridSize == 4 ? 28 : 24;
                        matrixTexts[r, c].text = corrupt ? "██" : (used ? "--" : matrix[r, c]);
                        matrixTexts[r, c].color = corrupt
                            ? new Color(0.95f, 0.30f, 0.30f)
                            : (used ? new Color(0.42f, 0.45f, 0.50f) : (active ? Color.white : new Color(0.70f, 0.75f, 0.82f)));
                    }
                    if (matrixBgs[r, c] != null)
                    {
                        matrixBgs[r, c].color = corrupt
                            ? new Color(0.24f, 0.06f, 0.08f, 1f)
                            : (used ? new Color(0.10f, 0.12f, 0.16f, 1f)
                                    : (active ? new Color(0.14f, 0.46f, 0.62f, 1f) : new Color(0.16f, 0.20f, 0.26f, 1f)));
                    }
                }
            }
        }

        private void BuildCleanDashboard(Transform parent)
        {
            // Windows 11 Security-inspired two-pane shell: Left Nav Rail | Main Security Dashboard
            RectTransform root = MakePanel(parent, "DefenderClean", new Color(0.09f, 0.11f, 0.15f, 1f), false, true);
            SetFill(root, 0f, 0f);
            HorizontalLayoutGroup rootLay = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            rootLay.padding = new RectOffset(0, 0, 0, 0); rootLay.spacing = 0;
            rootLay.childControlWidth = true; rootLay.childForceExpandWidth = false;
            rootLay.childControlHeight = true; rootLay.childForceExpandHeight = true;

            // Left Windows Security Navigation Rail
            RectTransform navRail = MakePanel(root, "SecurityNavRail", new Color(0.06f, 0.08f, 0.12f, 1f), false, false);
            LayoutElement navLe = navRail.gameObject.AddComponent<LayoutElement>();
            navLe.minWidth = 236f; navLe.preferredWidth = 236f; navLe.flexibleWidth = 0f;
            VerticalLayoutGroup navLay = navRail.gameObject.AddComponent<VerticalLayoutGroup>();
            navLay.padding = new RectOffset(16, 16, 20, 20); navLay.spacing = 8;
            navLay.childControlWidth = true; navLay.childForceExpandWidth = true;
            navLay.childControlHeight = false; navLay.childForceExpandHeight = false;

            Text navBrand = MakeText(navRail, "NavBrand", "<color=#38BDF8><b>◈  HEALTHOS SECURITY</b></color>\n<size=11><color=#64748B>MDHA Endpoint Protection</color></size>", 14, Color.white, TextAnchor.MiddleLeft, false);
            navBrand.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 46f);

            AddSecurityNavItem(navRail, "●  Security at a glance", true);
            AddSecurityNavItem(navRail, "✓  Virus & threat protection", false);
            AddSecurityNavItem(navRail, "✓  ETH0 Firewall & network", false);
            AddSecurityNavItem(navRail, "▪  IT Module Rack (3)", false);
            AddSecurityNavItem(navRail, "▪  Live Telemetry Log", false);

            // Right Main Security Content
            RectTransform p = MakePanel(root, "SecurityMain", new Color(0.09f, 0.11f, 0.15f, 1f), false, false);
            LayoutElement pLe = p.gameObject.AddComponent<LayoutElement>();
            pLe.flexibleWidth = 1f; pLe.minWidth = 0f; pLe.preferredWidth = 0f;
            VerticalLayoutGroup vLay = p.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(28, 28, 22, 20); vLay.spacing = 14;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            Text hdr = MakeText(p, "Hdr", "Virus & threat protection", 22, Color.white, TextAnchor.MiddleLeft, true);
            LayoutElement hdrLe = hdr.gameObject.AddComponent<LayoutElement>();
            hdrLe.preferredHeight = 32f; hdrLe.minHeight = 28f; hdrLe.flexibleHeight = 0f;

            // Hero Status Card (Windows Security Shield + Telemetry + Quick Scan button)
            RectTransform statusCard = MakePanel(p, "StatusCard", new Color(0.12f, 0.15f, 0.21f, 1f), false, true);
            LayoutElement scLe = statusCard.gameObject.AddComponent<LayoutElement>();
            scLe.preferredHeight = 104f; scLe.minHeight = 96f; scLe.flexibleHeight = 0f;
            Outline ol = statusCard.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.18f, 0.72f, 0.50f, 0.45f); ol.effectDistance = new Vector2(1.5f, -1.5f);
            HorizontalLayoutGroup scLay = statusCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            scLay.padding = new RectOffset(18, 18, 14, 14); scLay.spacing = 16;
            scLay.childControlWidth = true; scLay.childForceExpandWidth = false;
            scLay.childControlHeight = true; scLay.childForceExpandHeight = true;
            scLay.childAlignment = TextAnchor.MiddleLeft;

            RectTransform shieldBadge = MakePanel(statusCard, "ShieldBadge", new Color(0.09f, 0.48f, 0.34f, 1f), false, true);
            LayoutElement sbLe = shieldBadge.gameObject.AddComponent<LayoutElement>();
            sbLe.minWidth = 64f; sbLe.preferredWidth = 64f; sbLe.flexibleWidth = 0f;
            Text shieldGlyph = MakeText(shieldBadge, "Glyph", "✓", 32, Color.white, TextAnchor.MiddleCenter, true);
            SetFill(shieldGlyph.GetComponent<RectTransform>(), 0f, 0f);

            cleanTelemetryText = MakeText(statusCard, "TelTxt", "", 14, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            LayoutElement telLe = cleanTelemetryText.gameObject.AddComponent<LayoutElement>();
            telLe.flexibleWidth = 1f; telLe.minWidth = 0f; telLe.preferredWidth = 0f;

            Button scanBtn = MakeButton(statusCard, "QuickScanBtn", "Quick scan", new Color(0.00f, 0.40f, 0.75f, 1f), Color.white, 15, () =>
            {
                Case01AudioSynth.Instance?.PlayDiscrepancyMatch();
                AddThreatLog("Manual quick scan completed: 0 active daemons in memory.");
            });
            LayoutElement scanLe = scanBtn.gameObject.AddComponent<LayoutElement>();
            scanLe.minWidth = 152f; scanLe.preferredWidth = 152f; scanLe.flexibleWidth = 0f;

            Text modHdr = MakeText(p, "ModHdr", "INSTALLED DEFENDER MODULES  (CHECKED AGAINST IT MAIL)", 12,new Color(0.60f, 0.68f, 0.78f), TextAnchor.MiddleLeft, true);
            LayoutElement mhLe = modHdr.gameObject.AddComponent<LayoutElement>();
            mhLe.preferredHeight = 20f; mhLe.minHeight = 18f; mhLe.flexibleHeight = 0f;

            // 3-Module Rack
            GameObject modRow = new GameObject("ModuleRack");
            modRow.transform.SetParent(p, false);
            modRow.AddComponent<RectTransform>();
            LayoutElement mrLe = modRow.AddComponent<LayoutElement>();
            mrLe.preferredHeight = 132f; mrLe.minHeight = 116f; mrLe.flexibleHeight = 0f;
            HorizontalLayoutGroup mLay = modRow.AddComponent<HorizontalLayoutGroup>();
            mLay.spacing = 14; mLay.childControlWidth = true; mLay.childForceExpandWidth = true; mLay.childControlHeight = true; mLay.childForceExpandHeight = true;

            BuildModuleCard(modRow.transform, "AdShield", out modAdShieldBg, out modAdShieldText);
            BuildModuleCard(modRow.transform, "WhoisLens", out modWhoisBg, out modWhoisText);
            BuildModuleCard(modRow.transform, "CertGuard", out modCertGuardBg, out modCertGuardText);

            Text logHdr = MakeText(p, "LogHdr", "REAL-TIME SECURITY TELEMETRY & PROTECTION HISTORY", 12, new Color(0.60f, 0.68f, 0.78f), TextAnchor.MiddleLeft, true);
            LayoutElement lhLe = logHdr.gameObject.AddComponent<LayoutElement>();
            lhLe.preferredHeight = 20f; lhLe.minHeight = 18f; lhLe.flexibleHeight = 0f;

            RectTransform logBox = MakePanel(p, "LogBox", new Color(0.05f, 0.07f, 0.11f, 1f), false, true);
            LayoutElement lbLe = logBox.gameObject.AddComponent<LayoutElement>();
            lbLe.flexibleHeight = 1f; lbLe.minHeight = 140f; lbLe.preferredHeight = 0f;
            Outline lOl = logBox.gameObject.AddComponent<Outline>();
            lOl.effectColor = Case01Palette.GlassBorder; lOl.effectDistance = new Vector2(1.5f, -1.5f);
            cleanLogText = MakeText(logBox, "LogTxt", "", 14, new Color(0.76f, 0.92f, 0.86f), TextAnchor.UpperLeft, false);
            if (monoFont != null) cleanLogText.font = monoFont;
            SetFill(cleanLogText.GetComponent<RectTransform>(), 18f, 14f);

            cleanPanel = root.gameObject;
        }

        private void AddSecurityNavItem(Transform parent, string label, bool active)
        {
            RectTransform item = MakePanel(parent, "NavItem", active ? new Color(0.14f, 0.22f, 0.34f, 1f) : new Color(0f, 0f, 0f, 0f), false, true);
            item.sizeDelta = new Vector2(0f, 36f);
            if (active)
            {
                RectTransform pip = MakePanel(item, "Pip", new Color(0.22f, 0.74f, 0.97f, 1f), false, false);
                pip.anchorMin = new Vector2(0f, 0.2f); pip.anchorMax = new Vector2(0f, 0.8f);
                pip.offsetMin = new Vector2(2f, 0f); pip.offsetMax = new Vector2(5f, 0f);
            }
            Text t = MakeText(item, "Lbl", label, 13, active ? Color.white : new Color(0.68f, 0.74f, 0.82f), TextAnchor.MiddleLeft, active);
            SetFill(t.GetComponent<RectTransform>(), 14f, 2f);
        }

        private void BuildModuleCard(Transform parent, string name, out Image bg, out Text txt)
        {
            RectTransform rt = MakePanel(parent, "Mod_" + name, new Color(0.13f, 0.16f, 0.22f, 1f), false, true);
            Outline ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = Case01Palette.GlassBorder; ol.effectDistance = new Vector2(1.5f, -1.5f);
            bg = rt.GetComponent<Image>();

            RectTransform bar = MakePanel(rt, "AccentBar", new Color(0.92f, 0.68f, 0.20f, 1f), false, false);
            bar.anchorMin = new Vector2(0f, 1f); bar.anchorMax = new Vector2(1f, 1f);
            bar.offsetMin = new Vector2(0f, -4f); bar.offsetMax = Vector2.zero;

            txt = MakeText(rt, "Txt", "", 14, Case01Palette.TextLight, TextAnchor.MiddleLeft, false);
            SetFill(txt.GetComponent<RectTransform>(), 16f, 12f);
        }

        private void BuildBreachProtocolPanel(Transform parent)
        {
            RectTransform p = MakePanel(parent, "DefenderBreachProtocol", new Color(0.06f, 0.08f, 0.12f, 1f), true, true);
            SetFill(p, 0f, 0f);
            breachShakeRect = p;
            Outline pOl = p.gameObject.AddComponent<Outline>();
            pOl.effectColor = new Color(0.55f, 0.16f, 0.18f, 0.45f); pOl.effectDistance = new Vector2(2f, -2f);

            VerticalLayoutGroup vLay = p.gameObject.AddComponent<VerticalLayoutGroup>();
            vLay.padding = new RectOffset(32, 32, 20, 20); vLay.spacing = 10;
            vLay.childControlWidth = true; vLay.childForceExpandWidth = true;
            vLay.childControlHeight = true; vLay.childForceExpandHeight = false;

            GameObject topRow = new GameObject("BreachTop");
            topRow.transform.SetParent(p, false);
            topRow.AddComponent<RectTransform>();
            LayoutElement trLe = topRow.AddComponent<LayoutElement>();
            trLe.preferredHeight = 42f; trLe.minHeight = 36f; trLe.flexibleHeight = 0f;
            HorizontalLayoutGroup tLay = topRow.AddComponent<HorizontalLayoutGroup>();
            tLay.spacing = 16; tLay.childControlWidth = true; tLay.childForceExpandWidth = false; tLay.childControlHeight = true; tLay.childForceExpandHeight = true;

            breachHeaderText = MakeText(topRow.transform, "BHdr", "HEX BREACH PROTOCOL — CLOCK 2×!", Case01Palette.FontHeading, new Color(1f, 0.44f, 0.44f), TextAnchor.MiddleLeft, true);
            if (monoFont != null) breachHeaderText.font = monoFont;
            LayoutElement bhLe = breachHeaderText.gameObject.AddComponent<LayoutElement>();
            bhLe.minWidth = 0f; bhLe.preferredWidth = 0f; bhLe.flexibleWidth = 1f;

            breachTimerText = MakeText(topRow.transform, "BTimer", "BREACH TRACE: 25.0s", Case01Palette.FontField, Case01Palette.HighlightGold, TextAnchor.MiddleRight, true);
            if (monoFont != null) breachTimerText.font = monoFont;
            LayoutElement btLe = breachTimerText.gameObject.AddComponent<LayoutElement>();
            btLe.minWidth = 280f; btLe.preferredWidth = 280f; btLe.flexibleWidth = 0f;

            RectTransform barBg = MakePanel(p, "TimerBg", new Color(0.16f, 0.18f, 0.23f, 1f), false, true);
            LayoutElement barLe = barBg.gameObject.AddComponent<LayoutElement>();
            barLe.preferredHeight = 12f; barLe.minHeight = 10f; barLe.flexibleHeight = 0f;
            RectTransform barFill = MakePanel(barBg, "TimerFill", Case01Palette.FocusCyan, false, true);
            barFill.anchorMin = Vector2.zero; barFill.anchorMax = Vector2.one;
            barFill.offsetMin = Vector2.zero; barFill.offsetMax = Vector2.zero;
            breachTimerFill = barFill.GetComponent<Image>();

            breachFeedbackText = MakeText(p, "Feedback", "", Case01Palette.FontBody, Case01Palette.HighlightGold, TextAnchor.MiddleLeft, false);
            LayoutElement fbLe = breachFeedbackText.gameObject.AddComponent<LayoutElement>();
            fbLe.preferredHeight = 30f; fbLe.minHeight = 26f; fbLe.flexibleHeight = 0f;

            // Split Area: Left 5x5 Matrix | Right Target, Bonus & Buffer
            GameObject split = new GameObject("BreachSplit");
            split.transform.SetParent(p, false);
            split.AddComponent<RectTransform>();
            LayoutElement spLe = split.AddComponent<LayoutElement>();
            spLe.flexibleHeight = 1f; spLe.minHeight = 460f; spLe.preferredHeight = 0f;
            HorizontalLayoutGroup sLay = split.AddComponent<HorizontalLayoutGroup>();
            sLay.spacing = 24; sLay.childControlWidth = true; sLay.childForceExpandWidth = false; sLay.childControlHeight = true; sLay.childForceExpandHeight = true;

            RectTransform matBox = MakePanel(split.transform, "MatrixBox", new Color(0.09f, 0.12f, 0.17f, 1f), false, true);
            LayoutElement matLe = matBox.gameObject.AddComponent<LayoutElement>();
            matLe.minWidth = 560f; matLe.preferredWidth = 560f; matLe.flexibleWidth = 0f;
            Outline mOl = matBox.gameObject.AddComponent<Outline>();
            mOl.effectColor = Case01Palette.FocusCyan; mOl.effectDistance = new Vector2(1.5f, -1.5f);

            matrixGridLayout = matBox.gameObject.AddComponent<GridLayoutGroup>();
            matrixGridLayout.padding = new RectOffset(28, 28, 28, 28);
            matrixGridLayout.cellSize = new Vector2(92f, 88f);
            matrixGridLayout.spacing = new Vector2(10f, 10f);
            matrixGridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            matrixGridLayout.constraintCount = 5;

            for (int r = 0; r < MaxGrid; r++)
            {
                for (int c = 0; c < MaxGrid; c++)
                {
                    int rr = r, cc = c;
                    Button btn = MakeButton(matBox, $"Hex_{r}_{c}", "1C", new Color(0.16f, 0.20f, 0.26f, 1f), Color.white, 24, () =>
                    {
                        OnMatrixCellClicked(rr, cc);
                    });
                    Text txt = btn.GetComponentInChildren<Text>();
                    if (monoFont != null) txt.font = monoFont;
                    matrixBtns[r, c] = btn;
                    matrixBgs[r, c] = btn.GetComponent<Image>();
                    matrixTexts[r, c] = txt;
                }
            }

            RectTransform rightInfo = MakePanel(split.transform, "BreachRules", Case01Palette.GlassElevated, false, true);
            LayoutElement riLe = rightInfo.gameObject.AddComponent<LayoutElement>();
            riLe.minWidth = 0f; riLe.preferredWidth = 0f; riLe.flexibleWidth = 1f;
            VerticalLayoutGroup rLay = rightInfo.gameObject.AddComponent<VerticalLayoutGroup>();
            rLay.padding = new RectOffset(24, 24, 22, 22); rLay.spacing = 16;
            rLay.childControlWidth = true; rLay.childForceExpandWidth = false;
            rLay.childControlHeight = false; rLay.childForceExpandHeight = false;

            breachRailHintText = MakeText(rightInfo, "RailHint", "", Case01Palette.FontField, Case01Palette.FocusCyan, TextAnchor.MiddleLeft, true);
            if (monoFont != null) breachRailHintText.font = monoFont;
            breachRailHintText.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 40f);
            breachRailHintText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            RectTransform targBox = MakePanel(rightInfo, "TargetBox", new Color(0.10f, 0.14f, 0.20f, 1f), false, true);
            targBox.sizeDelta = new Vector2(0f, 80f);
            targBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            breachTargetText = MakeText(targBox, "TargetTxt", "", 24, Case01Palette.HighlightGold, TextAnchor.MiddleLeft, true);
            if (monoFont != null) breachTargetText.font = monoFont;
            SetFill(breachTargetText.GetComponent<RectTransform>(), 18f, 6f);

            RectTransform bonBox = MakePanel(rightInfo, "BonusBox", new Color(0.10f, 0.22f, 0.18f, 1f), false, true);
            bonBox.sizeDelta = new Vector2(0f, 52f);
            bonBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            breachBonusBoxObj = bonBox.gameObject;
            breachBonusText = MakeText(bonBox, "BonusTxt", "", 16, new Color(0.55f, 0.96f, 0.74f), TextAnchor.MiddleLeft, false);
            if (monoFont != null) breachBonusText.font = monoFont;
            SetFill(breachBonusText.GetComponent<RectTransform>(), 16f, 4f);

            RectTransform bufBox = MakePanel(rightInfo, "BufferBox", new Color(0.10f, 0.14f, 0.20f, 1f), false, true);
            bufBox.sizeDelta = new Vector2(0f, 80f);
            bufBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            breachBufferText = MakeText(bufBox, "BufferTxt", "", 18, Case01Palette.TextLight, TextAnchor.MiddleLeft, true);
            if (monoFont != null) breachBufferText.font = monoFont;
            SetFill(breachBufferText.GetComponent<RectTransform>(), 18f, 6f);

            Text howTxt = MakeText(rightInfo, "HowTo",
                "<b>PROTOCOL RULES:</b>\n" +
                "•  First pick comes from glowing <b>ROW 1</b>.\n" +
                "•  Each pick alternates between its <b>COLUMN</b> and <b>ROW</b>.\n" +
                "•  Avoid red corrupted nodes (██). Optionally match BONUS CACHE first!",
                16, new Color(0.82f, 0.86f, 0.92f), TextAnchor.UpperLeft, false);
            howTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 118f);
            howTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button resetBtn = MakeButton(rightInfo, "ResetMatBtn", "New Hex Matrix (-2s)", new Color(0.24f, 0.27f, 0.34f, 1f), Case01Palette.TextLight, 16, () =>
            {
                Case01ShiftManager.Instance?.AddClockPenaltySeconds(2f);
                GenerateSolvableMatrix();
                RefreshMatrixVisuals();
            });
            resetBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 48f);
            LayoutElement rmLe = resetBtn.gameObject.AddComponent<LayoutElement>();
            rmLe.minWidth = 280f; rmLe.preferredWidth = 280f; rmLe.flexibleWidth = 0f;

            // C2 Network-Lock Gate Overlay (appears over split area until RJ-45 Ethernet cable is unplugged!)
            RectTransform c2Gate = MakePanel(p, "C2NetworkLockGate", new Color(0.14f, 0.04f, 0.06f, 0.97f), true, true);
            c2Gate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            c2Gate.anchorMin = new Vector2(0.03f, 0.05f); c2Gate.anchorMax = new Vector2(0.97f, 0.80f);
            c2Gate.offsetMin = Vector2.zero; c2Gate.offsetMax = Vector2.zero;
            Outline gOl = c2Gate.gameObject.AddComponent<Outline>();
            gOl.effectColor = new Color(0.58f, 0.16f, 0.18f, 0.55f); gOl.effectDistance = new Vector2(2.5f, -2.5f);

            VerticalLayoutGroup gLay = c2Gate.gameObject.AddComponent<VerticalLayoutGroup>();
            gLay.padding = new RectOffset(80, 80, 70, 50); gLay.spacing = 22;
            gLay.childControlWidth = true; gLay.childForceExpandWidth = false;
            gLay.childControlHeight = false; gLay.childForceExpandHeight = false;
            gLay.childAlignment = TextAnchor.MiddleCenter;

            Text gHdr = MakeText(c2Gate, "GHdr", "C2 REMOTE PERSISTENCE LOCK  (185.220.41.9 → ETH0)", 28, new Color(0.95f, 0.56f, 0.56f), TextAnchor.MiddleCenter, true);
            gHdr.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 44f);
            gHdr.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Text gDesc = MakeText(c2Gate, "GDesc",
                "Attacker is actively re-injecting the Hex Daemon over your live Ethernet link!\n\n" +
                "<b>STEP 1:</b> Press <b>[Esc]</b> to return to your 3D Office Desk.\n" +
                "<b>STEP 2:</b> Click the <b>PC Tower</b> (right corner of your desk) and <b>UNPLUG the RJ-45 Ethernet Cable</b>.\n" +
                "<b>STEP 3:</b> Click your Monitor again — the Hex Matrix will unlock immediately!",
                20, Case01Palette.TextLight, TextAnchor.MiddleCenter, false);
            gDesc.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 190f);
            gDesc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            Button gExit = MakeButton(c2Gate, "GExitBtn", "Step Out to Desk Now [Esc]", Case01Palette.MalwareRed, Color.white, 18, () =>
            {
                Case01DesktopOS.Instance?.CloseToOffice(true);
            });
            gExit.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 56f);
            LayoutElement geLe = gExit.gameObject.AddComponent<LayoutElement>();
            geLe.minWidth = 360f; geLe.preferredWidth = 360f; geLe.flexibleWidth = 0f;

            c2LockGateObj = c2Gate.gameObject;
            c2LockGateObj.SetActive(false);

            breachPanel = p.gameObject;
            breachPanel.SetActive(false);
        }

        private RectTransform MakePanel(Transform parent, string name, Color col, bool raycast, bool rounded)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Image img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = raycast;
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
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = col;
            t.alignment = align;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.text = content;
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

        private static void SetFill(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }
    }
}
