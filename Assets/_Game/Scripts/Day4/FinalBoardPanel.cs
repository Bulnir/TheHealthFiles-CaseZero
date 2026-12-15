using System;
using System.Collections;
using System.Collections.Generic;
using HealthFiles.Day2;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HealthFiles.Day4
{
    /// <summary>
    /// Day 4, scene 4.3: the final evidence corkboard.
    /// Styled to match the 3D Room 504 corkboard (warm honey cork #C59457, olive-oak frame #7A633A,
    /// burgundy/brass plaques, solid opaque archival parchment cards, behind-card curved crimson yarn,
    /// Slot-15 Case Note Post-it, and bottom Parchment Case Loupe).
    ///
    /// Interaction:
    /// - Select any of the 4 Topic Plaques on the left (A-D) and click its matching evidence cards on the cork.
    /// - Also supports dragging crimson string from a Topic Plaque to a Card, from a Card to a Topic Plaque,
    ///   or from Card to Card.
    /// - Completed connections sync directly to the 3D EvidenceBoardVisual and trigger the Clickora reveal on D.
    /// </summary>
    public class FinalBoardPanel : MonoBehaviour
    {
        private const float WindowW = 1240f;
        private const float WindowH = 690f;
        private const float FramePad = 10f;
        private const float HeaderH = 46f;
        private const float LoupeH = 54f;

        private const float PlaqueW = 264f;
        private const float PlaqueH = 124f;
        private const float CardW = 164f;
        private const float CardH = 162f;

        // Exact palette matching 3D wall corkboard + Case Zero institutional theme
        private static readonly Color FrameOak       = new Color(0.478f, 0.388f, 0.227f, 1f); // #7A633A
        private static readonly Color FrameShadow    = new Color(0.28f,  0.21f,  0.11f,  1f);
        private static readonly Color CorkHoney      = new Color(0.773f, 0.580f, 0.341f, 1f); // #C59457
        private static readonly Color Burgundy       = new Color(0.388f, 0.122f, 0.173f, 1f); // #631F2C
        private static readonly Color GoldBrass      = new Color(0.761f, 0.600f, 0.278f, 1f); // #C29947
        private static readonly Color GoldGlow       = new Color(0.949f, 0.788f, 0.420f, 1f); // #F2C96B
        private static readonly Color ForestEmerald  = new Color(0.110f, 0.369f, 0.290f, 1f); // #1C5E4A
        private static readonly Color ParchmentFresh = new Color(0.996f, 0.984f, 0.957f, 1f); // #FEFBF4
        private static readonly Color ParchmentFiled = new Color(0.937f, 0.910f, 0.855f, 1f); // #EFE8DA
        private static readonly Color ParchmentWait  = new Color(0.953f, 0.918f, 0.859f, 1f); // #F3EADB
        private static readonly Color LoupeBg        = new Color(0.965f, 0.937f, 0.886f, 1f); // #F6EFE2
        private static readonly Color PostItYellow   = new Color(0.984f, 0.941f, 0.722f, 1f); // #FBF0B8
        private static readonly Color InkDark        = new Color(0.118f, 0.075f, 0.082f, 1f);
        private static readonly Color InkSubtle      = new Color(0.290f, 0.235f, 0.208f, 1f);
        private static readonly Color InkFiled       = new Color(0.350f, 0.305f, 0.278f, 1f);
        private static readonly Color YarnActive     = new Color(0.714f, 0.082f, 0.110f, 0.94f);
        private static readonly Color YarnInactive   = new Color(0.714f, 0.082f, 0.110f, 0.26f);

        public int WrongLinks { get; private set; }
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>(connection key) fired once per connection when it is complete.</summary>
        public event Action<string> OnConnectionCompleted;
        /// <summary>(reason) fired on every wrong attempt.</summary>
        public event Action<string> OnWrongLink;
        /// <summary>Fired when the player presses "Board done".</summary>
        public event Action OnFinished;

        private readonly Dictionary<string, BoardCard> cards = new Dictionary<string, BoardCard>();
        private readonly Dictionary<string, TopicPlaque> plaques = new Dictionary<string, TopicPlaque>();
        private readonly Dictionary<string, List<string>> linkedByTopic = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, List<YarnCurve>> yarnByTopic = new Dictionary<string, List<YarnCurve>>();
        private readonly HashSet<string> completed = new HashSet<string>();

        private RectTransform cork;
        private RectTransform stringLayer;
        private RectTransform topicLayer;
        private RectTransform cardLayer;
        private RectTransform dragLine;
        private Image dragLineImage;
        private Text progressPillText;
        private Text finishLabel;
        private Text loupeText;
        private GameObject clickoraBanner;

        private string activeKey = "A";
        private string statusText = "";
        private BoardCard hoveredCard;
        private BoardCard dragCard;
        private TopicPlaque dragTopic;
        private bool finishWarned;
        private bool guided;

        // Procedural crisp textures/sprites (cleaned up in OnDestroy)
        private Texture2D corkGrainTex;
        private Texture2D pinCrimsonTex;
        private Texture2D pinBrassTex;
        private Texture2D pipTex;
        private Sprite pinCrimsonSprite;
        private Sprite pinBrassSprite;
        private Sprite pipSprite;

        public int CompletedCount => completed.Count;
        public bool IsComplete(string key) => completed.Contains(key);

        private sealed class YarnCurve
        {
            public readonly List<RectTransform> Segments = new List<RectTransform>();
            public readonly List<Image> Images = new List<Image>();
        }

        public static FinalBoardPanel Create(Transform canvasRoot)
        {
            RectTransform dim = CaseUI.MakePanel(canvasRoot, "Day4_BoardPanel", new Color(0.05f, 0.035f, 0.025f, 0.84f));
            CaseUI.Fill(dim);
            FinalBoardPanel panel = dim.gameObject.AddComponent<FinalBoardPanel>();
            panel.CreateProceduralAssets();
            panel.Build(dim);
            dim.gameObject.SetActive(false);
            return panel;
        }

        private void OnDestroy()
        {
            if (corkGrainTex != null) Destroy(corkGrainTex);
            if (pinCrimsonTex != null) Destroy(pinCrimsonTex);
            if (pinBrassTex != null) Destroy(pinBrassTex);
            if (pipTex != null) Destroy(pipTex);
            if (pinCrimsonSprite != null) Destroy(pinCrimsonSprite);
            if (pinBrassSprite != null) Destroy(pinBrassSprite);
            if (pipSprite != null) Destroy(pipSprite);
        }

        // ------------------------------------------------------------------ procedural assets

        private void CreateProceduralAssets()
        {
            corkGrainTex = BuildCorkGrainTexture(256);
            pinCrimsonTex = BuildPushPinTexture(32, new Color(1f, 0.48f, 0.48f, 1f), new Color(0.78f, 0.11f, 0.13f, 1f), new Color(0.42f, 0.04f, 0.05f, 1f));
            pinBrassTex   = BuildPushPinTexture(32, new Color(1f, 0.94f, 0.72f, 1f), new Color(0.78f, 0.61f, 0.27f, 1f), new Color(0.45f, 0.32f, 0.09f, 1f));
            pipTex        = BuildCircleTexture(24);

            pinCrimsonSprite = Sprite.Create(pinCrimsonTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
            pinBrassSprite   = Sprite.Create(pinBrassTex,   new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
            pipSprite        = Sprite.Create(pipTex,        new Rect(0, 0, 24, 24), new Vector2(0.5f, 0.5f));
        }

        private static Texture2D BuildCorkGrainTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            System.Random rng = new System.Random(50412);

            for (int y = 0; y < size; y++)
            {
                float rowStreak = ((y % 6) == 0 ? -0.025f : 0f) + ((float)rng.NextDouble() - 0.5f) * 0.018f;
                for (int x = 0; x < size; x++)
                {
                    float n = ((float)rng.NextDouble() - 0.5f) * 0.055f + rowStreak;
                    float fleck = rng.NextDouble() < 0.016 ? -0.10f : (rng.NextDouble() < 0.014 ? 0.06f : 0f);
                    float d = n + fleck;
                    Color c = new Color(
                        Mathf.Clamp01(CorkHoney.r + d),
                        Mathf.Clamp01(CorkHoney.g + d * 0.85f),
                        Mathf.Clamp01(CorkHoney.b + d * 0.65f),
                        1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildPushPinTexture(int size, Color highlight, Color body, Color rim)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            float radius = half - 1.5f;
            Vector2 lightPos = new Vector2(half - radius * 0.34f, half + radius * 0.34f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > radius + 0.8f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float alpha = Mathf.Clamp01(radius + 0.8f - d);
                    float rimT = Mathf.SmoothStep(radius * 0.68f, radius, d);
                    Color col = Color.Lerp(body, rim, rimT);

                    float ld = Vector2.Distance(new Vector2(x, y), lightPos);
                    float spec = Mathf.Clamp01(1f - ld / (radius * 0.65f));
                    col = Color.Lerp(col, highlight, spec * spec * 0.85f);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            float radius = half - 1.2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half + 0.5f;
                    float dy = y - half + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(radius + 0.7f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------------ building

        private void Build(RectTransform root)
        {
            // Outer warm olive-oak frame matching the 3D Room 504 corkboard
            RectTransform frame = CaseUI.MakePanel(root, "OakFrame", FrameOak);
            CaseUI.Center(frame, new Vector2(WindowW, WindowH));
            Outline frameOl = frame.gameObject.AddComponent<Outline>();
            frameOl.effectColor = FrameShadow;
            frameOl.effectDistance = new Vector2(3f, -3f);

            // Inner container inside the wooden frame
            RectTransform inner = CaseUI.MakeEmpty(frame, "BoardInner");
            CaseUI.Fill(inner, FramePad);

            // 1) Top Burgundy & Brass Header Plaque
            RectTransform header = CaseUI.MakePanel(inner, "Header", Burgundy, false);
            CaseUI.TopBand(header, HeaderH);

            RectTransform headerGoldLine = CaseUI.MakePanel(header, "HeaderGoldTrim", GoldBrass, false);
            CaseUI.BottomBand(headerGoldLine, 2.5f);

            Text title = CaseUI.MakeText(header,
                "<b>CASE ZERO</b>   <color=#C29947>·</color>   <color=#EAD8BE><size=13>1. Pick a topic   2. Click its cards   (hover a card to read it)</size></color>",
                16, new Color(0.984f, 0.949f, 0.894f, 1f), TextAnchor.MiddleLeft);
            RectTransform trt = title.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(16f, 2f);
            trt.offsetMax = new Vector2(-390f, 0f);

            // Progress pill in header
            RectTransform pill = CaseUI.MakePanel(header, "ProgressPill", new Color(0f, 0f, 0f, 0.28f), false);
            pill.anchorMin = pill.anchorMax = new Vector2(1f, 0.5f);
            pill.pivot = new Vector2(1f, 0.5f);
            pill.sizeDelta = new Vector2(126f, 30f);
            pill.anchoredPosition = new Vector2(-264f, 1f);
            Outline pillOl = pill.gameObject.AddComponent<Outline>();
            pillOl.effectColor = new Color(GoldBrass.r, GoldBrass.g, GoldBrass.b, 0.65f);
            pillOl.effectDistance = new Vector2(1f, -1f);
            progressPillText = CaseUI.MakeText(pill, "<b>0 / 4 PROVED</b>", 12, GoldGlow, TextAnchor.MiddleCenter);
            CaseUI.Fill(progressPillText.rectTransform, 2f);

            // the Clickora trail (optional clues found on Days 1-3). Click it to read the pinned notes.
            trt.offsetMax = new Vector2(-560f, 0f);
            Button trail = CaseUI.MakeButton(header, "", new Color(0.55f, 0.36f, 0.10f, 0.85f), GoldGlow, ShowTrailNotes, 30f, 12);
            RectTransform tr = trail.GetComponent<RectTransform>();
            tr.anchorMin = tr.anchorMax = new Vector2(1f, 0.5f);
            tr.pivot = new Vector2(1f, 0.5f);
            tr.sizeDelta = new Vector2(166f, 30f);
            tr.anchoredPosition = new Vector2(-398f, 1f);
            trailPillText = trail.GetComponentInChildren<Text>();
            RefreshTrailPill();

            // "Board done ->" button in header
            Button finishBtn = CaseUI.MakeButton(header, "Board done  →", ForestEmerald, Color.white, PressFinish, 32f, 13);
            RectTransform frt = finishBtn.GetComponent<RectTransform>();
            frt.anchorMin = frt.anchorMax = new Vector2(1f, 0.5f);
            frt.pivot = new Vector2(1f, 0.5f);
            frt.sizeDelta = new Vector2(140f, 32f);
            frt.anchoredPosition = new Vector2(-116f, 1f);
            Outline finOl = finishBtn.gameObject.AddComponent<Outline>();
            finOl.effectColor = new Color(0.58f, 0.85f, 0.74f, 0.55f);
            finOl.effectDistance = new Vector2(1f, -1f);
            finishLabel = finishBtn.GetComponentInChildren<Text>();

            // "Step back X" button in header
            Button closeBtn = CaseUI.MakeButton(header, "Step back  ✕", new Color(0f, 0f, 0f, 0.28f), new Color(0.95f, 0.90f, 0.82f, 1f), Close, 32f, 12);
            RectTransform crt = closeBtn.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.sizeDelta = new Vector2(100f, 32f);
            crt.anchoredPosition = new Vector2(-10f, 1f);

            // 2) Bottom Parchment Case Loupe (Unclipped full-text magnification & feedback)
            RectTransform loupe = CaseUI.MakePanel(inner, "CaseLoupe", LoupeBg, false);
            CaseUI.BottomBand(loupe, LoupeH);

            RectTransform loupeGoldLine = CaseUI.MakePanel(loupe, "LoupeGoldTrim", GoldBrass, false);
            CaseUI.TopBand(loupeGoldLine, 2.5f);

            loupeText = CaseUI.MakeText(loupe, "", 14, InkDark, TextAnchor.MiddleLeft);
            RectTransform lrt = loupeText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(18f, 4f);
            lrt.offsetMax = new Vector2(-132f, -4f);

            RectTransform loupeDiv = CaseUI.MakePanel(loupe, "LoupeDivider", new Color(GoldBrass.r, GoldBrass.g, GoldBrass.b, 0.65f), false);
            loupeDiv.anchorMin = new Vector2(1f, 0.18f);
            loupeDiv.anchorMax = new Vector2(1f, 0.82f);
            loupeDiv.pivot = new Vector2(1f, 0.5f);
            loupeDiv.sizeDelta = new Vector2(2f, 0f);
            loupeDiv.anchoredPosition = new Vector2(-118f, 0f);

            Text loupeLabel = CaseUI.MakeText(loupe, "<b>CASE LOUPE</b>", 11, Burgundy, TextAnchor.MiddleCenter);
            RectTransform llrt = loupeLabel.rectTransform;
            llrt.anchorMin = new Vector2(1f, 0f);
            llrt.anchorMax = new Vector2(1f, 1f);
            llrt.pivot = new Vector2(1f, 0.5f);
            llrt.sizeDelta = new Vector2(114f, 0f);
            llrt.anchoredPosition = new Vector2(-2f, 0f);

            // 3) Center Honey Cork Stage (between Loupe and Header)
            cork = CaseUI.MakePanel(inner, "CorkStage", CorkHoney);
            cork.anchorMin = new Vector2(0f, 0f);
            cork.anchorMax = new Vector2(1f, 1f);
            cork.pivot = new Vector2(0.5f, 0.5f);
            cork.offsetMin = new Vector2(0f, LoupeH);
            cork.offsetMax = new Vector2(0f, -HeaderH);

            // Tiled natural cork-grain surface texture
            GameObject grainGo = new GameObject("CorkGrain", typeof(RectTransform));
            grainGo.transform.SetParent(cork, false);
            RectTransform grt = grainGo.GetComponent<RectTransform>();
            CaseUI.Fill(grt);
            RawImage grainImg = grainGo.AddComponent<RawImage>();
            grainImg.texture = corkGrainTex;
            grainImg.uvRect = new Rect(0f, 0f, 5.2f, 2.5f);
            grainImg.raycastTarget = false;

            // Subtle inner bevel frame on cork
            AddInnerEdgeShade(cork, "TopShade",    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -8f), Vector2.zero);
            AddInnerEdgeShade(cork, "BottomShade", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 8f));
            AddInnerEdgeShade(cork, "LeftShade",   new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(8f, 0f));
            AddInnerEdgeShade(cork, "RightShade",  new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-8f, 0f), Vector2.zero);

            // CRITICAL LAYER ORDER: StringLayer BEHIND TopicLayer & CardLayer so yarn NEVER slashes over card text!
            stringLayer = CaseUI.MakeEmpty(cork, "StringLayer");
            CaseUI.Fill(stringLayer);

            topicLayer = CaseUI.MakeEmpty(cork, "TopicLayer");
            CaseUI.Fill(topicLayer);

            cardLayer = CaseUI.MakeEmpty(cork, "CardLayer");
            CaseUI.Fill(cardLayer);

            // Live drag line (on top while actively dragging)
            dragLine = CaseUI.MakePanel(cork, "DragString", new Color(0.78f, 0.09f, 0.11f, 0.90f), false);
            dragLine.pivot = new Vector2(0f, 0.5f);
            dragLine.anchorMin = dragLine.anchorMax = new Vector2(0.5f, 0.5f);
            dragLineImage = dragLine.GetComponent<Image>();
            dragLine.gameObject.SetActive(false);

            BuildClickoraBanner();
        }

        private static void AddInnerEdgeShade(RectTransform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            RectTransform rt = CaseUI.MakePanel(parent, name, new Color(0.24f, 0.14f, 0.05f, 0.24f), false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
        }

        private void BuildClickoraBanner()
        {
            RectTransform banner = CaseUI.MakePanel(cork, "ClickoraBanner", new Color(0.14f, 0.05f, 0.07f, 0.94f), false);
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.5f);
            banner.sizeDelta = new Vector2(580f, 138f);
            Outline ol = banner.gameObject.AddComponent<Outline>();
            ol.effectColor = GoldBrass;
            ol.effectDistance = new Vector2(3f, -3f);

            Text t = CaseUI.MakeText(banner,
                "<size=50><b>CLICKORA</b></size>\n<size=15><color=#F6EFE2>Same agency, both sides: the paid hype and the paid fear.</color></size>",
                20, GoldGlow, TextAnchor.MiddleCenter);
            CaseUI.Fill(t.rectTransform, 10f);
            clickoraBanner = banner.gameObject;
            clickoraBanner.SetActive(false);
        }

        /// <summary>Populates the 4 left topic plaques, 14 evidence cards, and Slot-15 Case Note Post-it.</summary>
        public void Populate(bool guidedMode)
        {
            guided = guidedMode;
            CaseUI.Clear(topicLayer);
            CaseUI.Clear(cardLayer);
            CaseUI.Clear(stringLayer);
            cards.Clear();
            plaques.Clear();
            linkedByTopic.Clear();
            yarnByTopic.Clear();
            completed.Clear();
            WrongLinks = 0;
            hoveredCard = null;
            activeKey = FinalDayData.Connections.Length > 0 ? FinalDayData.Connections[0].Key : "A";

            // 1) Build 4 High-Contrast Topic Plaques on the left column
            float[] topicYs = { 204f, 68f, -68f, -204f };
            for (int i = 0; i < FinalDayData.Connections.Length; i++)
            {
                FinalDayData.Connection conn = FinalDayData.Connections[i];
                linkedByTopic[conn.Key] = new List<string>();
                yarnByTopic[conn.Key] = new List<YarnCurve>();
                float y = i < topicYs.Length ? topicYs[i] : 204f - i * 136f;
                TopicPlaque plaque = TopicPlaque.Create(this, topicLayer, conn, new Vector2(-460f, y), pinCrimsonSprite, pinBrassSprite, pipSprite);
                plaques[conn.Key] = plaque;
            }

            // 2) Build 14 Solid Opaque Archival Cards in a spacious 5x3 grid on the right
            const float gridLeft = -306f;
            const float gridW = 902f;
            const float gridTop = 273f;
            const float gridH = 546f;
            const float cellW = gridW / 5f;
            const float cellH = gridH / 3f;

            System.Random rng = new System.Random(1204);
            int slotIndex = 0;
            for (int i = 0; i < FinalDayData.BoardLayout.Length; i++)
            {
                string id = FinalDayData.BoardLayout[i];
                if (string.IsNullOrEmpty(id)) continue;

                int col = slotIndex % 5;
                int row = slotIndex / 5;
                Vector2 pos = new Vector2(
                    gridLeft + cellW * (col + 0.5f) + ((float)rng.NextDouble() * 6f - 3f),
                    gridTop - cellH * (row + 0.5f) + ((float)rng.NextDouble() * 6f - 3f));
                float tilt = (slotIndex % 2 == 0 ? -1f : 1f) * (1.1f + (slotIndex % 3) * 0.65f);

                bool collected = EvidenceManager.Instance == null || EvidenceManager.Instance.HasEvidence(id);
                BoardCard card = BoardCard.Create(this, cardLayer, id, pos, tilt, collected, pinCrimsonSprite, pinBrassSprite);
                cards[id] = card;
                slotIndex++;
            }

            // 3) Slot #15 (bottom-right): Natural pinned Case Note Post-it balancing the 5x3 grid
            Vector2 postItPos = new Vector2(gridLeft + cellW * 4.5f, gridTop - cellH * 2.5f);
            BuildCaseNotePostIt(cardLayer, postItPos);

            dragLine.SetAsLastSibling();
            clickoraBanner.transform.SetAsLastSibling();
            clickoraBanner.SetActive(false);

            FinalDayData.Connection first = GetConnection(activeKey);
            statusText = first != null
                ? $"<b>{first.Key} · {first.Title.ToUpperInvariant()}</b> is selected — click the {first.Cards.Length} evidence cards that prove: <i>\"{first.Proves}\"</i>"
                : "Select a topic on the left, then click its matching evidence cards.";

            RefreshVisualState();
            RefreshLoupe();
        }

        private void BuildCaseNotePostIt(RectTransform parent, Vector2 pos)
        {
            RectTransform note = CaseUI.MakePanel(parent, "CaseNote_PostIt", PostItYellow, false);
            note.anchorMin = note.anchorMax = new Vector2(0.5f, 0.5f);
            note.sizeDelta = new Vector2(CardW, CardH);
            note.anchoredPosition = pos;
            note.localRotation = Quaternion.Euler(0f, 0f, 2.3f);

            Shadow sh = note.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.18f, 0.10f, 0.03f, 0.34f);
            sh.effectDistance = new Vector2(3f, -4f);

            Outline ol = note.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.75f, 0.63f, 0.32f, 0.65f);
            ol.effectDistance = new Vector2(1f, -1f);

            // Brass pushpin at top-center
            GameObject pinGo = new GameObject("Pin", typeof(RectTransform));
            pinGo.transform.SetParent(note, false);
            RectTransform prt = pinGo.GetComponent<RectTransform>();
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
            prt.sizeDelta = new Vector2(15f, 15f);
            prt.anchoredPosition = new Vector2(0f, -11f);
            Image pImg = pinGo.AddComponent<Image>();
            pImg.sprite = pinBrassSprite;
            pImg.raycastTarget = false;

            Text header = CaseUI.MakeText(note, "<b>CASE NOTE</b>", 11, Burgundy, TextAnchor.UpperLeft);
            RectTransform hrt = header.rectTransform;
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.sizeDelta = new Vector2(-20f, 20f);
            hrt.anchoredPosition = new Vector2(0f, -24f);

            Text body = CaseUI.MakeText(note,
                "4 files on this board are background clues and stay unlinked.\n\n<i>Hover any card to magnify it in the Case Loupe below.</i>",
                12, new Color(0.26f, 0.19f, 0.09f, 1f), TextAnchor.UpperLeft);
            RectTransform brt = body.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(10f, 10f);
            brt.offsetMax = new Vector2(-10f, -44f);
        }

        // ------------------------------------------------------------------ open / close

        private Text trailPillText;

        private void RefreshTrailPill()
        {
            if (trailPillText == null) return;
            int n = CampaignStateManager.Instance != null ? CampaignStateManager.Instance.ClueCount : 0;
            trailPillText.text = $"<b>CLICKORA TRAIL  {n} / {CampaignStateManager.ClickoraClueTotal}</b>";
        }

        private void ShowTrailNotes()
        {
            SoundManager.Instance?.Play("paper_rustle", 0.5f);
            CampaignStateManager cs = CampaignStateManager.Instance;
            if (loupeText == null) return;
            if (cs == null || cs.ClueCount == 0)
            {
                loupeText.text = "<b>CLICKORA TRAIL</b>   No extra clues pinned this week. Curious investigators find small Clickora traces on websites, certificates and file details.";
                return;
            }
            var sb = new System.Text.StringBuilder("<b>CLICKORA TRAIL</b>   ");
            foreach (string id in cs.FoundClues) sb.Append(HealthFiles.PC.ClickoraClues.Describe(id)).Append(".   ");
            loupeText.text = sb.ToString();
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            RefreshTrailPill();
            finishWarned = false;
            hoveredCard = null;
            RefreshVisualState();
            RefreshLoupe();
            SoundManager.Instance?.Play("paper_rustle", 0.7f);
        }

        public void Close()
        {
            CancelDrag();
            hoveredCard = null;
            gameObject.SetActive(false);
        }

        private void PressFinish()
        {
            int missing = FinalDayData.Connections.Length - completed.Count;
            if (missing > 0 && !finishWarned)
            {
                finishWarned = true;
                SetStatus($"<color=#9E1B24><b>{missing} connection(s) still missing.</b></color> Missing links lower the ending. Press <b>\"Move on anyway\"</b> to continue.");
                if (finishLabel != null) finishLabel.text = "Move on anyway  →";
                return;
            }
            Close();
            OnFinished?.Invoke();
        }

        // ------------------------------------------------------------------ interaction

        internal void SelectTopic(string key)
        {
            if (!plaques.ContainsKey(key)) return;
            activeKey = key;
            FinalDayData.Connection c = GetConnection(key);
            if (c != null)
            {
                int have = linkedByTopic[key].Count;
                statusText = completed.Contains(key)
                    ? $"<color=#1C5E4A><b>✓ {c.Key} · {c.Title.ToUpperInvariant()} PROVED:</b></color> {c.Proves}"
                    : $"<b>{c.Key} · {c.Title.ToUpperInvariant()}</b> ({have}/{c.Cards.Length}) — click the evidence cards that prove: <i>\"{c.Proves}\"</i>";
            }
            SoundManager.Instance?.Play("ui_click", 0.45f);
            RefreshVisualState();
            RefreshLoupe();
        }

        internal void HoverCard(BoardCard card)
        {
            hoveredCard = card;
            RefreshLoupe();
        }

        internal void UnhoverCard(BoardCard card)
        {
            if (hoveredCard == card)
            {
                hoveredCard = null;
                RefreshLoupe();
            }
        }

        internal void CardClicked(BoardCard card)
        {
            if (!card.Collected)
            {
                SetStatus("<color=#9E1B24><b>Missing file:</b></color> This card was never collected earlier this week.");
                SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                return;
            }

            // Clicking an already-filed card focuses its topic so the player can inspect its red strings
            if (!string.IsNullOrEmpty(card.FiledKey))
            {
                SelectTopic(card.FiledKey);
                return;
            }

            // If active topic is already complete, auto-select the first unfinished topic
            if (string.IsNullOrEmpty(activeKey) || completed.Contains(activeKey))
            {
                string next = FindNextOpenTopic();
                if (next != null) activeKey = next;
                else
                {
                    SetStatus("<color=#1C5E4A><b>All 4 connections are complete!</b></color> Press <b>Board done →</b> to continue.");
                    return;
                }
            }

            TryAssignCardToTopic(card, activeKey);
        }

        // Drag from a Topic Plaque to a Card
        private void BeginDragFromTopic(TopicPlaque plaque)
        {
            SelectTopic(plaque.Key);
            dragTopic = plaque;
            dragCard = null;
            dragLine.gameObject.SetActive(true);
            dragLine.SetAsLastSibling();
            dragLineImage.color = new Color(0.78f, 0.09f, 0.11f, 0.90f);
        }

        // Drag from a Card to a Topic Plaque (or to another Card)
        internal void BeginDragFromCard(BoardCard card)
        {
            if (!card.Collected || !string.IsNullOrEmpty(card.FiledKey)) return;
            dragCard = card;
            dragTopic = null;
            dragLine.gameObject.SetActive(true);
            dragLine.SetAsLastSibling();
            dragLineImage.color = new Color(0.78f, 0.09f, 0.11f, 0.90f);
        }

        internal void UpdateDrag(PointerEventData e)
        {
            Vector2 start;
            if (dragTopic != null) start = dragTopic.PinPosition;
            else if (dragCard != null) start = dragCard.PinPosition;
            else return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(cork, e.position, e.pressEventCamera, out Vector2 local))
                PlaceLine(dragLine, start, local, 3.5f);
        }

        internal void EndDrag(PointerEventData e)
        {
            TopicPlaque fromTopic = dragTopic;
            BoardCard fromCard = dragCard;
            CancelDrag();

            GameObject hit = e.pointerCurrentRaycast.gameObject;
            if (hit == null) return;

            if (fromTopic != null)
            {
                BoardCard targetCard = hit.GetComponentInParent<BoardCard>();
                if (targetCard != null)
                {
                    if (!targetCard.Collected)
                    {
                        SetStatus("<color=#9E1B24><b>Missing file:</b></color> This card was never collected this week.");
                        SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                        return;
                    }
                    if (string.IsNullOrEmpty(targetCard.FiledKey))
                        TryAssignCardToTopic(targetCard, fromTopic.Key);
                }
                return;
            }

            if (fromCard != null)
            {
                TopicPlaque targetTopic = hit.GetComponentInParent<TopicPlaque>();
                if (targetTopic != null)
                {
                    activeKey = targetTopic.Key;
                    TryAssignCardToTopic(fromCard, targetTopic.Key);
                    return;
                }

                // Classic fallback: dragging Card -> Card also works!
                BoardCard targetCard = hit.GetComponentInParent<BoardCard>();
                if (targetCard != null && targetCard != fromCard)
                {
                    if (!targetCard.Collected)
                    {
                        SetStatus("<color=#9E1B24><b>Missing file:</b></color> That card was never collected this week.");
                        SoundManager.Instance?.Play("wrong_buzz", 0.35f);
                        return;
                    }
                    TryPairCards(fromCard, targetCard);
                }
            }
        }

        private void CancelDrag()
        {
            dragCard = null;
            dragTopic = null;
            if (dragLine != null) dragLine.gameObject.SetActive(false);
        }

        private void TryPairCards(BoardCard a, BoardCard b)
        {
            FinalDayData.Connection ca = FinalDayData.ConnectionOf(a.Id);
            FinalDayData.Connection cb = FinalDayData.ConnectionOf(b.Id);
            if (ca != null && ca == cb)
            {
                activeKey = ca.Key;
                if (string.IsNullOrEmpty(a.FiledKey)) TryAssignCardToTopic(a, ca.Key);
                if (string.IsNullOrEmpty(b.FiledKey)) TryAssignCardToTopic(b, ca.Key);
                return;
            }

            WrongLinks++;
            string reason = WrongPairReason(a, b, ca, cb);
            SetStatus("<color=#9E1B24><b>Snap!</b></color>  " + reason);
            StartCoroutine(SnapBack(a.PinPosition, b.PinPosition));
            a.Shake();
            b.Shake();
            SoundManager.Instance?.Play("wrong_buzz", 0.55f);
            OnWrongLink?.Invoke(reason);
        }

        private void TryAssignCardToTopic(BoardCard card, string topicKey)
        {
            if (card == null || !plaques.TryGetValue(topicKey, out TopicPlaque plaque)) return;
            if (!string.IsNullOrEmpty(card.FiledKey)) return;

            FinalDayData.Connection targetConn = GetConnection(topicKey);
            FinalDayData.Connection cardConn = FinalDayData.ConnectionOf(card.Id);

            if (cardConn == null || cardConn != targetConn)
            {
                WrongLinks++;
                string reason = WrongTopicReason(card, targetConn, cardConn);
                SetStatus("<color=#9E1B24><b>Snap!</b></color>  " + reason);
                StartCoroutine(SnapBack(plaque.PinPosition, card.PinPosition));
                card.Shake();
                SoundManager.Instance?.Play("wrong_buzz", 0.55f);
                OnWrongLink?.Invoke(reason);
                return;
            }

            // Correct match!
            List<string> list = linkedByTopic[topicKey];
            if (!list.Contains(card.Id))
            {
                // Sync strings to 3D corkboard between already-linked cards in this group
                foreach (string otherId in list)
                    EvidenceBoardVisual.Instance?.LinkEvidenceCards(otherId, card.Id);

                list.Add(card.Id);
            }

            card.MarkFiled(topicKey);
            YarnCurve curve = CreateCurvedYarn(plaque.PinPosition, card.PinPosition);
            yarnByTopic[topicKey].Add(curve);
            SoundManager.Instance?.Play("ui_click", 0.8f);

            if (!completed.Contains(topicKey) && list.Count >= targetConn.Cards.Length)
            {
                completed.Add(topicKey);
                SetStatus($"<color=#1C5E4A><b>✓ {targetConn.Key} · {targetConn.Title.ToUpperInvariant()} PROVED:</b></color> {targetConn.Proves}");
                SoundManager.Instance?.Play("evidence_unlock", 0.85f);
                if (topicKey == "D") StartCoroutine(ClickoraReveal());

                // Smoothly jump focus to the next unfinished topic
                string nextOpen = FindNextOpenTopic();
                if (nextOpen != null) activeKey = nextOpen;

                RefreshVisualState();
                RefreshLoupe();
                OnConnectionCompleted?.Invoke(topicKey);
            }
            else
            {
                int remaining = targetConn.Cards.Length - list.Count;
                SetStatus($"<color=#1C5E4A><b>Pinned to {targetConn.Key} · {targetConn.Title}:</b></color> {card.Title}. <b>{remaining} more card{(remaining > 1 ? "s" : "")}</b> needed for this topic.");
                RefreshVisualState();
                RefreshLoupe();
            }
        }

        private static string WrongTopicReason(BoardCard card, FinalDayData.Connection target, FinalDayData.Connection actual)
        {
            if (actual == null)
            {
                switch (card.Id)
                {
                    case "blog_unverified": return "The anonymous blog is already stamped Unverified — background clue only. Look at who profits from it instead.";
                    case "fake_engagement": return "The bot comments answered Sofia's \"millions\" on Wednesday — background clue, not one of the 4 final links.";
                    case "letter_alex":     return "Alex's letter opened Case 01, but it is his opinion, not proof for the final board.";
                    case "portal_verified": return "The verified portal address helped Daniel find the official page — the clinical guidance itself is the proof.";
                    default:                return $"\"{card.Title}\" is a background file and stays unlinked.";
                }
            }
            return $"Not {target.Title}: \"{card.Title}\" proves a different topic ({FinalDayData.Shows(card.Id)}).";
        }

        private static string WrongPairReason(BoardCard a, BoardCard b, FinalDayData.Connection ca, FinalDayData.Connection cb)
        {
            BoardCard loose = ca == null ? a : (cb == null ? b : null);
            if (loose != null) return WrongTopicReason(loose, ca ?? cb, null);
            return $"Not the same story: \"{FinalDayData.Shows(a.Id)}\" and \"{FinalDayData.Shows(b.Id)}\" prove different things.";
        }

        private string FindNextOpenTopic()
        {
            foreach (FinalDayData.Connection c in FinalDayData.Connections)
            {
                if (!completed.Contains(c.Key)) return c.Key;
            }
            return null;
        }

        private static FinalDayData.Connection GetConnection(string key)
        {
            foreach (FinalDayData.Connection c in FinalDayData.Connections)
                if (c.Key == key) return c;
            return null;
        }

        // ------------------------------------------------------------------ visual refresh & yarn

        private YarnCurve CreateCurvedYarn(Vector2 start, Vector2 end)
        {
            YarnCurve curve = new YarnCurve();
            const int segments = 10;
            Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -18f);
            Vector2 prev = start;

            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                float u = 1f - t;
                Vector2 pt = (u * u) * start + (2f * u * t) * mid + (t * t) * end;

                RectTransform seg = CaseUI.MakePanel(stringLayer, "YarnSeg", YarnActive, false);
                seg.pivot = new Vector2(0f, 0.5f);
                seg.anchorMin = seg.anchorMax = new Vector2(0.5f, 0.5f);
                PlaceLine(seg, prev, pt, 3.2f);
                curve.Segments.Add(seg);
                curve.Images.Add(seg.GetComponent<Image>());
                prev = pt;
            }
            return curve;
        }

        private void RefreshVisualState()
        {
            if (progressPillText != null)
                progressPillText.text = $"<b>{completed.Count} / {FinalDayData.Connections.Length} PROVED</b>";

            // Update 4 Topic Plaques (Active Burgundy / Waiting Parchment / Completed Emerald)
            foreach (FinalDayData.Connection c in FinalDayData.Connections)
            {
                if (!plaques.TryGetValue(c.Key, out TopicPlaque p)) continue;
                int linkedCount = linkedByTopic.TryGetValue(c.Key, out List<string> lst) ? lst.Count : 0;
                int missingFiles = 0;
                foreach (string id in c.Cards)
                    if (cards.TryGetValue(id, out BoardCard bc) && !bc.Collected) missingFiles++;

                p.Refresh(
                    isActive: c.Key == activeKey,
                    isDone: completed.Contains(c.Key),
                    linkedCount: linkedCount,
                    totalCount: c.Cards.Length,
                    missingFiles: missingFiles);
            }

            // Update behind-card yarn opacity/thickness so only active topic yarn stands out brightly
            foreach (var kvp in yarnByTopic)
            {
                bool isAct = kvp.Key == activeKey;
                Color col = isAct ? YarnActive : YarnInactive;
                float thickness = isAct ? 3.2f : 2.0f;
                foreach (YarnCurve curve in kvp.Value)
                {
                    for (int i = 0; i < curve.Segments.Count; i++)
                    {
                        curve.Images[i].color = col;
                        Vector2 sd = curve.Segments[i].sizeDelta;
                        curve.Segments[i].sizeDelta = new Vector2(sd.x, thickness);
                    }
                }
            }

            // Highlight filed cards belonging to the active topic
            foreach (BoardCard card in cards.Values)
            {
                card.SetActiveTopicHighlight(!string.IsNullOrEmpty(card.FiledKey) && card.FiledKey == activeKey);
            }

            if (finishLabel != null && (!finishWarned || completed.Count == FinalDayData.Connections.Length))
            {
                finishWarned = false;
                finishLabel.text = "Board done  →";
            }
        }

        private void SetStatus(string text)
        {
            statusText = text;
            RefreshLoupe();
        }

        private void RefreshLoupe()
        {
            if (loupeText == null) return;
            if (hoveredCard != null)
            {
                if (!hoveredCard.Collected)
                {
                    loupeText.text = $"<b>[{hoveredCard.OwnerTag}] {hoveredCard.Title}:</b>  <i>Not in your files (missed earlier this week).</i>";
                }
                else
                {
                    string filedBadge = string.IsNullOrEmpty(hoveredCard.FiledKey)
                        ? ""
                        : $"  <color=#1C5E4A><b>[✓ Linked to {hoveredCard.FiledKey}]</b></color>";
                    loupeText.text = $"<color={hoveredCard.OwnerHex}><b>[{hoveredCard.OwnerTag}]</b></color>  <b>{hoveredCard.Title}:</b>  {FinalDayData.Shows(hoveredCard.Id)}{filedBadge}";
                }
            }
            else
            {
                loupeText.text = statusText;
            }
        }

        private IEnumerator SnapBack(Vector2 from, Vector2 to)
        {
            RectTransform line = CaseUI.MakePanel(cork, "SnapString", new Color(0.85f, 0.14f, 0.14f, 0.92f), false);
            line.pivot = new Vector2(0f, 0.5f);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            line.SetAsLastSibling();
            Image img = line.GetComponent<Image>();
            float t = 0f;
            while (t < 0.42f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.42f);
                Vector2 end = Vector2.Lerp(to, from, k * k);
                PlaceLine(line, from, end, 3.6f);
                img.color = new Color(0.85f, 0.14f, 0.14f, 0.92f * (1f - k));
                yield return null;
            }
            Destroy(line.gameObject);
        }

        private IEnumerator ClickoraReveal()
        {
            yield return new WaitForSecondsRealtime(0.35f);
            foreach (string id in FinalDayData.ClickoraCards)
            {
                if (cards.TryGetValue(id, out BoardCard c)) c.HighlightClickora();
            }
            clickoraBanner.SetActive(true);
            clickoraBanner.transform.SetAsLastSibling();
            RectTransform rt = clickoraBanner.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                float s = Mathf.Lerp(1.55f, 1f, Mathf.SmoothStep(0f, 1f, t / 0.55f));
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
            line.sizeDelta = new Vector2(d.magnitude + 0.6f, thickness);
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        // ------------------------------------------------------------------ left topic plaque

        private sealed class TopicPlaque : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public string Key { get; private set; }
            public Vector2 PinPosition => rt.anchoredPosition + new Vector2(PlaqueW * 0.5f, 0f);

            private FinalBoardPanel owner;
            private RectTransform rt;
            private Image borderImg;
            private Image bgImg;
            private Image badgeImg;
            private Text badgeText;
            private Text titleText;
            private Text bodyText;
            private Text doneBadgeText;
            private Image pinImg;
            private readonly List<Image> pipImages = new List<Image>();
            private Sprite crimsonPin;
            private Sprite brassPin;
            private string baseProves;

            public static TopicPlaque Create(
                FinalBoardPanel owner,
                RectTransform parent,
                FinalDayData.Connection conn,
                Vector2 pos,
                Sprite crimsonPin,
                Sprite brassPin,
                Sprite pipSprite)
            {
                RectTransform border = CaseUI.MakePanel(parent, "Topic_" + conn.Key, GoldBrass);
                border.anchorMin = border.anchorMax = new Vector2(0.5f, 0.5f);
                border.sizeDelta = new Vector2(PlaqueW, PlaqueH);
                border.anchoredPosition = pos;

                Shadow sh = border.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.16f, 0.09f, 0.03f, 0.36f);
                sh.effectDistance = new Vector2(2f, -3f);

                TopicPlaque plaque = border.gameObject.AddComponent<TopicPlaque>();
                plaque.owner = owner;
                plaque.Key = conn.Key;
                plaque.rt = border;
                plaque.borderImg = border.GetComponent<Image>();
                plaque.crimsonPin = crimsonPin;
                plaque.brassPin = brassPin;
                plaque.baseProves = conn.Proves;

                RectTransform bg = CaseUI.MakePanel(border, "Bg", ParchmentWait, false);
                CaseUI.Fill(bg, 2.5f);
                plaque.bgImg = bg.GetComponent<Image>();

                // Letter Medallion (A / B / C / D)
                RectTransform badge = CaseUI.MakePanel(bg, "LetterBadge", Burgundy, false);
                badge.anchorMin = badge.anchorMax = new Vector2(0f, 1f);
                badge.pivot = new Vector2(0f, 1f);
                badge.sizeDelta = new Vector2(24f, 24f);
                badge.anchoredPosition = new Vector2(10f, -10f);
                plaque.badgeImg = badge.GetComponent<Image>();

                plaque.badgeText = CaseUI.MakeText(badge, $"<b>{conn.Key}</b>", 13, Color.white, TextAnchor.MiddleCenter);
                CaseUI.Fill(plaque.badgeText.rectTransform);

                // Topic Title
                plaque.titleText = CaseUI.MakeText(bg, $"<b>{conn.Title.ToUpperInvariant()}</b>", 13, InkDark, TextAnchor.MiddleLeft);
                RectTransform trt = plaque.titleText.rectTransform;
                trt.anchorMin = new Vector2(0f, 1f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.pivot = new Vector2(0f, 1f);
                trt.sizeDelta = new Vector2(-106f, 24f);
                trt.anchoredPosition = new Vector2(40f, -10f);

                // Progress Pips (top-right)
                RectTransform pipRow = CaseUI.MakeEmpty(bg, "Pips");
                pipRow.anchorMin = pipRow.anchorMax = new Vector2(1f, 1f);
                pipRow.pivot = new Vector2(1f, 1f);
                pipRow.sizeDelta = new Vector2(62f, 24f);
                pipRow.anchoredPosition = new Vector2(-10f, -10f);

                for (int i = 0; i < conn.Cards.Length; i++)
                {
                    GameObject pGo = new GameObject("Pip_" + i, typeof(RectTransform));
                    pGo.transform.SetParent(pipRow, false);
                    RectTransform prt = pGo.GetComponent<RectTransform>();
                    prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
                    prt.pivot = new Vector2(1f, 0.5f);
                    prt.sizeDelta = new Vector2(10f, 10f);
                    prt.anchoredPosition = new Vector2(-(conn.Cards.Length - 1 - i) * 14f, 0f);
                    Image img = pGo.AddComponent<Image>();
                    img.sprite = pipSprite;
                    img.raycastTarget = false;
                    plaque.pipImages.Add(img);
                }

                // Completed "✓ OK" label (replaces pips when done)
                plaque.doneBadgeText = CaseUI.MakeText(pipRow, "<b>✓ OK</b>", 12, GoldGlow, TextAnchor.MiddleRight);
                CaseUI.Fill(plaque.doneBadgeText.rectTransform);
                plaque.doneBadgeText.gameObject.SetActive(false);

                // Prompt sentence
                plaque.bodyText = CaseUI.MakeText(bg, conn.Proves, 12, InkSubtle, TextAnchor.UpperLeft);
                RectTransform brt = plaque.bodyText.rectTransform;
                brt.anchorMin = new Vector2(0f, 0f);
                brt.anchorMax = new Vector2(1f, 1f);
                brt.offsetMin = new Vector2(10f, 8f);
                brt.offsetMax = new Vector2(-14f, -40f);

                // Glossy pushpin on right center edge (exact red yarn anchor)
                GameObject pinGo = new GameObject("PlaquePin", typeof(RectTransform));
                pinGo.transform.SetParent(border, false);
                RectTransform pinRt = pinGo.GetComponent<RectTransform>();
                pinRt.anchorMin = pinRt.anchorMax = new Vector2(1f, 0.5f);
                pinRt.sizeDelta = new Vector2(16f, 16f);
                pinRt.anchoredPosition = Vector2.zero;
                plaque.pinImg = pinGo.AddComponent<Image>();
                plaque.pinImg.sprite = crimsonPin;
                plaque.pinImg.raycastTarget = false;

                return plaque;
            }

            public void Refresh(bool isActive, bool isDone, int linkedCount, int totalCount, int missingFiles)
            {
                if (isDone)
                {
                    borderImg.color = isActive ? GoldGlow : GoldBrass;
                    bgImg.color = ForestEmerald;
                    badgeImg.color = GoldBrass;
                    badgeText.color = new Color(0.11f, 0.07f, 0.04f, 1f);
                    titleText.color = new Color(0.985f, 0.969f, 0.941f, 1f);
                    bodyText.color = new Color(0.90f, 0.95f, 0.92f, 0.94f);
                    pinImg.sprite = brassPin;
                }
                else if (isActive)
                {
                    borderImg.color = GoldGlow;
                    bgImg.color = Burgundy;
                    badgeImg.color = GoldGlow;
                    badgeText.color = new Color(0.25f, 0.07f, 0.11f, 1f);
                    titleText.color = new Color(0.985f, 0.949f, 0.894f, 1f);
                    bodyText.color = new Color(0.94f, 0.88f, 0.80f, 0.95f);
                    pinImg.sprite = crimsonPin;
                }
                else
                {
                    borderImg.color = new Color(0.541f, 0.427f, 0.259f, 1f); // #8A6D42 warm brass-oak
                    bgImg.color = ParchmentWait;
                    badgeImg.color = Burgundy;
                    badgeText.color = new Color(0.985f, 0.949f, 0.894f, 1f);
                    titleText.color = InkDark;
                    bodyText.color = InkSubtle;
                    pinImg.sprite = crimsonPin;
                }

                doneBadgeText.gameObject.SetActive(isDone);
                for (int i = 0; i < pipImages.Count; i++)
                {
                    pipImages[i].gameObject.SetActive(!isDone);
                    bool filled = i < linkedCount;
                    if (isActive)
                        pipImages[i].color = filled ? GoldGlow : new Color(0.94f, 0.82f, 0.56f, 0.36f);
                    else
                        pipImages[i].color = filled ? Burgundy : new Color(0.55f, 0.48f, 0.41f, 0.42f);
                }

                bodyText.text = (missingFiles > 0 && !isDone)
                    ? baseProves + $"\n<color=#C62828><i>({missingFiles} file missing)</i></color>"
                    : baseProves;
            }

            public void OnPointerClick(PointerEventData e) => owner.SelectTopic(Key);
            public void OnBeginDrag(PointerEventData e) => owner.BeginDragFromTopic(this);
            public void OnDrag(PointerEventData e) => owner.UpdateDrag(e);
            public void OnEndDrag(PointerEventData e) => owner.EndDrag(e);
        }

        // ------------------------------------------------------------------ evidence card

        public sealed class BoardCard : MonoBehaviour,
            IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
            IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public string Id { get; private set; }
            public string Title { get; private set; }
            public string OwnerTag { get; private set; }
            public string OwnerHex { get; private set; }
            public bool Collected { get; private set; }
            public string FiledKey { get; private set; }
            public Vector2 PinPosition => rt.anchoredPosition + Rotate(new Vector2(0f, CardH * 0.5f - 10f), rt.localEulerAngles.z);

            private FinalBoardPanel owner;
            private RectTransform rt;
            private Image borderImg;
            private Image paperImg;
            private Image pinImg;
            private GameObject filedPill;
            private Text filedPillText;
            private Text titleText;
            private Text showsText;
            private Sprite brassPin;
            private float restTilt;
            private Vector2 restPos;

            public static BoardCard Create(
                FinalBoardPanel owner,
                RectTransform parent,
                string id,
                Vector2 pos,
                float tilt,
                bool collected,
                Sprite crimsonPin,
                Sprite brassPin)
            {
                EvidenceItem def = EvidenceManager.Instance != null ? EvidenceManager.Instance.GetDefinition(id) : null;
                string title = def != null ? def.title : id;
                string ownerTag = def != null && !string.IsNullOrEmpty(def.caseOwner) ? def.caseOwner.ToUpperInvariant() : "CLUE";
                Color ownerCol = GetOwnerColor(ownerTag, out string ownerHex);

                RectTransform border = CaseUI.MakePanel(parent, "Card_" + id, new Color(0.39f, 0.12f, 0.17f, 0.22f));
                border.anchorMin = border.anchorMax = new Vector2(0.5f, 0.5f);
                border.sizeDelta = new Vector2(CardW, CardH);
                border.anchoredPosition = pos;
                border.localRotation = Quaternion.Euler(0f, 0f, tilt);

                Shadow sh = border.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.18f, 0.10f, 0.03f, 0.34f);
                sh.effectDistance = new Vector2(2f, -3f);

                BoardCard card = border.gameObject.AddComponent<BoardCard>();
                card.owner = owner;
                card.rt = border;
                card.Id = id;
                card.Title = title;
                card.OwnerTag = ownerTag;
                card.OwnerHex = ownerHex;
                card.Collected = collected;
                card.borderImg = border.GetComponent<Image>();
                card.brassPin = brassPin;
                card.restTilt = tilt;
                card.restPos = pos;

                Color paperCol = collected ? ParchmentFresh : new Color(0.75f, 0.72f, 0.67f, 1f);
                RectTransform paper = CaseUI.MakePanel(border, "Paper", paperCol, false);
                CaseUI.Fill(paper, 2f);
                card.paperImg = paper.GetComponent<Image>();

                // Glossy round pushpin at top-center
                GameObject pinGo = new GameObject("Pin", typeof(RectTransform));
                pinGo.transform.SetParent(border, false);
                RectTransform prt = pinGo.GetComponent<RectTransform>();
                prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
                prt.sizeDelta = new Vector2(15f, 15f);
                prt.anchoredPosition = new Vector2(0f, -10f);
                card.pinImg = pinGo.AddComponent<Image>();
                card.pinImg.sprite = collected ? crimsonPin : brassPin;
                card.pinImg.raycastTarget = false;

                // Owner Tag Pill (top-left, below pin)
                RectTransform tagPill = CaseUI.MakePanel(paper, "OwnerPill", collected ? ownerCol : new Color(0.45f, 0.43f, 0.40f, 1f), false);
                tagPill.anchorMin = tagPill.anchorMax = new Vector2(0f, 1f);
                tagPill.pivot = new Vector2(0f, 1f);
                tagPill.sizeDelta = new Vector2(62f, 17f);
                tagPill.anchoredPosition = new Vector2(8f, -20f);
                Text tagTxt = CaseUI.MakeText(tagPill, $"<b>{ownerTag}</b>", 10, new Color(0.985f, 0.96f, 0.92f, 1f), TextAnchor.MiddleCenter);
                CaseUI.Fill(tagTxt.rectTransform);

                // Filed Badge ("✓ A", top-right, hidden until linked)
                RectTransform fPill = CaseUI.MakePanel(paper, "FiledPill", ForestEmerald, false);
                fPill.anchorMin = fPill.anchorMax = new Vector2(1f, 1f);
                fPill.pivot = new Vector2(1f, 1f);
                fPill.sizeDelta = new Vector2(36f, 17f);
                fPill.anchoredPosition = new Vector2(-8f, -20f);
                card.filedPillText = CaseUI.MakeText(fPill, "<b>✓ A</b>", 10, new Color(0.985f, 0.96f, 0.92f, 1f), TextAnchor.MiddleCenter);
                CaseUI.Fill(card.filedPillText.rectTransform);
                card.filedPill = fPill.gameObject;
                card.filedPill.SetActive(false);

                // Crisp Bold Card Title
                // less text on the board. A card shows its title big and clear; what it proves appears in the
                // Case Loupe when you hover it.
                card.titleText = CaseUI.MakeText(paper, $"<b>{title}</b>", 15, InkDark, TextAnchor.MiddleCenter);
                RectTransform trt = card.titleText.rectTransform;
                trt.anchorMin = new Vector2(0f, 0f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.offsetMin = new Vector2(10f, 22f);
                trt.offsetMax = new Vector2(-10f, -40f);
                card.titleText.resizeTextForBestFit = true;
                card.titleText.resizeTextMinSize = 11;
                card.titleText.resizeTextMaxSize = 16;

                string shows = collected ? "<i>hover to read</i>" : "<i>Not in your files.</i>";
                card.showsText = CaseUI.MakeText(paper, shows, 10, InkSubtle, TextAnchor.LowerCenter);
                RectTransform srt = card.showsText.rectTransform;
                srt.anchorMin = new Vector2(0f, 0f);
                srt.anchorMax = new Vector2(1f, 0f);
                srt.pivot = new Vector2(0.5f, 0f);
                srt.sizeDelta = new Vector2(-12f, 18f);
                srt.anchoredPosition = new Vector2(0f, 5f);

                return card;
            }

            private static Color GetOwnerColor(string ownerTag, out string hex)
            {
                switch (ownerTag)
                {
                    case "ALEX":   hex = "#631F2C"; return new Color(0.388f, 0.122f, 0.173f, 1f);
                    case "SOFIA":  hex = "#3B1F57"; return new Color(0.231f, 0.122f, 0.341f, 1f);
                    case "DANIEL": hex = "#1A4566"; return new Color(0.102f, 0.271f, 0.400f, 1f);
                    case "LUCA":   hex = "#1C5E4A"; return new Color(0.110f, 0.369f, 0.290f, 1f);
                    case "MARTA":  hex = "#7A451A"; return new Color(0.478f, 0.271f, 0.102f, 1f);
                    default:       hex = "#2E3842"; return new Color(0.180f, 0.220f, 0.259f, 1f);
                }
            }

            public void MarkFiled(string key)
            {
                FiledKey = key;
                // 100% solid opaque muted archival stock (no muddy transparency!)
                paperImg.color = ParchmentFiled;
                pinImg.sprite = brassPin;
                titleText.color = InkFiled;
                showsText.color = new Color(0.42f, 0.37f, 0.34f, 1f);
                filedPillText.text = $"<b>✓ {key}</b>";
                filedPill.SetActive(true);
                borderImg.color = new Color(ForestEmerald.r, ForestEmerald.g, ForestEmerald.b, 0.55f);
            }

            public void SetActiveTopicHighlight(bool highlight)
            {
                if (!Collected) return;
                if (highlight)
                    borderImg.color = GoldGlow;
                else if (!string.IsNullOrEmpty(FiledKey))
                    borderImg.color = new Color(ForestEmerald.r, ForestEmerald.g, ForestEmerald.b, 0.55f);
                else
                    borderImg.color = new Color(0.39f, 0.12f, 0.17f, 0.22f);
            }

            public void HighlightClickora()
            {
                if (showsText != null && FinalDayData.Shows(Id).Contains("Clickora"))
                    showsText.text = "<color=#B71C1C><b><size=12>CLICKORA</size></b></color>";
                if (isActiveAndEnabled) StartCoroutine(Pulse());
            }

            public void Shake()
            {
                if (isActiveAndEnabled) StartCoroutine(ShakeRoutine());
            }

            private IEnumerator Pulse()
            {
                float t = 0f;
                while (t < 1.0f)
                {
                    t += Time.unscaledDeltaTime;
                    float s = 1f + Mathf.Sin(t * Mathf.PI * 3f) * 0.06f * (1f - t);
                    rt.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                rt.localScale = Vector3.one;
            }

            private IEnumerator ShakeRoutine()
            {
                float t = 0f;
                while (t < 0.30f)
                {
                    t += Time.unscaledDeltaTime;
                    rt.anchoredPosition = restPos + new Vector2(Mathf.Sin(t * 62f) * 6.5f * (1f - t / 0.30f), 0f);
                    yield return null;
                }
                rt.anchoredPosition = restPos;
            }

            public void OnPointerEnter(PointerEventData e)
            {
                if (Collected && string.IsNullOrEmpty(FiledKey))
                    borderImg.color = GoldBrass;
                rt.localScale = new Vector3(1.03f, 1.03f, 1f);
                rt.SetAsLastSibling();
                owner.HoverCard(this);
            }

            public void OnPointerExit(PointerEventData e)
            {
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.Euler(0f, 0f, restTilt);
                SetActiveTopicHighlight(!string.IsNullOrEmpty(FiledKey) && FiledKey == owner.activeKey);
                owner.UnhoverCard(this);
            }

            public void OnPointerClick(PointerEventData e) => owner.CardClicked(this);
            public void OnBeginDrag(PointerEventData e) => owner.BeginDragFromCard(this);
            public void OnDrag(PointerEventData e) => owner.UpdateDrag(e);
            public void OnEndDrag(PointerEventData e) => owner.EndDrag(e);

            private static Vector2 Rotate(Vector2 v, float degrees)
            {
                float rad = degrees * Mathf.Deg2Rad;
                float c = Mathf.Cos(rad);
                float s = Mathf.Sin(rad);
                return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
            }
        }
    }
}
