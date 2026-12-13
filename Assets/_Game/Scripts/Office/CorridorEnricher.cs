using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Finishes the 5th-floor corridor between Room 504 and Meeting Room 505:
    /// closes the two open gaps in the north wall and dresses the corridor like a real office hallway
    /// (neighbouring office doors with plaques, ceiling light panels, baseboards, picture posters, plants,
    /// wall sconces, detailed end doors and exit signs).
    /// All text uses world-space Canvas UI (depth tested), so it never shows through walls or people.
    /// Idempotent: everything lives under one root and is rebuilt only when the version changes.
    /// </summary>
    public static class CorridorEnricher
    {
        public const string RootName = "CorridorDressing_v2";
        private static readonly string[] OldRootNames = { "CorridorDressing" };

        private static readonly Color WallCol = new Color(0.80f, 0.82f, 0.85f);
        private static readonly Color BaseboardCol = new Color(0.30f, 0.32f, 0.36f);
        private static readonly Color DoorWood = new Color(0.42f, 0.30f, 0.21f);
        private static readonly Color DoorPanel = new Color(0.37f, 0.26f, 0.18f);
        private static readonly Color FrameCol = new Color(0.22f, 0.24f, 0.28f);
        private static readonly Color Brass = new Color(0.76f, 0.60f, 0.28f);
        private static readonly Color Steel = new Color(0.66f, 0.68f, 0.70f);
        private static readonly Color PlaqueCol = new Color(0.20f, 0.14f, 0.10f);

        private static Font cachedFont;

        public static GameObject EnsureBuilt()
        {
            GameObject existing = GameObject.Find(RootName);
            if (existing != null) return existing;
            foreach (string old in OldRootNames)
            {
                GameObject o = GameObject.Find(old);
                if (o != null) Object.DestroyImmediate(o);
            }

            GameObject root = new GameObject(RootName);
            GameObject corridorParent = GameObject.Find("Exterior_CorridorAndAcrossOffice");
            if (corridorParent != null) root.transform.SetParent(corridorParent.transform, true);
            Transform r = root.transform;

            // ---------- 1. Close the north wall gaps (z = 3.55) ----------
            Box(r, "Corr_NorthWallW", new Vector3(-4.55f, 1.65f, 3.55f), new Vector3(2.26f, 3.30f, 0.16f), WallCol, true);
            Box(r, "Corr_NorthWallE", new Vector3(4.55f, 1.65f, 3.55f), new Vector3(2.26f, 3.30f, 0.16f), WallCol, true);

            Box(r, "Baseboard_NW", new Vector3(-4.55f, 0.06f, 3.645f), new Vector3(2.26f, 0.12f, 0.03f), BaseboardCol, false);
            Box(r, "Baseboard_NE", new Vector3(4.55f, 0.06f, 3.645f), new Vector3(2.26f, 0.12f, 0.03f), BaseboardCol, false);
            Box(r, "Baseboard_SW", new Vector3(-4.00f, 0.06f, 6.385f), new Vector3(3.30f, 0.12f, 0.03f), BaseboardCol, false);
            Box(r, "Baseboard_SE", new Vector3(4.50f, 0.06f, 6.385f), new Vector3(2.30f, 0.12f, 0.03f), BaseboardCol, false);

            // ---------- 2. Neighbouring office doors; plaques sit on the side towards the corridor centre ----------
            BuildDoor(r, "Room503", new Vector3(-4.60f, 0f, 3.64f), "RECORDS & ARCHIVE", "503", +1f);
            BuildDoor(r, "Room506", new Vector3(4.60f, 0f, 3.64f), "IT SUPPORT", "506", -1f);

            // ---------- 3. Ceiling light panels + extra lights ----------
            float[] panelX = { -4.3f, -1.8f, 1.8f, 4.3f };
            foreach (float x in panelX)
                Box(r, "CeilingPanel_" + x, new Vector3(x, 3.28f, 5.0f), new Vector3(1.20f, 0.03f, 0.42f), new Color(0.96f, 0.96f, 0.93f), false, new Color(0.95f, 0.93f, 0.86f) * 1.4f);
            AddLight(r, "CorridorLightFarW", new Vector3(-4.3f, 2.85f, 5.0f));
            AddLight(r, "CorridorLightFarE", new Vector3(4.3f, 2.85f, 5.0f));

            // ---------- 4. Wall sconces (outer ends only, away from the plaques) ----------
            Sconce(r, new Vector3(-5.30f, 1.95f, 3.66f));
            Sconce(r, new Vector3(5.30f, 1.95f, 3.66f));

            // ---------- 5. Picture posters on the south wall ----------
            Poster(r, new Vector3(-4.90f, 1.62f, 6.385f), "Corridor/poster_source", new Color(0.09f, 0.27f, 0.24f), "CHECK THE SOURCE", "Who wrote it? Is it up to date?");
            Poster(r, new Vector3(4.05f, 1.62f, 6.385f), "Corridor/poster_week", new Color(0.39f, 0.12f, 0.17f), "PUBLIC HEALTH WEEK", "Medora Health Authority");
            Poster(r, new Vector3(4.90f, 1.62f, 6.385f), "Corridor/poster_flu", new Color(0.11f, 0.15f, 0.28f), "FLU SHOTS", "Every autumn. Ask your doctor.");

            // ---------- 6. Plants ----------
            Planter(r, new Vector3(-5.25f, 0f, 3.95f));
            Planter(r, new Vector3(5.25f, 0f, 3.95f));

            // ---------- 7. End doors: frame, panels, push bar, window; exit signs ----------
            DressEndDoor(r, "Corridor_EndDoorL", +1f);
            DressEndDoor(r, "Corridor_EndDoorR", -1f);

            return root;
        }

        // =====================================================================

        private static void BuildDoor(Transform parent, string name, Vector3 basePos, string title, string number, float plaqueTowardCentre)
        {
            GameObject d = new GameObject(name + "_Door");
            d.transform.SetParent(parent, false);
            Transform t = d.transform;
            Box(t, "Frame_L", basePos + new Vector3(-0.52f, 1.10f, 0f), new Vector3(0.07f, 2.20f, 0.06f), FrameCol, false);
            Box(t, "Frame_R", basePos + new Vector3(0.52f, 1.10f, 0f), new Vector3(0.07f, 2.20f, 0.06f), FrameCol, false);
            Box(t, "Frame_T", basePos + new Vector3(0f, 2.23f, 0f), new Vector3(1.11f, 0.07f, 0.06f), FrameCol, false);
            Box(t, "Leaf", basePos + new Vector3(0f, 1.08f, -0.005f), new Vector3(0.97f, 2.14f, 0.04f), DoorWood, true);
            Box(t, "PanelTop", basePos + new Vector3(0f, 1.55f, 0.018f), new Vector3(0.70f, 0.78f, 0.01f), DoorPanel, false);
            Box(t, "PanelBottom", basePos + new Vector3(0f, 0.58f, 0.018f), new Vector3(0.70f, 0.70f, 0.01f), DoorPanel, false);
            Box(t, "Handle", basePos + new Vector3(0.36f * -plaqueTowardCentre, 1.02f, 0.035f), new Vector3(0.14f, 0.025f, 0.03f), Brass, false);
            Box(t, "Kickplate", basePos + new Vector3(0f, 0.12f, 0.02f), new Vector3(0.90f, 0.20f, 0.01f), Steel, false);

            // Plaque beside the door, on the side towards the corridor centre (never into the end wall)
            Vector3 plaquePos = basePos + new Vector3(0.92f * plaqueTowardCentre, 1.55f, 0.012f);
            Box(t, "Plaque", plaquePos, new Vector3(0.58f, 0.17f, 0.016f), PlaqueCol, false);
            Box(t, "PlaqueTrim", plaquePos + new Vector3(0f, -0.075f, 0.009f), new Vector3(0.58f, 0.012f, 0.004f), Brass, false);
            // Viewer looks along -Z here → canvas rotated 180°
            RectTransform c = MakeCanvas(t, "PlaqueText", plaquePos + new Vector3(0f, 0f, 0.0095f), Quaternion.Euler(0f, 180f, 0f), new Vector2(580f, 170f));
            AddText(c, number, new Rect(14f, 0f, 150f, 170f), 82, new Color(0.91f, 0.79f, 0.52f), FontStyle.Bold, TextAnchor.MiddleCenter);
            AddPanel(c, new Rect(168f, 30f, 3f, 110f), new Color(0.76f, 0.60f, 0.28f, 0.8f));
            AddText(c, title, new Rect(186f, 78f, 384f, 62f), 34, new Color(0.97f, 0.94f, 0.87f), FontStyle.Bold, TextAnchor.MiddleLeft);
            AddText(c, "MEDORA HEALTH AUTHORITY", new Rect(186f, 34f, 384f, 40f), 20, new Color(0.78f, 0.69f, 0.60f), FontStyle.Normal, TextAnchor.MiddleLeft);
        }

        private static void DressEndDoor(Transform parent, string doorName, float faceDir)
        {
            GameObject door = GameObject.Find(doorName);
            if (door == null) return;
            Renderer dr = door.GetComponent<Renderer>();
            if (dr == null) return;
            Bounds b = dr.bounds;
            float faceX = faceDir > 0f ? b.max.x : b.min.x;
            float cz = b.center.z, w = b.size.z, h = b.size.y, y0 = b.min.y;
            GameObject g = new GameObject(doorName + "_Details");
            g.transform.SetParent(parent, false);
            Transform t = g.transform;

            Box(t, "Frame_A", new Vector3(faceX + faceDir * 0.02f, y0 + h * 0.5f, cz - w * 0.5f - 0.035f), new Vector3(0.06f, h + 0.07f, 0.07f), FrameCol, false);
            Box(t, "Frame_B", new Vector3(faceX + faceDir * 0.02f, y0 + h * 0.5f, cz + w * 0.5f + 0.035f), new Vector3(0.06f, h + 0.07f, 0.07f), FrameCol, false);
            Box(t, "Frame_T", new Vector3(faceX + faceDir * 0.02f, y0 + h + 0.035f, cz), new Vector3(0.06f, 0.07f, w + 0.14f), FrameCol, false);
            Box(t, "PanelLow", new Vector3(faceX + faceDir * 0.006f, y0 + h * 0.27f, cz), new Vector3(0.012f, h * 0.36f, w * 0.72f), DoorPanel, false);
            Box(t, "WindowFrame", new Vector3(faceX + faceDir * 0.007f, y0 + h * 0.72f, cz), new Vector3(0.014f, h * 0.30f, w * 0.46f), FrameCol, false);
            Box(t, "WindowGlass", new Vector3(faceX + faceDir * 0.012f, y0 + h * 0.72f, cz), new Vector3(0.006f, h * 0.26f, w * 0.40f), new Color(0.62f, 0.70f, 0.74f), false, new Color(0.08f, 0.09f, 0.10f));
            Box(t, "PushBar", new Vector3(faceX + faceDir * 0.05f, y0 + 1.02f, cz), new Vector3(0.04f, 0.05f, w * 0.78f), Steel, false);
            Box(t, "PushBarMountA", new Vector3(faceX + faceDir * 0.025f, y0 + 1.02f, cz - w * 0.36f), new Vector3(0.05f, 0.08f, 0.04f), FrameCol, false);
            Box(t, "PushBarMountB", new Vector3(faceX + faceDir * 0.025f, y0 + 1.02f, cz + w * 0.36f), new Vector3(0.05f, 0.08f, 0.04f), FrameCol, false);
            Box(t, "Kickplate", new Vector3(faceX + faceDir * 0.008f, y0 + 0.12f, cz), new Vector3(0.012f, 0.20f, w * 0.92f), Steel, false);

            Vector3 signPos = new Vector3(faceX + faceDir * 0.06f, y0 + h + 0.30f, cz);
            Box(t, "ExitBody", signPos, new Vector3(0.06f, 0.16f, 0.42f), new Color(0.06f, 0.42f, 0.22f), false, new Color(0.05f, 0.40f, 0.18f));
            // The viewer looks towards -faceDir on X; the canvas forward must match the viewing direction
            Quaternion rot = Quaternion.Euler(0f, faceDir > 0f ? -90f : 90f, 0f);
            RectTransform c = MakeCanvas(t, "ExitText", signPos + new Vector3(faceDir * 0.032f, 0f, 0f), rot, new Vector2(420f, 160f));
            AddText(c, "EXIT", new Rect(0f, 0f, 420f, 160f), 96, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private static void Planter(Transform parent, Vector3 basePos)
        {
            GameObject p = new GameObject("CorridorPlanter");
            p.transform.SetParent(parent, false);
            Transform t = p.transform;
            Prim(t, PrimitiveType.Cylinder, "Pot", basePos + new Vector3(0f, 0.25f, 0f), new Vector3(0.36f, 0.25f, 0.36f), new Color(0.86f, 0.82f, 0.76f));
            Prim(t, PrimitiveType.Cylinder, "Soil", basePos + new Vector3(0f, 0.50f, 0f), new Vector3(0.32f, 0.01f, 0.32f), new Color(0.22f, 0.16f, 0.12f));
            Color leaf = new Color(0.25f, 0.45f, 0.28f);
            Prim(t, PrimitiveType.Sphere, "Leaves1", basePos + new Vector3(0f, 0.85f, 0f), new Vector3(0.50f, 0.62f, 0.50f), leaf);
            Prim(t, PrimitiveType.Sphere, "Leaves2", basePos + new Vector3(0.08f, 1.15f, -0.04f), new Vector3(0.36f, 0.44f, 0.36f), leaf * 1.12f);
        }

        private static void Sconce(Transform parent, Vector3 pos)
        {
            Box(parent, "Sconce", pos, new Vector3(0.16f, 0.24f, 0.07f), new Color(0.98f, 0.94f, 0.84f), false, new Color(1f, 0.82f, 0.55f) * 0.9f);
        }

        private static void Poster(Transform parent, Vector3 pos, string imagePath, Color bg, string title, string sub)
        {
            GameObject g = new GameObject("Poster_" + title);
            g.transform.SetParent(parent, false);
            Transform t = g.transform;
            Box(t, "Frame", pos, new Vector3(0.64f, 0.90f, 0.03f), FrameCol, false);
            // Viewer looks along +Z → canvas rotation 0; slightly in front of the frame
            RectTransform c = MakeCanvas(t, "PosterCanvas", pos + new Vector3(0f, 0f, -0.017f), Quaternion.identity, new Vector2(580f, 840f));
            AddPanel(c, new Rect(0f, 0f, 580f, 840f), bg);
            Texture2D tex = Resources.Load<Texture2D>(imagePath);
            if (tex != null)
            {
                GameObject imgGo = new GameObject("Art");
                imgGo.transform.SetParent(c, false);
                RectTransform irt = imgGo.AddComponent<RectTransform>();
                SetRect(irt, new Rect(0f, 0f, 580f, 580f));
                RawImage ri = imgGo.AddComponent<RawImage>();
                ri.texture = tex;
                ri.raycastTarget = false;
            }
            AddText(c, title, new Rect(24f, 640f, 532f, 180f), 64, new Color(0.98f, 0.95f, 0.88f), FontStyle.Bold, TextAnchor.MiddleCenter);
            AddText(c, sub, new Rect(24f, 588f, 532f, 52f), 26, new Color(0.93f, 0.86f, 0.72f), FontStyle.Italic, TextAnchor.MiddleCenter);
        }

        private static void AddLight(Transform parent, string name, Vector3 pos)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            Light l = g.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.95f, 0.86f);
            l.intensity = 9f;
            l.range = 5.5f;
            l.shadows = LightShadows.None;
        }

        // ---------------- world-space canvas text (depth tested) ----------------

        private static RectTransform MakeCanvas(Transform parent, string name, Vector3 worldPos, Quaternion rot, Vector2 sizePx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = sizePx;
            rt.pivot = new Vector2(0.5f, 0.5f);
            go.transform.position = worldPos;
            go.transform.rotation = rot;
            go.transform.localScale = Vector3.one * 0.001f; // 1000 px = 1 m
            return rt;
        }

        /// <summary>Rect in canvas pixels, origin bottom-left.</summary>
        private static Text AddText(RectTransform canvas, string text, Rect r, int size, Color col, FontStyle style, TextAnchor anchor)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(canvas, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            SetRect(rt, r);
            Text t = go.AddComponent<Text>();
            t.font = GetFont();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(8, size / 3);
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            return t;
        }

        private static void AddPanel(RectTransform canvas, Rect r, Color col)
        {
            GameObject go = new GameObject("Panel");
            go.transform.SetParent(canvas, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            SetRect(rt, r);
            Image img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private static void SetRect(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(r.x, r.y);
            rt.sizeDelta = new Vector2(r.width, r.height);
        }

        private static Font GetFont()
        {
            if (cachedFont != null) return cachedFont;
            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return cachedFont;
        }

        // ---------------- primitives ----------------

        private static GameObject Box(Transform parent, string name, Vector3 worldPos, Vector3 size, Color col, bool keepCollider, Color? emission = null)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            g.transform.localScale = size;
            if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(col, emission);
            return g;
        }

        private static void Prim(Transform parent, PrimitiveType type, string name, Vector3 worldPos, Vector3 size, Color col)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = worldPos;
            g.transform.localScale = size;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = MakeMat(col, null);
        }

        private static Material MakeMat(Color col, Color? emission)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.18f);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }
    }
}
