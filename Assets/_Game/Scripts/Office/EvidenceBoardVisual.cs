using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// WP2: Detective Cork Evidence Board with:
    /// - Central 'VITAPULSE — CASE ZERO' investigation hub pinned from Day 1
    /// - Crisp WorldSpace readable 3D Evidence Cards with red pushpins as clues are collected
    /// - Taut 3D Red Detective Yarn Strings connecting every collected clue's pin to the central hub!
    /// </summary>
    public class EvidenceBoardVisual : MonoBehaviour
    {
        public static EvidenceBoardVisual Instance { get; private set; }

        // Board native front is -Z (rotated -90 around Y on left wall so -Z faces +X into the room)
        private static readonly Vector3 HubPinLocalPos = new Vector3(0f, 0.56f, -0.068f);

        [SerializeField] private Vector3[] pinSlots =
        {
            new Vector3(-0.52f, 0.86f, -0.055f),
            new Vector3( 0.52f, 0.86f, -0.055f),
            new Vector3(-0.56f, 0.54f, -0.055f),
            new Vector3( 0.56f, 0.54f, -0.055f),
            new Vector3(-0.46f, 0.24f, -0.055f),
            new Vector3( 0.00f, 0.22f, -0.055f),
            new Vector3( 0.46f, 0.24f, -0.055f),
            new Vector3( 0.00f, 0.88f, -0.055f)
        };

        private readonly HashSet<string> pinnedIds = new HashSet<string>();
        private readonly Dictionary<string, Vector3> cardPinPositions = new Dictionary<string, Vector3>();
        private readonly HashSet<string> linkedPairs = new HashSet<string>();
        private int nextSlot;
        private Font uiFont;
        private Shader litShader;
        private bool photocopyPinned;

        private void Awake()
        {
            Instance = this;
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        }

        private void Start()
        {
            PolishCorkboardSurface();
            SpawnCentralHubCard();
            SpawnLivedInCornerProps();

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
        }

        private void HandlePrinterJamCleared()
        {
            if (photocopyPinned) return;
            photocopyPinned = true;

            Texture2D tex = Resources.Load<Texture2D>("Textures/printer_photocopy_jam");
            if (tex == null) return;

            // Pin the rescued crumpled A4 photocopy casually tucked into the very bottom-right corner (barely takes space!)
            GameObject frame = new GameObject("Pinned_PhotocopySouvenir");
            frame.transform.SetParent(transform, false);
            frame.transform.localPosition = new Vector3(0.78f, 0.14f, -0.056f);
            frame.transform.localRotation = Quaternion.Euler(0f, 0f, -8.5f);

            GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paper.name = "A4PaperBacking";
            paper.transform.SetParent(frame.transform, false);
            paper.transform.localScale = new Vector3(0.17f, 0.23f, 0.007f);
            Destroy(paper.GetComponent<Collider>());
            Material pMat = new Material(litShader);
            if (pMat.HasProperty("_BaseColor")) pMat.SetColor("_BaseColor", new Color(0.95f, 0.94f, 0.90f));
            else pMat.color = new Color(0.95f, 0.94f, 0.90f);
            paper.GetComponent<Renderer>().material = pMat;

            GameObject canvasGo = new GameObject("PhotocopyCanvas");
            canvasGo.transform.SetParent(frame.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.005f);
            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(170f, 230f);
            crt.localScale = new Vector3(0.162f / 170f, 0.222f / 230f, 1f);

            GameObject imgGo = new GameObject("RawPhoto");
            imgGo.transform.SetParent(canvasGo.transform, false);
            RectTransform irt = imgGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;
            RawImage ri = imgGo.AddComponent<RawImage>();
            ri.texture = tex;
            ri.raycastTarget = false;

            // Red pushpin holding the photocopy souvenir!
            GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pin.name = "SouvenirPushPin";
            pin.transform.SetParent(frame.transform, false);
            pin.transform.localPosition = new Vector3(0f, 0.102f, -0.011f);
            pin.transform.localScale = new Vector3(0.020f, 0.020f, 0.015f);
            Destroy(pin.GetComponent<Collider>());
            Material pinMat = new Material(litShader);
            if (pinMat.HasProperty("_BaseColor")) pinMat.SetColor("_BaseColor", new Color(0.86f, 0.10f, 0.10f));
            else pinMat.color = new Color(0.86f, 0.10f, 0.10f);
            pin.GetComponent<Renderer>().material = pinMat;
        }

        private void PolishCorkboardSurface()
        {
            // Eliminate plastic specular glare with a rich matte fine-grain natural cork texture + warm walnut frame
            Texture2D corkTex = CreateNaturalMatteCorkTexture();
            Material matteCork = new Material(litShader);
            matteCork.mainTexture = corkTex;
            if (matteCork.HasProperty("_BaseMap")) matteCork.SetTexture("_BaseMap", corkTex);
            if (matteCork.HasProperty("_BaseColor")) matteCork.SetColor("_BaseColor", Color.white);
            if (matteCork.HasProperty("_Smoothness")) matteCork.SetFloat("_Smoothness", 0.03f);
            if (matteCork.HasProperty("_Glossiness")) matteCork.SetFloat("_Glossiness", 0.03f);
            if (matteCork.HasProperty("_Metallic")) matteCork.SetFloat("_Metallic", 0f);

            Material walnutFrame = new Material(litShader);
            if (walnutFrame.HasProperty("_BaseColor")) walnutFrame.SetColor("_BaseColor", new Color(0.24f, 0.16f, 0.11f));
            else walnutFrame.color = new Color(0.24f, 0.16f, 0.11f);
            if (walnutFrame.HasProperty("_Smoothness")) walnutFrame.SetFloat("_Smoothness", 0.18f);
            if (walnutFrame.HasProperty("_Metallic")) walnutFrame.SetFloat("_Metallic", 0.02f);

            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;
                if (mats.Length >= 2)
                {
                    mats[0] = walnutFrame;
                    mats[1] = matteCork;
                    r.sharedMaterials = mats;
                }
                else
                {
                    string rn = r.gameObject.name.ToLowerInvariant();
                    r.sharedMaterial = rn.Contains("frame") || rn.Contains("border") ? walnutFrame : matteCork;
                }
            }
        }

        private static Texture2D CreateNaturalMatteCorkTexture()
        {
            const int w = 512, h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[w * h];
            var rng = new System.Random(1204);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                    float n2 = Mathf.PerlinNoise(x * 0.22f + 13.7f, y * 0.22f + 7.3f);
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.09f;
                    float t = Mathf.Clamp01(n1 * 0.55f + n2 * 0.45f + grain);
                    // Organic warm natural cork palette (golden tan to rich toasted cork)
                    Color c = Color.Lerp(new Color(0.56f, 0.40f, 0.24f), new Color(0.76f, 0.61f, 0.42f), t);
                    if (rng.NextDouble() < 0.04) c *= 0.84f; // subtle dark cork pore fleck
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private void SpawnLivedInCornerProps()
        {
            // 1. Top-Left: Folded vintage monochrome Medora street map clipping with a brushed brass tack
            GameObject mapRoot = new GameObject("Pinned_MedoraMapCorner");
            mapRoot.transform.SetParent(transform, false);
            mapRoot.transform.localPosition = new Vector3(-0.79f, 0.90f, -0.054f);
            mapRoot.transform.localRotation = Quaternion.Euler(0f, 0f, 4.5f);

            GameObject mapBacking = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mapBacking.name = "MapPaper";
            mapBacking.transform.SetParent(mapRoot.transform, false);
            mapBacking.transform.localScale = new Vector3(0.20f, 0.21f, 0.005f);
            Destroy(mapBacking.GetComponent<Collider>());
            Texture2D mapTex = CreateMiniVintageMapTexture();
            Material mMat = new Material(litShader);
            mMat.mainTexture = mapTex;
            if (mMat.HasProperty("_BaseMap")) mMat.SetTexture("_BaseMap", mapTex);
            if (mMat.HasProperty("_BaseColor")) mMat.SetColor("_BaseColor", Color.white);
            if (mMat.HasProperty("_Smoothness")) mMat.SetFloat("_Smoothness", 0.04f);
            mapBacking.GetComponent<Renderer>().material = mMat;

            GameObject brassPin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            brassPin.name = "BrassTack";
            brassPin.transform.SetParent(mapRoot.transform, false);
            brassPin.transform.localPosition = new Vector3(0f, 0.085f, -0.009f);
            brassPin.transform.localScale = new Vector3(0.017f, 0.017f, 0.012f);
            Destroy(brassPin.GetComponent<Collider>());
            Material bMat = new Material(litShader);
            if (bMat.HasProperty("_BaseColor")) bMat.SetColor("_BaseColor", new Color(0.76f, 0.60f, 0.28f));
            if (bMat.HasProperty("_Metallic")) bMat.SetFloat("_Metallic", 0.55f);
            if (bMat.HasProperty("_Smoothness")) bMat.SetFloat("_Smoothness", 0.55f);
            brassPin.GetComponent<Renderer>().material = bMat;

            // 2. Bottom-Right: Cream paper memo slip held by two subtle masking-tape strips
            GameObject memoRoot = new GameObject("Pinned_CornerMemoSlip");
            memoRoot.transform.SetParent(transform, false);
            memoRoot.transform.localPosition = new Vector3(0.79f, 0.20f, -0.054f);
            memoRoot.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);

            GameObject memoPaper = GameObject.CreatePrimitive(PrimitiveType.Cube);
            memoPaper.name = "MemoPaper";
            memoPaper.transform.SetParent(memoRoot.transform, false);
            memoPaper.transform.localScale = new Vector3(0.17f, 0.16f, 0.005f);
            Destroy(memoPaper.GetComponent<Collider>());
            Material memoMat = new Material(litShader);
            if (memoMat.HasProperty("_BaseColor")) memoMat.SetColor("_BaseColor", new Color(0.95f, 0.92f, 0.82f));
            if (memoMat.HasProperty("_Smoothness")) memoMat.SetFloat("_Smoothness", 0.04f);
            memoPaper.GetComponent<Renderer>().material = memoMat;

            Material tapeMat = new Material(litShader);
            if (tapeMat.HasProperty("_BaseColor")) tapeMat.SetColor("_BaseColor", new Color(0.90f, 0.86f, 0.74f));
            if (tapeMat.HasProperty("_Smoothness")) tapeMat.SetFloat("_Smoothness", 0.08f);
            for (int t = 0; t < 2; t++)
            {
                GameObject tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tape.name = "MaskingTape_" + t;
                tape.transform.SetParent(memoRoot.transform, false);
                tape.transform.localPosition = new Vector3(t == 0 ? -0.062f : 0.062f, 0.072f, -0.004f);
                tape.transform.localRotation = Quaternion.Euler(0f, 0f, t == 0 ? 34f : -34f);
                tape.transform.localScale = new Vector3(0.055f, 0.018f, 0.002f);
                Destroy(tape.GetComponent<Collider>());
                tape.GetComponent<Renderer>().material = tapeMat;
            }
        }

        private static Texture2D CreateMiniVintageMapTexture()
        {
            const int s = 160;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color paper = new Color(0.92f, 0.89f, 0.82f);
            Color road  = new Color(0.42f, 0.39f, 0.36f);
            Color water = new Color(0.76f, 0.77f, 0.74f);
            Color[] px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    Color c = paper;
                    float river = Mathf.Sin(x * 0.045f) * 14f + 56f;
                    if (Mathf.Abs(y - river) < 8f) c = water;
                    else if ((x % 22 < 2 && y > 12 && y < s - 12) || (y % 26 < 2 && x > 10 && x < s - 10) ||
                             Mathf.Abs((x - y * 0.7f) - 24f) < 1.5f || Mathf.Abs((x + y * 0.5f) - 135f) < 1.5f)
                    {
                        c = road;
                    }
                    if (x < 6 || x > s - 7 || y < 6 || y > s - 7) c = Color.Lerp(paper, road, 0.25f);
                    px[y * s + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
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

            // Warm deep burgundy-wine matte header plaque matching our entire editorial palette!
            CreateReadableCard(
                "BoardHeaderBanner",
                new Vector3(0f, 1.02f, -0.053f),
                new Vector2(0.86f, 0.11f),
                new Color(0.388f, 0.122f, 0.173f),
                new Color(0.98f, 0.95f, 0.89f),
                "<b>•  VITAPULSE — CASE ZERO  •</b>",
                21,
                0f,
                addPin: false
            );

            // Central VitaPulse target card with warm matte archival card stock & red pushpin
            CreateReadableCard(
                "CentralHub_VitaPulse",
                new Vector3(0f, 0.56f, -0.055f),
                new Vector2(0.32f, 0.22f),
                new Color(0.96f, 0.94f, 0.88f),
                new Color(0.11f, 0.08f, 0.09f),
                "<color=#631F2C><b>TARGET APP</b></color>\n<b>VITAPULSE</b>\n<i>Claims vs. Facts</i>",
                26,
                -1.2f,
                addPin: true
            );
        }

        private void HandleEvidenceCollected(EvidenceItem item)
        {
            if (item == null || item.id == "manual_guide" || item.id == "practice_verified" || pinnedIds.Contains(item.id))
                return;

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
            CreateRedString(pinA, pinB, $"Link_{idA}_{idB}");
        }

        private void SpawnPinnedNote(EvidenceItem item)
        {
            if (pinSlots == null || pinSlots.Length == 0) return;
            Vector3 localPos;
            // Pin policy_42 and affiliate_link side by side on the top row (Day 1 continuity spec)
            if (item.id == "policy_42")
                localPos = new Vector3(-0.34f, 0.86f, -0.055f);
            else if (item.id == "affiliate_link")
                localPos = new Vector3(0.34f, 0.86f, -0.055f);
            else
            {
                localPos = pinSlots[nextSlot % pinSlots.Length];
                nextSlot++;
            }

            Color noteColor = item.caseOwner switch
            {
                "alex" => new Color(1.00f, 0.93f, 0.62f),
                "sofia" => new Color(0.80f, 0.92f, 1.00f),
                "daniel" => new Color(0.80f, 0.96f, 0.84f),
                _ => new Color(0.96f, 0.95f, 0.90f)
            };

            string ownerTag = string.IsNullOrEmpty(item.caseOwner) ? "CLUE" : item.caseOwner.ToUpperInvariant();
            string label = $"<color=#8C1A1A><b>[{ownerTag}]</b></color>\n<b>{item.title}</b>";

            Vector3 cardPinPos = CreateReadableCard(
                $"PinnedCard_{item.id}",
                localPos,
                new Vector2(0.34f, 0.21f),
                noteColor,
                new Color(0.12f, 0.13f, 0.16f),
                label,
                22,
                Random.Range(-4.5f, 4.5f),
                addPin: true
            );

            cardPinPositions[item.id] = cardPinPos;

            // Connect this clue's red pushpin to the central VitaPulse hub with taut 3D red detective yarn!
            CreateRedString(HubPinLocalPos, cardPinPos, $"String_{item.id}");
        }

        private Vector3 CreateReadableCard(
            string cardName,
            Vector3 localPos,
            Vector2 sizeMeters,
            Color bgColor,
            Color textColor,
            string textContent,
            int fontSize,
            float tiltDeg,
            bool addPin)
        {
            GameObject card = new GameObject(cardName);
            card.transform.SetParent(transform, false);
            card.transform.localPosition = localPos;
            card.transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);

            // Thin 3D cardstock backing
            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.name = "PaperMesh";
            mesh.transform.SetParent(card.transform, false);
            mesh.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 0.008f);
            Destroy(mesh.GetComponent<Collider>());
            Material mat = new Material(litShader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", bgColor);
            else mat.color = bgColor;
            mesh.GetComponent<Renderer>().material = mat;

            // Crisp WorldSpace Canvas text on the -Z face (facing out into the office!)
            GameObject canvasGo = new GameObject("CardTextCanvas");
            canvasGo.transform.SetParent(card.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, -0.006f);
            canvasGo.transform.localRotation = Quaternion.identity;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            float resW = 340f;
            float resH = Mathf.Max(80f, resW * (sizeMeters.y / sizeMeters.x));
            crt.sizeDelta = new Vector2(resW, resH);
            crt.localScale = new Vector3(sizeMeters.x / resW, sizeMeters.y / resH, 1f);

            GameObject txtGo = new GameObject("Label");
            txtGo.transform.SetParent(canvasGo.transform, false);
            RectTransform trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(16f, 10f); trt.offsetMax = new Vector2(-16f, -14f);

            Text txt = txtGo.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = textContent;
            txt.fontSize = fontSize;
            txt.color = textColor;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.supportRichText = true;
            txt.raycastTarget = false;

            Vector3 pinLocalOnBoard = localPos + new Vector3(0f, sizeMeters.y * 0.38f, -0.014f);
            if (addPin)
            {
                GameObject pin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pin.name = "RedPushPin";
                pin.transform.SetParent(card.transform, false);
                pin.transform.localPosition = new Vector3(0f, sizeMeters.y * 0.40f, -0.012f);
                pin.transform.localScale = new Vector3(0.024f, 0.024f, 0.018f);
                Destroy(pin.GetComponent<Collider>());

                Material pinMat = new Material(litShader);
                if (pinMat.HasProperty("_BaseColor")) pinMat.SetColor("_BaseColor", new Color(0.86f, 0.10f, 0.10f));
                else pinMat.color = new Color(0.86f, 0.10f, 0.10f);
                pin.GetComponent<Renderer>().material = pinMat;

                pinLocalOnBoard = transform.InverseTransformPoint(pin.transform.position);
            }

            return pinLocalOnBoard;
        }

        private void CreateRedString(Vector3 startLocal, Vector3 endLocal, string stringName)
        {
            Vector3 diff = endLocal - startLocal;
            float dist = diff.magnitude;
            if (dist < 0.01f) return;

            GameObject yarn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            yarn.name = stringName;
            yarn.transform.SetParent(transform, false);
            yarn.transform.localPosition = (startLocal + endLocal) * 0.5f + new Vector3(0f, 0f, -0.004f);
            yarn.transform.localRotation = Quaternion.FromToRotation(Vector3.up, diff.normalized);
            yarn.transform.localScale = new Vector3(0.0055f, dist * 0.5f, 0.0055f);
            Destroy(yarn.GetComponent<Collider>());

            Material yarnMat = new Material(litShader);
            if (yarnMat.HasProperty("_BaseColor")) yarnMat.SetColor("_BaseColor", new Color(0.82f, 0.11f, 0.11f));
            else yarnMat.color = new Color(0.82f, 0.11f, 0.11f);
            yarn.GetComponent<Renderer>().material = yarnMat;
        }
    }
}
