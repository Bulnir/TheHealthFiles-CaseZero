using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Fills the empty back wall of Room 504 (z = -3.08, behind the desk chair): a large Medora painting with
    /// two sconces, the MDHA emblem and an appointment certificate on the left, framed photos and a small shelf
    /// on the right, plus a wooden chair rail. Images use world-space canvases (depth tested).
    /// Idempotent: everything lives under one root.
    /// </summary>
    public static class OfficeBackWallEnricher
    {
        public const string RootName = "BackWallDressing_v1";
        private const float WallZ = -3.08f;

        private static readonly Color Walnut = new Color(0.30f, 0.19f, 0.12f);
        private static readonly Color Gold = new Color(0.76f, 0.60f, 0.28f);
        private static readonly Color Black = new Color(0.10f, 0.10f, 0.11f);
        private static readonly Color Mat = new Color(0.95f, 0.92f, 0.86f);
        private static readonly Color Oak = new Color(0.55f, 0.38f, 0.24f);

        public static GameObject EnsureBuilt()
        {
            GameObject existing = GameObject.Find(RootName);
            if (existing != null) return existing;

            GameObject root = new GameObject(RootName);
            Transform r = root.transform;

            // Chair rail across the wall (stops before the water cooler corner)
            Box(r, "ChairRail", new Vector3(0.1f, 0.95f, WallZ + 0.015f), new Vector3(4.6f, 0.06f, 0.03f), Oak, false);

            // Centre: large painting in a gold-trimmed walnut frame + two warm sconces
            Framed(r, "Painting", new Vector3(0f, 1.85f, 0f), new Vector2(1.30f, 1.30f), "OfficeArt/painting_medora", Walnut, 0.07f, true, 0f);
            Sconce(r, new Vector3(-0.98f, 2.25f, 0f));
            Sconce(r, new Vector3(0.98f, 2.25f, 0f));

            // Left: emblem + appointment certificate
            Framed(r, "Emblem", new Vector3(-1.62f, 2.15f, 0f), new Vector2(0.52f, 0.52f), "OfficeArt/emblem_mdha", Black, 0.03f, false, 0.03f);
            Certificate(r, new Vector3(-1.62f, 1.42f, 0f));

            // Right: two photos + a floating shelf with books and a plant
            Framed(r, "TeamPhoto", new Vector3(1.55f, 2.20f, 0f), new Vector2(0.54f, 0.54f), "OfficeArt/photo_team", Black, 0.03f, false, 0.04f);
            Framed(r, "ArchivePhoto", new Vector3(1.55f, 1.64f, 0f), new Vector2(0.40f, 0.40f), "OfficeArt/photo_archive", Walnut, 0.03f, false, 0.035f);
            Shelf(r, new Vector3(1.55f, 1.08f, 0f));
            Sideboard(r, new Vector3(0f, 0f, WallZ + 0.24f));
            TallPlant(r, new Vector3(2.55f, 0f, WallZ + 0.40f));
            return root;
        }

        // ------------------------------------------------------------------

        private static void Framed(Transform parent, string name, Vector3 pos, Vector2 size, string texPath, Color frameCol, float frameW, bool goldInner, float matW)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            Transform t = g.transform;
            float z = WallZ + 0.025f;
            Box(t, "Frame", new Vector3(pos.x, pos.y, z), new Vector3(size.x + frameW * 2f, size.y + frameW * 2f, 0.04f), frameCol, false);
            if (goldInner)
                Box(t, "GoldLip", new Vector3(pos.x, pos.y, z + 0.021f), new Vector3(size.x + 0.025f, size.y + 0.025f, 0.004f), Gold, false);
            if (matW > 0f)
                Box(t, "Mat", new Vector3(pos.x, pos.y, z + 0.0225f), new Vector3(size.x, size.y, 0.004f), Mat, false);

            Vector2 img = size - new Vector2(matW * 2f, matW * 2f);
            RectTransform c = MakeCanvas(t, "Art", new Vector3(pos.x, pos.y, z + 0.0255f), new Vector2(img.x * 1000f, img.y * 1000f));
            Texture2D tex = Resources.Load<Texture2D>(texPath);
            GameObject ri = new GameObject("Image");
            ri.transform.SetParent(c, false);
            RectTransform rrt = ri.AddComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
            RawImage raw = ri.AddComponent<RawImage>();
            raw.texture = tex;
            raw.color = tex != null ? Color.white : new Color(0.5f, 0.45f, 0.4f);
            raw.raycastTarget = false;
        }

        private static void Certificate(Transform parent, Vector3 pos)
        {
            GameObject g = new GameObject("Certificate");
            g.transform.SetParent(parent, false);
            Transform t = g.transform;
            float z = WallZ + 0.02f;
            Box(t, "Frame", new Vector3(pos.x, pos.y, z), new Vector3(0.48f, 0.62f, 0.03f), Black, false);
            RectTransform c = MakeCanvas(t, "Paper", new Vector3(pos.x, pos.y, z + 0.0165f), new Vector2(420f, 560f));
            Panel(c, new Rect(0f, 0f, 420f, 560f), new Color(0.97f, 0.94f, 0.86f));
            Panel(c, new Rect(14f, 14f, 392f, 532f), new Color(0.76f, 0.60f, 0.28f, 0.9f));
            Panel(c, new Rect(18f, 18f, 384f, 524f), new Color(0.97f, 0.94f, 0.86f));
            Label(c, "MEDORA HEALTH AUTHORITY", new Rect(30f, 470f, 360f, 40f), 22, new Color(0.39f, 0.12f, 0.17f), FontStyle.Bold);
            Label(c, "Certificate of Appointment", new Rect(30f, 410f, 360f, 50f), 30, new Color(0.15f, 0.11f, 0.10f), FontStyle.Italic);
            Label(c, "Digital Health Investigator\nRoom 504", new Rect(30f, 290f, 360f, 100f), 24, new Color(0.25f, 0.20f, 0.18f), FontStyle.Normal);
            Label(c, "Check the source.\nWeigh the evidence.\nRead the context.", new Rect(30f, 150f, 360f, 120f), 20, new Color(0.40f, 0.33f, 0.30f), FontStyle.Italic);
            Panel(c, new Rect(150f, 60f, 120f, 2f), new Color(0.3f, 0.25f, 0.22f));
            Label(c, "E. Ferretti, Director", new Rect(30f, 26f, 360f, 32f), 16, new Color(0.40f, 0.33f, 0.30f), FontStyle.Normal);
            // wax seal
            GameObject seal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seal.name = "WaxSeal";
            seal.transform.SetParent(t, false);
            seal.transform.position = new Vector3(pos.x + 0.15f, pos.y - 0.22f, z + 0.02f);
            seal.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            seal.transform.localScale = new Vector3(0.07f, 0.004f, 0.07f);
            Object.DestroyImmediate(seal.GetComponent<Collider>());
            seal.GetComponent<Renderer>().sharedMaterial = Mat0(new Color(0.55f, 0.10f, 0.14f), null);
        }

        private static void Shelf(Transform parent, Vector3 pos)
        {
            GameObject g = new GameObject("WallShelf");
            g.transform.SetParent(parent, false);
            Transform t = g.transform;
            Box(t, "Board", new Vector3(pos.x, pos.y, WallZ + 0.11f), new Vector3(0.80f, 0.035f, 0.20f), Oak, false);
            Box(t, "BracketL", new Vector3(pos.x - 0.32f, pos.y - 0.07f, WallZ + 0.06f), new Vector3(0.025f, 0.12f, 0.10f), Black, false);
            Box(t, "BracketR", new Vector3(pos.x + 0.32f, pos.y - 0.07f, WallZ + 0.06f), new Vector3(0.025f, 0.12f, 0.10f), Black, false);
            float top = pos.y + 0.0175f;
            Color[] bookCols = { new Color(0.39f, 0.12f, 0.17f), new Color(0.15f, 0.30f, 0.42f), new Color(0.76f, 0.60f, 0.28f), new Color(0.20f, 0.38f, 0.28f) };
            float x = pos.x - 0.34f;
            for (int i = 0; i < bookCols.Length; i++)
            {
                float h = 0.20f + 0.025f * (i % 3);
                Box(t, "Book" + i, new Vector3(x, top + h * 0.5f, WallZ + 0.11f), new Vector3(0.045f, h, 0.15f), bookCols[i], false);
                x += 0.05f;
            }
            // leaning book
            GameObject lean = Box(t, "BookLean", new Vector3(x + 0.04f, top + 0.10f, WallZ + 0.11f), new Vector3(0.045f, 0.21f, 0.15f), new Color(0.55f, 0.35f, 0.22f), false);
            lean.transform.rotation = Quaternion.Euler(0f, 0f, -18f);
            // small plant
            Prim(t, PrimitiveType.Cylinder, "Pot", new Vector3(pos.x + 0.26f, top + 0.05f, WallZ + 0.11f), new Vector3(0.11f, 0.05f, 0.11f), new Color(0.80f, 0.46f, 0.32f));
            Prim(t, PrimitiveType.Sphere, "Leaves", new Vector3(pos.x + 0.26f, top + 0.16f, WallZ + 0.11f), new Vector3(0.16f, 0.16f, 0.16f), new Color(0.25f, 0.48f, 0.30f));
            // tiny trophy / award
            Prim(t, PrimitiveType.Cylinder, "AwardBase", new Vector3(pos.x + 0.06f, top + 0.015f, WallZ + 0.11f), new Vector3(0.06f, 0.015f, 0.06f), Black);
            Prim(t, PrimitiveType.Sphere, "AwardStar", new Vector3(pos.x + 0.06f, top + 0.08f, WallZ + 0.11f), new Vector3(0.05f, 0.08f, 0.05f), Gold);
        }

        private static void Sideboard(Transform parent, Vector3 basePos)
        {
            GameObject g = new GameObject("Sideboard");
            g.transform.SetParent(parent, false);
            Transform t = g.transform;
            Color wood = new Color(0.36f, 0.23f, 0.15f);
            Box(t, "Body", basePos + new Vector3(0f, 0.40f, 0f), new Vector3(1.70f, 0.70f, 0.42f), wood, true);
            Box(t, "Top", basePos + new Vector3(0f, 0.765f, 0f), new Vector3(1.76f, 0.03f, 0.46f), new Color(0.28f, 0.17f, 0.11f), false);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.56f + i * 0.56f;
                Box(t, "Door" + i, basePos + new Vector3(x, 0.40f, 0.215f), new Vector3(0.52f, 0.60f, 0.01f), new Color(0.42f, 0.28f, 0.18f), false);
                Box(t, "Knob" + i, basePos + new Vector3(x + 0.18f, 0.42f, 0.225f), new Vector3(0.025f, 0.08f, 0.02f), Gold, false);
            }
            Box(t, "LegL", basePos + new Vector3(-0.80f, 0.025f, 0f), new Vector3(0.06f, 0.05f, 0.36f), Black, false);
            Box(t, "LegR", basePos + new Vector3(0.80f, 0.025f, 0f), new Vector3(0.06f, 0.05f, 0.36f), Black, false);
            float top = basePos.y + 0.78f;
            // table lamp
            Prim(t, PrimitiveType.Cylinder, "LampBase", basePos + new Vector3(-0.62f, 0.80f, 0f), new Vector3(0.12f, 0.02f, 0.12f), Black);
            Prim(t, PrimitiveType.Cylinder, "LampStem", basePos + new Vector3(-0.62f, 0.95f, 0f), new Vector3(0.02f, 0.15f, 0.02f), Gold);
            Box(t, "LampShade", basePos + new Vector3(-0.62f, 1.13f, 0f), new Vector3(0.24f, 0.16f, 0.24f), new Color(0.97f, 0.92f, 0.80f), false, new Color(1f, 0.82f, 0.55f) * 0.35f);
            // stack of case folders
            Box(t, "Folders", basePos + new Vector3(0.05f, top + 0.04f, 0.02f), new Vector3(0.34f, 0.08f, 0.26f), new Color(0.80f, 0.68f, 0.45f), false);
            Box(t, "FolderTop", basePos + new Vector3(0.07f, top + 0.09f, 0.0f), new Vector3(0.32f, 0.02f, 0.24f), new Color(0.39f, 0.12f, 0.17f), false);
            // vase with branches
            Prim(t, PrimitiveType.Cylinder, "Vase", basePos + new Vector3(0.58f, top + 0.12f, 0f), new Vector3(0.12f, 0.12f, 0.12f), new Color(0.15f, 0.30f, 0.42f));
            Prim(t, PrimitiveType.Sphere, "Greens", basePos + new Vector3(0.58f, top + 0.36f, 0f), new Vector3(0.24f, 0.26f, 0.24f), new Color(0.30f, 0.50f, 0.32f));
        }

        private static void TallPlant(Transform parent, Vector3 basePos)
        {
            GameObject g = new GameObject("TallPlant");
            g.transform.SetParent(parent, false);
            Transform t = g.transform;
            Prim(t, PrimitiveType.Cylinder, "Pot", basePos + new Vector3(0f, 0.22f, 0f), new Vector3(0.34f, 0.22f, 0.34f), new Color(0.22f, 0.22f, 0.24f));
            Prim(t, PrimitiveType.Cylinder, "Trunk", basePos + new Vector3(0f, 0.75f, 0f), new Vector3(0.04f, 0.35f, 0.04f), new Color(0.35f, 0.25f, 0.16f));
            Color leaf = new Color(0.24f, 0.46f, 0.28f);
            Prim(t, PrimitiveType.Sphere, "Crown1", basePos + new Vector3(0f, 1.25f, 0f), new Vector3(0.55f, 0.50f, 0.55f), leaf);
            Prim(t, PrimitiveType.Sphere, "Crown2", basePos + new Vector3(0.10f, 1.55f, -0.05f), new Vector3(0.40f, 0.38f, 0.40f), leaf * 1.1f);
            Prim(t, PrimitiveType.Sphere, "Crown3", basePos + new Vector3(-0.12f, 1.05f, 0.06f), new Vector3(0.36f, 0.30f, 0.36f), leaf * 0.9f);
        }

        private static void Sconce(Transform parent, Vector3 pos)
        {
            Box(parent, "SconcePlate", new Vector3(pos.x, pos.y, WallZ + 0.01f), new Vector3(0.08f, 0.16f, 0.02f), Black, false);
            Box(parent, "SconceShade", new Vector3(pos.x, pos.y + 0.03f, WallZ + 0.07f), new Vector3(0.14f, 0.12f, 0.10f), new Color(0.98f, 0.93f, 0.82f), false, new Color(1f, 0.80f, 0.52f) * 0.45f);
            GameObject lg = new GameObject("SconceLight");
            lg.transform.SetParent(parent, false);
            lg.transform.position = new Vector3(pos.x, pos.y + 0.05f, WallZ + 0.20f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.85f, 0.65f); l.intensity = 0.7f; l.range = 1.4f; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ helpers

        private static RectTransform MakeCanvas(Transform parent, string name, Vector3 worldPos, Vector2 sizePx)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = sizePx;
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // viewer looks towards -Z
            go.transform.localScale = Vector3.one * 0.001f;
            return rt;
        }

        private static void Panel(RectTransform c, Rect r, Color col)
        {
            GameObject go = new GameObject("Panel");
            go.transform.SetParent(c, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(r.x, r.y); rt.sizeDelta = new Vector2(r.width, r.height);
            Image img = go.AddComponent<Image>(); img.color = col; img.raycastTarget = false;
        }

        private static void Label(RectTransform c, string text, Rect r, int size, Color col, FontStyle style)
        {
            GameObject go = new GameObject("Text");
            go.transform.SetParent(c, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(r.x, r.y); rt.sizeDelta = new Vector2(r.width, r.height);
            Text t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.fontStyle = style; t.color = col;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = Mathf.Max(8, size / 2); t.resizeTextMaxSize = size;
            t.raycastTarget = false;
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Color col, bool collider, Color? emission = null)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = size;
            if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mat0(col, emission);
            return g;
        }

        private static void Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 size, Color col)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.localScale = size;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mat0(col, null);
        }

        private static Material Mat0(Color col, Color? emission)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            m.color = col;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }
    }
}
