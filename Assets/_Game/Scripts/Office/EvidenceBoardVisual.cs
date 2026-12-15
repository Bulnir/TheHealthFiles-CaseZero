using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// 3D office/Detective Cork Evidence Board with:
    /// - Central 'VITAPULSE — CASE ZERO' investigation hub with procedural EKG emblem
    /// - 14 spacious, zero-overlap WorldSpace 3D Document Evidence Cards (Alex, Sofia, Daniel, Luca, Marta)
    /// - Physical document styling per evidence type (Letter, Official Policy, Web Printout, Social Frame, Ad Clipping, Clinical Brief)
    /// - Taut 3D Red Detective Yarn Strings connecting strictly pushpin-to-pushpin (never crossing text!)
    /// </summary>
    public class EvidenceBoardVisual : MonoBehaviour
    {
        public static EvidenceBoardVisual Instance { get; private set; }

        // Board native front is -Z (rotated -90 around Y on left wall so -Z faces +X into the room)
        // Usable cork interior: X in [-1.06, +1.06], Y in [0.04, 1.08]
        private static readonly Vector3 HubCardLocalPos = new Vector3(-0.01f, 0.54f, -0.055f);
        private static readonly Vector2 HubCardSize     = new Vector2(0.295f, 0.220f);
        private static readonly Vector2 ClueCardSize    = new Vector2(0.258f, 0.164f);

        private readonly struct BoardSlot
        {
            public readonly Vector3 Pos;
            public readonly float TiltDeg;
            public BoardSlot(float x, float y, float tiltDeg)
            {
                Pos = new Vector3(x, y, -0.055f);
                TiltDeg = tiltDeg;
            }
        }

        // Updated dynamically to the exact top pushpin position of the Central Hub card
        private Vector3 hubPinLocalPos = new Vector3(-0.01f, 0.632f, -0.067f);

        // Non-serialized deterministic organic layout (ignores stale 8-slot scene array without modifying OfficeScene.unity).
        // All 14 evidence cards span the full 2.12m x 1.04m cork interior with natural hand-pinned tilts (+-3.4..7.4 deg) and zero overlap.
        private static readonly Dictionary<string, BoardSlot> NamedSlots = new Dictionary<string, BoardSlot>
        {
            // Top scattered band (clear of y=1.02 header plaque)
            { "letter_alex",           new BoardSlot(-0.86f, 0.84f,  7.2f) },
            { "policy_42",             new BoardSlot(-0.47f, 0.80f, -5.4f) },
            { "hospital_claim",        new BoardSlot( 0.02f, 0.83f,  3.4f) },
            { "affiliate_link",        new BoardSlot( 0.45f, 0.81f, -6.8f) },
            { "blog_unverified",       new BoardSlot( 0.85f, 0.85f,  6.1f) },

            // Middle scattered flanks around the Central VitaPulse Hub
            { "promo_agreement",       new BoardSlot(-0.79f, 0.55f, -6.2f) },
            { "archive_warning_2024",  new BoardSlot(-0.40f, 0.50f,  6.5f) },
            { "clinical_guidance",     new BoardSlot( 0.39f, 0.55f, -5.1f) },
            { "screenshot_altered",    new BoardSlot( 0.80f, 0.50f,  7.4f) },

            // Bottom scattered band
            { "fake_engagement",       new BoardSlot(-0.86f, 0.24f,  5.5f) },
            { "permissions_corrected", new BoardSlot(-0.45f, 0.21f, -6.3f) },
            { "search_ads",            new BoardSlot(-0.01f, 0.23f,  4.6f) },
            { "portal_verified",       new BoardSlot( 0.43f, 0.21f, -6.9f) },
            { "forward_chain",         new BoardSlot( 0.83f, 0.24f,  5.8f) }
        };

        // Fallback slots for any custom/future evidence ID not listed above
        private static readonly BoardSlot[] FallbackSlots =
        {
            new BoardSlot(-0.86f, 0.84f,  7.2f),
            new BoardSlot(-0.47f, 0.80f, -5.4f),
            new BoardSlot( 0.02f, 0.83f,  3.4f),
            new BoardSlot( 0.45f, 0.81f, -6.8f),
            new BoardSlot( 0.85f, 0.85f,  6.1f),
            new BoardSlot(-0.79f, 0.55f, -6.2f),
            new BoardSlot(-0.40f, 0.50f,  6.5f),
            new BoardSlot( 0.39f, 0.55f, -5.1f),
            new BoardSlot( 0.80f, 0.50f,  7.4f),
            new BoardSlot(-0.86f, 0.24f,  5.5f),
            new BoardSlot(-0.45f, 0.21f, -6.3f),
            new BoardSlot(-0.01f, 0.23f,  4.6f),
            new BoardSlot( 0.43f, 0.21f, -6.9f),
            new BoardSlot( 0.83f, 0.24f,  5.8f)
        };

        // Thematic cross-case detective yarn connections auto-strung once both cards are on the board
        private static readonly (string a, string b)[] CrossCasePairs =
        {
            ("policy_42", "affiliate_link"),
            ("promo_agreement", "archive_warning_2024"),
            ("hospital_claim", "clinical_guidance"),
            ("affiliate_link", "search_ads"),
            ("screenshot_altered", "forward_chain")
        };

        private readonly HashSet<string> pinnedIds = new HashSet<string>();
        private readonly Dictionary<string, Vector3> cardPinPositions = new Dictionary<string, Vector3>();
        private readonly HashSet<string> linkedPairs = new HashSet<string>();
        private int nextSlot;
        private Font uiFont;
        private Shader litShader;
        private bool photocopyPinned;
        private Texture2D vitaPulseLogoTex;

        private void Awake()
        {
            Instance = this;
            uiFont = LoadBestFont(new[] { "Segoe UI", "Calibri", "Arial" }, 18);
            litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            vitaPulseLogoTex = CreateVitaPulseEmblemTexture(96);
        }

        private static Font LoadBestFont(string[] candidates, int size)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(candidates, size);
                if (f != null) return f;
            }
            catch { }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void Start()
        {
            PolishCorkboardSurface();
            SpawnCentralHubCard();

            if (EvidenceManager.Instance != null)
            {
                EvidenceManager.Instance.OnEvidenceCollected += HandleEvidenceCollected;
                foreach (EvidenceItem existing in EvidenceManager.Instance.CollectedEvidence)
                {
                    HandleEvidenceCollected(existing);
                }
            }

            if (PrinterJamEffect.Instance != null)
            {
                PrinterJamEffect.Instance.OnJamCleared += HandlePrinterJamCleared;
            }
        }

        private void OnDestroy()
        {
            if (EvidenceManager.Instance != null)
            {
                EvidenceManager.Instance.OnEvidenceCollected -= HandleEvidenceCollected;
            }
            if (PrinterJamEffect.Instance != null)
            {
                PrinterJamEffect.Instance.OnJamCleared -= HandlePrinterJamCleared;
            }
            if (vitaPulseLogoTex != null)
            {
                Destroy(vitaPulseLogoTex);
            }
        }

        private void HandlePrinterJamCleared()
        {
            if (photocopyPinned) return;
            photocopyPinned = true;

            Texture2D tex = Resources.Load<Texture2D>("Textures/printer_photocopy_jam");
            if (tex == null) return;

            // Tucked cleanly into the top-right pocket beside the header plaque without overlapping any evidence cards
            GameObject frame = new GameObject("Pinned_PhotocopySouvenir");
            frame.transform.SetParent(transform, false);
            frame.transform.localPosition = new Vector3(0.64f, 0.99f, -0.056f);
            frame.transform.localRotation = Quaternion.Euler(0f, 0f, -8.5f);

            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "A4PaperBacking";
            paper.transform.SetParent(frame.transform, false);
            paper.transform.localScale = new Vector3(0.115f, 0.145f, 0.007f);
            Destroy(paper.GetComponent<Collider>());
            ApplyMatteColor(paper.GetComponent<Renderer>(), new Color(0.95f, 0.94f, 0.90f));

            GameObject canvasGo = new GameObject("PhotocopyCanvas");
            canvasGo.transform.SetParent(frame.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.005f);
            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(140f, 190f);
            crt.localScale = new Vector3(0.107f / 140f, 0.137f / 190f, 1f);

            GameObject imgGo = new GameObject("RawPhoto");
            imgGo.transform.SetParent(canvasGo.transform, false);
            RectTransform irt = imgGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            RawImage ri = imgGo.AddComponent<RawImage>();
            ri.texture = tex;
            ri.raycastTarget = false;

            CreatePushPin(frame.transform, new Vector3(0f, 0.062f, -0.011f), 0.016f, new Color(0.84f, 0.11f, 0.12f));
        }

        private void PolishCorkboardSurface()
        {
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material[] mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (mats[i].HasProperty("_Smoothness")) mats[i].SetFloat("_Smoothness", 0.05f);
                    if (mats[i].HasProperty("_Glossiness")) mats[i].SetFloat("_Glossiness", 0.05f);
                    if (mats[i].HasProperty("_Metallic"))   mats[i].SetFloat("_Metallic", 0f);
                }
            }
        }

        private void SpawnCentralHubCard()
        {
            // Brushed brass backing frame behind the burgundy-wine header plaque
            GameObject brassRim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            brassRim.name = "BoardHeaderBrassRim";
            brassRim.transform.SetParent(transform, false);
            brassRim.transform.localPosition = new Vector3(0f, 1.02f, -0.049f);
            brassRim.transform.localScale = new Vector3(0.89f, 0.132f, 0.008f);
            Destroy(brassRim.GetComponent<Collider>());
            Material brassMat = new Material(litShader);
            if (brassMat.HasProperty("_BaseColor")) brassMat.SetColor("_BaseColor", new Color(0.76f, 0.60f, 0.28f));
            if (brassMat.HasProperty("_Metallic")) brassMat.SetFloat("_Metallic", 0.45f);
            if (brassMat.HasProperty("_Smoothness")) brassMat.SetFloat("_Smoothness", 0.42f);
            brassRim.GetComponent<Renderer>().material = brassMat;

            // Warm deep burgundy-wine matte header plaque
            CreateSimpleBanner(
                "BoardHeaderBanner",
                new Vector3(0f, 1.02f, -0.053f),
                new Vector2(0.86f, 0.11f),
                new Color(0.388f, 0.122f, 0.173f),
                new Color(0.98f, 0.95f, 0.89f),
                "<b>VITAPULSE — CASE ZERO</b>",
                22
            );

            // Central VitaPulse Dossier Card with Emerald Heartbeat Emblem + Gold Rim + Exact Pin Anchor
            GameObject hub = new GameObject("CentralHub_VitaPulse");
            hub.transform.SetParent(transform, false);
            hub.transform.localPosition = HubCardLocalPos;
            hub.transform.localRotation = Quaternion.Euler(0f, 0f, 2.8f);

            // Subtle drop shadow + brushed-gold rim + cream archival card backing
            CreateCardShadow(hub.transform, HubCardSize);

            GameObject goldRim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            goldRim.name = "GoldRim";
            goldRim.transform.SetParent(hub.transform, false);
            goldRim.transform.localPosition = new Vector3(0f, 0f, 0.001f);
            goldRim.transform.localScale = new Vector3(HubCardSize.x + 0.012f, HubCardSize.y + 0.012f, 0.006f);
            Destroy(goldRim.GetComponent<Collider>());
            ApplyMatteColor(goldRim.GetComponent<Renderer>(), new Color(0.76f, 0.60f, 0.28f));

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "PaperMesh";
            mesh.transform.SetParent(hub.transform, false);
            mesh.transform.localScale = new Vector3(HubCardSize.x, HubCardSize.y, 0.008f);
            Destroy(mesh.GetComponent<Collider>());
            ApplyMatteColor(mesh.GetComponent<Renderer>(), new Color(0.980f, 0.960f, 0.918f));

            // WorldSpace Canvas on front (-Z) face
            Canvas c = CreateCardCanvas(hub.transform, HubCardSize, out RectTransform crt);

            // Emerald Pulse Emblem at top-center (below pin)
            GameObject logoGo = new GameObject("VitaPulseEmblem");
            logoGo.transform.SetParent(c.transform, false);
            RectTransform lrt = logoGo.AddComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.5f, 1f); lrt.anchorMax = new Vector2(0.5f, 1f); lrt.pivot = new Vector2(0.5f, 1f);
            lrt.sizeDelta = new Vector2(76f, 76f);
            lrt.anchoredPosition = new Vector2(0f, -34f);
            RawImage logoImg = logoGo.AddComponent<RawImage>();
            logoImg.texture = vitaPulseLogoTex;
            logoImg.raycastTarget = false;

            // Crisp text stack below emblem
            AddCanvasText(c.transform, "Eyebrow", "TARGET APP", 16, FontStyle.Bold, new Color(0.388f, 0.122f, 0.173f),
                new Vector2(0f, 0.34f), new Vector2(1f, 0.48f), TextAnchor.MiddleCenter);
            AddCanvasText(c.transform, "Title", "VITAPULSE", 34, FontStyle.Bold, new Color(0.10f, 0.07f, 0.08f),
                new Vector2(0f, 0.16f), new Vector2(1f, 0.35f), TextAnchor.MiddleCenter);
            AddCanvasText(c.transform, "Sub", "Claims vs. Facts", 18, FontStyle.Italic, new Color(0.34f, 0.27f, 0.24f),
                new Vector2(0f, 0.04f), new Vector2(1f, 0.17f), TextAnchor.MiddleCenter);

            // Glossy red pushpin at the exact top of the hub card -> all red strings connect HERE!
            GameObject pin = CreatePushPin(hub.transform, new Vector3(0f, HubCardSize.y * 0.42f, -0.012f), 0.025f, new Color(0.84f, 0.10f, 0.12f));
            hubPinLocalPos = transform.InverseTransformPoint(pin.transform.position);
        }

        /// <summary>
        /// evidence ids that wait in the case file until the player pins them (Day 3's "Pin today's evidence").
        /// They are not put on the board when collected.
        /// </summary>
        public static readonly HashSet<string> DeferredIds = new HashSet<string>();

        /// <summary>Puts any waiting card on the board at once (e.g. the player skipped the pinning step).</summary>
        public void PinDeferredNow()
        {
            var ids = new List<string>(DeferredIds);
            DeferredIds.Clear();
            foreach (string id in ids) PinIfCollected(id);
        }

        private Transform PinIfCollected(string id)
        {
            if (pinnedIds.Contains(id)) return transform.Find("PinnedCard_" + id);
            EvidenceManager em = EvidenceManager.Instance;
            if (em == null || !em.HasEvidence(id)) return null;
            EvidenceItem item = em.GetDefinition(id);
            if (item == null) return null;
            pinnedIds.Add(id);
            SpawnPinnedNote(item);
            return transform.Find("PinnedCard_" + id);
        }

        private void HandleEvidenceCollected(EvidenceItem item)
        {
            if (item == null || item.id == "manual_guide" || item.id == "practice_verified" || pinnedIds.Contains(item.id))
                return;
            if (DeferredIds.Contains(item.id)) return; // pinned later, by the player

            pinnedIds.Add(item.id);
            SpawnPinnedNote(item);
        }

        /// <summary>Strings a taut 3D red yarn link directly between two pinned evidence cards (e.g. policy_42 & affiliate_link).</summary>
        public void LinkEvidenceCards(string idA, string idB)
        {
            if (string.IsNullOrEmpty(idA) || string.IsNullOrEmpty(idB)) return;
            string pairKey = string.CompareOrdinal(idA, idB) < 0 ? $"{idA}|{idB}" : $"{idB}|{idA}";
            if (linkedPairs.Contains(pairKey)) return;
            if (!cardPinPositions.TryGetValue(idA, out Vector3 pinA) ||
                !cardPinPositions.TryGetValue(idB, out Vector3 pinB))
            {
                return;
            }
            linkedPairs.Add(pairKey);
            CreateRedString(pinA, pinB, $"Link_{idA}_{idB}", 0.0050f, new Color(0.76f, 0.09f, 0.11f));
        }

        /// <summary>
        /// "pin today's evidence" on the real board. Each card pops forward in turn (a little bigger, a soft
        /// gold glow), then the cards are strung together with red yarn. onDone runs at the end.
        /// </summary>
        public void PresentCards(string[] ids, System.Action onDone)
        {
            StartCoroutine(PresentRoutine(ids, onDone));
        }

        private System.Collections.IEnumerator PresentRoutine(string[] ids, System.Action onDone)
        {
            yield return new WaitForSeconds(0.9f); // let the camera arrive at the board
            string previous = null;
            foreach (string id in ids)
            {
                // the card is put on the board NOW (it waited in the case file), dropping in onto its pin.
                bool fresh = DeferredIds.Remove(id) || !pinnedIds.Contains(id);
                Transform card = PinIfCollected(id);
                if (card == null) continue;
                SoundManager.Instance?.Play("paper_rustle", 0.6f);
                Vector3 baseScale = card.localScale;
                Vector3 basePos = card.localPosition;
                float t = 0f;
                const float Dur = 0.55f;
                while (t < Dur)
                {
                    t += Time.deltaTime;
                    float k = Mathf.Clamp01(t / Dur);
                    float e = 1f - Mathf.Pow(1f - k, 3f);
                    if (fresh)
                    {
                        card.localScale = baseScale * Mathf.Lerp(1.35f, 1f, e);
                        card.localPosition = basePos + new Vector3(0f, 0.06f * (1f - e), -0.30f * (1f - e));
                    }
                    else
                    {
                        float s = Mathf.Sin(k * Mathf.PI);
                        card.localScale = baseScale * (1f + 0.18f * s);
                    }
                    yield return null;
                }
                card.localScale = baseScale;
                card.localPosition = basePos;
                Case01AudioSynth.Instance?.PlayStampThud();
                yield return new WaitForSeconds(0.25f);
                if (previous != null) LinkEvidenceCards(previous, id);
                previous = id;
                yield return new WaitForSeconds(0.25f);
            }
            SoundManager.Instance?.Play("evidence_unlock", 0.6f);
            yield return new WaitForSeconds(0.8f);
            onDone?.Invoke();
        }

        private void TryAutoLinkCrossCasePairs(string newlyPinnedId)
        {
            foreach (var pair in CrossCasePairs)
            {
                if (pair.a == newlyPinnedId || pair.b == newlyPinnedId)
                {
                    LinkEvidenceCards(pair.a, pair.b);
                }
            }
        }

        private void SpawnPinnedNote(EvidenceItem item)
        {
            BoardSlot slot;
            if (!NamedSlots.TryGetValue(item.id, out slot))
            {
                slot = FallbackSlots[nextSlot % FallbackSlots.Length];
                nextSlot++;
            }

            GetDocumentStyle(item, out Color paperBg, out Color headerBg, out string docTypeTag, out string stampTag, out Color stampColor);
            string ownerTag = string.IsNullOrEmpty(item.caseOwner) ? "CLUE" : item.caseOwner.ToUpperInvariant();

            Vector3 cardPinPos = CreateDocumentEvidenceCard(
                $"PinnedCard_{item.id}",
                slot.Pos,
                ClueCardSize,
                paperBg,
                headerBg,
                $"{ownerTag}  ·  {docTypeTag}",
                item.title,
                stampTag,
                stampColor,
                slot.TiltDeg
            );

            cardPinPositions[item.id] = cardPinPos;

            // Connect strictly pushpin-to-pushpin so red yarn anchors into the pin heads
            CreateRedString(hubPinLocalPos, cardPinPos, $"String_{item.id}", 0.0038f, new Color(0.72f, 0.12f, 0.13f));
            TryAutoLinkCrossCasePairs(item.id);
        }

        private static void GetDocumentStyle(
            EvidenceItem item,
            out Color paperBg,
            out Color headerBg,
            out string docTypeTag,
            out string stampTag,
            out Color stampColor)
        {
            string id = item.id ?? "";
            if (id == "letter_alex" || id == "archive_warning_2024")
            {
                paperBg    = new Color(0.984f, 0.949f, 0.847f); // warm cream letter stock
                headerBg   = new Color(0.388f, 0.122f, 0.173f); // institutional burgundy
                docTypeTag = "LETTER";
                stampTag   = "SIGNED";
                stampColor = new Color(0.48f, 0.14f, 0.18f);
            }
            else if (id == "policy_42" || id == "portal_verified")
            {
                paperBg    = new Color(0.976f, 0.980f, 0.984f); // crisp official A4 paper
                headerBg   = new Color(0.180f, 0.220f, 0.260f); // matte charcoal-slate
                docTypeTag = "OFFICIAL DOC";
                stampTag   = "OFFICIAL";
                stampColor = new Color(0.11f, 0.45f, 0.30f);
            }
            else if (id == "blog_unverified" || id == "search_ads")
            {
                paperBg    = new Color(0.950f, 0.980f, 0.965f); // light mint web printout
                headerBg   = new Color(0.110f, 0.369f, 0.290f); // natural health green
                docTypeTag = "WEB PRINTOUT";
                stampTag   = "ONLINE";
                stampColor = new Color(0.11f, 0.37f, 0.29f);
            }
            else if (id == "affiliate_link")
            {
                paperBg    = new Color(0.992f, 0.949f, 0.784f); // warm amber ad clipping
                headerBg   = new Color(0.478f, 0.271f, 0.102f); // warm copper-amber
                docTypeTag = "AD CLIPPING";
                stampTag   = "SPONSORED";
                stampColor = new Color(0.62f, 0.32f, 0.06f);
            }
            else if (id == "promo_agreement" || id == "fake_engagement" || id == "hospital_claim")
            {
                paperBg    = new Color(0.969f, 0.953f, 0.988f); // soft lavender media card
                headerBg   = new Color(0.230f, 0.120f, 0.340f); // deeper matte plum-purple
                docTypeTag = "SOCIAL MEDIA";
                stampTag   = "VIRAL";
                stampColor = new Color(0.32f, 0.16f, 0.46f);
            }
            else
            {
                paperBg    = new Color(0.945f, 0.969f, 0.988f); // light clinical blue paper
                headerBg   = new Color(0.102f, 0.271f, 0.400f); // academic navy
                docTypeTag = "CASE FILE";
                stampTag   = "RECORD";
                stampColor = new Color(0.12f, 0.30f, 0.46f);
            }
        }

        private Vector3 CreateDocumentEvidenceCard(
            string cardName,
            Vector3 localPos,
            Vector2 sizeMeters,
            Color paperBg,
            Color headerBg,
            string headerLabel,
            string title,
            string stampTag,
            Color stampColor,
            float tiltDeg)
        {
            GameObject card = new GameObject(cardName);
            card.transform.SetParent(transform, false);
            card.transform.localPosition = localPos;
            card.transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

            // Subtle drop shadow + 3D cardstock backing
            CreateCardShadow(card.transform, sizeMeters);

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "PaperMesh";
            mesh.transform.SetParent(card.transform, false);
            mesh.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 0.008f);
            Destroy(mesh.GetComponent<Collider>());
            ApplyMatteColor(mesh.GetComponent<Renderer>(), paperBg);

            // Crisp WorldSpace Document Canvas
            Canvas c = CreateCardCanvas(card.transform, sizeMeters, out _);

            // Top colored category header strip (below the pushpin clearance)
            AddCanvasBar(c.transform, "HeaderStrip", headerBg, new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.84f));
            AddCanvasText(c.transform, "HeaderTxt", headerLabel, 15, FontStyle.Bold, new Color(0.98f, 0.96f, 0.92f),
                new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.84f), TextAnchor.MiddleLeft);

            // Main Bold Evidence Title
            Text titleTxt = AddCanvasText(c.transform, "TitleTxt", title, 22, FontStyle.Bold, new Color(0.11f, 0.08f, 0.09f),
                new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.64f), TextAnchor.MiddleLeft);
            titleTxt.resizeTextForBestFit = true;
            titleTxt.resizeTextMinSize = 15;
            titleTxt.resizeTextMaxSize = 22;

            // Subtle graphic document lines on bottom-left + angled ink stamp on bottom-right
            Color lineCol = new Color(0.28f, 0.24f, 0.22f, 0.30f);
            AddCanvasBar(c.transform, "Line1", lineCol, new Vector2(0.06f, 0.16f), new Vector2(0.54f, 0.185f));
            AddCanvasBar(c.transform, "Line2", lineCol, new Vector2(0.06f, 0.10f), new Vector2(0.40f, 0.125f));

            GameObject stampGo = AddCanvasBar(c.transform, "StampBox", new Color(stampColor.r, stampColor.g, stampColor.b, 0.12f),
                new Vector2(0.58f, 0.06f), new Vector2(0.94f, 0.22f));
            Outline stOl = stampGo.AddComponent<Outline>();
            stOl.effectColor = stampColor;
            stOl.effectDistance = new Vector2(1.5f, -1.5f);
            stampGo.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, -4f);
            AddCanvasText(stampGo.transform, "StampLbl", stampTag, 13, FontStyle.Bold, stampColor,
                Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);

            // Red PushPin at top-center
            GameObject pin = CreatePushPin(card.transform, new Vector3(0f, sizeMeters.y * 0.42f, -0.012f), 0.021f, new Color(0.84f, 0.10f, 0.12f));
            return transform.InverseTransformPoint(pin.transform.position);
        }

        private void CreateSimpleBanner(string cardName, Vector3 localPos, Vector2 sizeMeters, Color bgColor, Color textColor, string textContent, int fontSize)
        {
            GameObject card = new GameObject(cardName);
            card.transform.SetParent(transform, false);
            card.transform.localPosition = localPos;

            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "BannerMesh";
            mesh.transform.SetParent(card.transform, false);
            mesh.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 0.008f);
            Destroy(mesh.GetComponent<Collider>());
            ApplyMatteColor(mesh.GetComponent<Renderer>(), bgColor);

            Canvas c = CreateCardCanvas(card.transform, sizeMeters, out _);
            AddCanvasText(c.transform, "Label", textContent, fontSize, FontStyle.Bold, textColor,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), TextAnchor.MiddleCenter);
        }

        private void CreateCardShadow(Transform parent, Vector2 sizeMeters)
        {
            GameObject sh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sh.name = "DropShadow";
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = new Vector3(0.007f, -0.007f, 0.004f);
            sh.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 0.004f);
            Destroy(sh.GetComponent<Collider>());
            ApplyMatteColor(sh.GetComponent<Renderer>(), new Color(0.18f, 0.11f, 0.06f));
        }

        private Canvas CreateCardCanvas(Transform parent, Vector2 sizeMeters, out RectTransform crt)
        {
            GameObject canvasGo = new GameObject("CardCanvas");
            canvasGo.transform.SetParent(parent, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.0055f);
            canvasGo.transform.localRotation = Quaternion.identity;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            crt = canvasGo.GetComponent<RectTransform>();
            float resW = 360f;
            float resH = Mathf.Max(80f, resW * (sizeMeters.y / sizeMeters.x));
            crt.sizeDelta = new Vector2(resW, resH);
            crt.localScale = new Vector3(sizeMeters.x / resW, sizeMeters.y / resH, 1f);
            return c;
        }

        private GameObject AddCanvasBar(Transform parent, string name, Color col, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return go;
        }

        private Text AddCanvasText(Transform parent, string name, string content, int fontSize, FontStyle style, Color col, Vector2 anchorMin, Vector2 anchorMax, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text txt = go.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = col;
            txt.alignment = align;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            return txt;
        }

        private GameObject CreatePushPin(Transform parent, Vector3 localPos, float diameter, Color color)
        {
            GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pin.name = "RedPushPin";
            pin.transform.SetParent(parent, false);
            pin.transform.localPosition = localPos;
            pin.transform.localScale = new Vector3(diameter, diameter, diameter * 0.72f);
            Destroy(pin.GetComponent<Collider>());
            Material pinMat = new Material(litShader);
            if (pinMat.HasProperty("_BaseColor")) pinMat.SetColor("_BaseColor", color);
            else pinMat.color = color;
            if (pinMat.HasProperty("_Smoothness")) pinMat.SetFloat("_Smoothness", 0.55f);
            pin.GetComponent<Renderer>().material = pinMat;
            return pin;
        }

        private void ApplyMatteColor(Renderer r, Color col)
        {
            if (r == null) return;
            Material mat = new Material(litShader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            else mat.color = col;
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic", 0f);
            r.material = mat;
        }

        private static Texture2D CreateVitaPulseEmblemTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color bgEmerald = new Color(0.110f, 0.369f, 0.290f, 1f);
            Color rimGold   = new Color(0.76f, 0.60f, 0.28f, 1f);
            Color clear     = new Color(0f, 0f, 0f, 0f);
            float half = size * 0.5f;
            float rOuter = half - 2f;
            float rInner = half - 5.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > rOuter) tex.SetPixel(x, y, clear);
                    else if (d > rInner) tex.SetPixel(x, y, rimGold);
                    else tex.SetPixel(x, y, bgEmerald);
                }
            }

            // Crisp white EKG heartbeat waveform across the emerald circle
            Vector2[] pts =
            {
                new Vector2(0.14f, 0.50f),
                new Vector2(0.32f, 0.50f),
                new Vector2(0.41f, 0.74f),
                new Vector2(0.51f, 0.24f),
                new Vector2(0.61f, 0.62f),
                new Vector2(0.69f, 0.50f),
                new Vector2(0.86f, 0.50f)
            };
            for (int i = 0; i < pts.Length - 1; i++)
            {
                DrawThickLine(tex, pts[i] * size, pts[i + 1] * size, 3.2f, Color.white);
            }

            tex.Apply();
            return tex;
        }

        private static void DrawThickLine(Texture2D tex, Vector2 a, Vector2 b, float thickness, Color col)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2.5f);
            int r = Mathf.CeilToInt(thickness * 0.5f);
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                int cx = Mathf.RoundToInt(p.x);
                int cy = Mathf.RoundToInt(p.y);
                for (int oy = -r; oy <= r; oy++)
                {
                    for (int ox = -r; ox <= r; ox++)
                    {
                        if (ox * ox + oy * oy <= thickness * thickness * 0.30f)
                        {
                            int px = cx + ox;
                            int py = cy + oy;
                            if (px >= 0 && px < tex.width && py >= 0 && py < tex.height)
                                tex.SetPixel(px, py, col);
                        }
                    }
                }
            }
        }

        private void CreateRedString(Vector3 startLocal, Vector3 endLocal, string stringName, float diameter = 0.0042f, Color? yarnColor = null)
        {
            Vector3 diff = endLocal - startLocal;
            float dist = diff.magnitude;
            if (dist < 0.01f) return;

            GameObject yarn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            yarn.name = stringName;
            yarn.transform.SetParent(transform, false);
            // Seat the string right under the pushpin cap (pin z = -0.067) so the glossy pin head anchors it cleanly
            yarn.transform.localPosition = (startLocal + endLocal) * 0.5f + new Vector3(0f, 0f, 0.001f);
            yarn.transform.localRotation = Quaternion.FromToRotation(Vector3.up, diff.normalized);
            yarn.transform.localScale = new Vector3(diameter, dist * 0.5f, diameter);
            Destroy(yarn.GetComponent<Collider>());
            ApplyMatteColor(yarn.GetComponent<Renderer>(), yarnColor ?? new Color(0.76f, 0.11f, 0.12f));
        }
    }
}
