using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Day 2, Day 2 (Screenplay 2.6): Caffè Aurora as its own 3D place. The player leaves Room 504 through the glass
    /// door, the screen fades, and the camera sits at a small table in the café: counter, espresso machine, pastry
    /// case, menu board, pendant lamps, a barista behind the counter and a guest:
    /// Luca Ferri at the next table (Day 2, 12:00) or Marta Bianchi at the window table (Day 3, 15:00, Day 3).
    /// LucaCafePanel (the search results) then opens on top of the café. Leaving fades back to the desk.
    ///
    /// Everything is built by code, far away from the office (zero edits to OfficeScene.unity), and only once.
    /// The office camera is borrowed through CameraViewpointController.SetTemporaryOverridePose.
    /// Without an office camera (the Day 2 test scene) Enter/Exit simply run their callbacks.
    /// </summary>
    public class CafeAuroraScene : MonoBehaviour
    {
        public static CafeAuroraScene Instance { get; private set; }

        /// <summary>True from the moment the café is on screen until the player is back at the desk.</summary>
        public static bool IsInside => Instance != null && Instance.inside;

        // The café is built far from the office building so it can never be seen through a window.
        private static readonly Vector3 Origin = new Vector3(140f, 0f, 0f);

        // Camera: the player is seated at a table, looking at Luca's table and the counter behind him.
        private static readonly Vector3 CamLocalPos = new Vector3(-0.35f, 1.28f, -2.55f);
        private static readonly Vector3 CamLocalLook = new Vector3(0.45f, 1.02f, 1.3f);
        private static readonly Vector3 CamLocalLookMarta = new Vector3(1.9f, 1.0f, 1.9f); // the window table

        private const float FadeSeconds = 0.6f;
        private const float EstablishingSeconds = 2.2f;
        private const string PauseReason = "cafe_aurora_travel";

        private bool built;
        private bool inside;
        private bool busy;
        private Transform root;
        private OfficeHumanModelBuilder.Rig luca;
        private OfficeHumanModelBuilder.Rig marta;
        private string guest = "luca";
        private OfficeHumanModelBuilder.Rig barista;
        private Transform steam;
        private Transform martaCake;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        private CanvasGroup fadeGroup;
        private Text captionTitle;
        private Text captionSub;

        // ------------------------------------------------------------------ public entry points

        /// <summary>Fade out of Room 504, show the café for a moment, then run onArrived (open the Luca panel).</summary>
        public static void Enter(Action onArrived) => Enter(onArrived, "luca");

        /// <summary>Same as Enter, with the guest who is in the café: "luca" (Day 2) or "marta" (Day 3).</summary>
        public static void Enter(Action onArrived, string guest)
        {
            if (Camera.main == null || CameraViewpointController.Instance == null)
            {
                onArrived?.Invoke(); // test scene: no 3D office camera, the panel alone is enough
                return;
            }
            Ensure().guest = guest;
            Instance.StartCoroutine(Instance.EnterRoutine(onArrived));
        }

        /// <summary>Show a short leaving line over the café, fade back to the desk in Room 504, then run onBack.</summary>
        public static void Exit(string leavingLine, Action onBack, bool keepBlackForWalkIn = false)
        {
            if (Instance == null || !Instance.inside)
            {
                onBack?.Invoke();
                return;
            }
            Instance.StartCoroutine(Instance.ExitRoutine(leavingLine, onBack, keepBlackForWalkIn));
        }

        private static CafeAuroraScene Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Day2_CafeAuroraScene");
            Instance = go.AddComponent<CafeAuroraScene>();
            return Instance;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            luca?.Release();
            marta?.Release();
            barista?.Release();
            foreach (UnityEngine.Object o in owned) OfficeHumanModelBuilder.DestroyOwned(o);
            owned.Clear();
            materials.Clear();
        }

        // ------------------------------------------------------------------ travel

        private IEnumerator EnterRoutine(Action onArrived)
        {
            if (busy) yield break;
            busy = true;
            BuildFadeOverlay();
            CampaignStateManager.Instance?.PushClockPause(PauseReason);
            SoundManager.Instance?.Play("drawer_slide", 0.45f); // the glass door

            yield return Fade(0f, 1f);

            if (!built) BuildCafe();
            root.gameObject.SetActive(true);
            bool withMarta = guest == "marta";
            luca.Visual.gameObject.SetActive(!withMarta);
            marta.Visual.gameObject.SetActive(withMarta);
            martaCake.gameObject.SetActive(withMarta);
            PlaceCamera(Origin + CamLocalPos, Origin + (withMarta ? CamLocalLookMarta : CamLocalLook));
            inside = true;

            captionTitle.text = "CAFFÈ AURORA";
            captionSub.text = withMarta ? "Coffee break  ·  15:00" : "Lunch break  ·  12:00  ·  reopened today";
            SetCaptionAlpha(1f);

            yield return Fade(1f, 0f);
            yield return new WaitForSecondsRealtime(EstablishingSeconds);
            yield return FadeCaption(1f, 0f);

            CampaignStateManager.Instance?.PopClockPause(PauseReason);
            busy = false;
            onArrived?.Invoke();
        }

        private IEnumerator ExitRoutine(string leavingLine, Action onBack, bool keepBlackForWalkIn)
        {
            if (busy) yield break;
            busy = true;
            if (backButton != null) backButton.SetActive(false);
            CampaignStateManager.Instance?.PushClockPause(PauseReason);

            if (!string.IsNullOrEmpty(leavingLine))
            {
                captionTitle.text = "";
                captionSub.text = leavingLine;
                yield return FadeCaption(0f, 1f);
                yield return new WaitForSecondsRealtime(1.6f);
            }

            yield return Fade(0f, 1f);
            SetCaptionAlpha(0f);

            root.gameObject.SetActive(false);
            CameraViewpointController cam = CameraViewpointController.Instance;
            if (cam != null)
            {
                cam.ClearTemporaryOverridePose();
                if (!keepBlackForWalkIn)
                {
                    cam.IsCameraLockedByModal = false;
                    cam.JumpToViewpointImmediate("Desk");
                }
            }
            inside = false;

            if (keepBlackForWalkIn)
            {
                // Hand off seamlessly while screen is black so DayTransitionController.PlayWalkIn takes over
                // with zero flash of the office desk!
                CampaignStateManager.Instance?.PopClockPause(PauseReason);
                busy = false;
                onBack?.Invoke();
                yield return null;
                if (fadeGroup != null)
                {
                    fadeGroup.alpha = 0f;
                    fadeGroup.blocksRaycasts = false;
                }
                yield break;
            }

            yield return Fade(1f, 0f);
            CampaignStateManager.Instance?.PopClockPause(PauseReason);
            busy = false;
            onBack?.Invoke();
        }

        private static void PlaceCamera(Vector3 position, Vector3 lookAt)
        {
            Quaternion rotation = Quaternion.LookRotation(lookAt - position);
            CameraViewpointController cam = CameraViewpointController.Instance;
            if (cam != null)
            {
                cam.IsCameraLockedByModal = true; // no mouse parallax and no turning while in the café
                cam.SetTemporaryOverridePose(position, rotation);
            }
            // Jump at once (the controller would otherwise glide 140 m across the map behind the black screen).
            Camera.main.transform.SetPositionAndRotation(position, rotation);
        }

        // ------------------------------------------------------------------ animation

        private void Update()
        {
            if (backOutline != null && backButton != null && backButton.activeSelf)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                backOutline.effectColor = new Color(0.96f, 0.82f, 0.46f, 0.4f + 0.6f * k);
            }
            if (!inside || root == null) return;
            float t = Time.time;
            float dt = Time.deltaTime;
            if (luca != null && guest != "marta") luca.PoseSeated(1f, 0.47f, true, t);
            if (marta != null && guest == "marta") marta.PoseSeated(1f, 0.47f, true, t * 0.8f);
            if (barista != null)
            {
                barista.Pose(0f, 0f, dt);
                barista.Head.localRotation = Quaternion.Euler(6f + Mathf.Sin(t * 0.7f) * 3f, Mathf.Sin(t * 0.3f) * 20f, 0f);
            }
            if (steam != null)
            {
                for (int i = 0; i < steam.childCount; i++)
                {
                    float u = Mathf.Repeat(t * 0.35f + i / (float)steam.childCount, 1f);
                    Transform puff = steam.GetChild(i);
                    puff.localPosition = new Vector3(Mathf.Sin(u * 6f + i) * 0.015f, u * 0.22f, 0f);
                    puff.localScale = Vector3.one * Mathf.Lerp(0.025f, 0.06f, u) * (1f - u * 0.6f);
                }
            }
        }

        // ------------------------------------------------------------------ the café

        private void BuildCafe()
        {
            built = true;
            root = new GameObject("CaffeAurora").transform;
            root.SetParent(transform, false);
            root.position = Origin;

            // Look of "Bar Centrale" from Second Opinion: warm beige tiles, dark wood panelling, a mirrored back bar
            // with bottles, a zinc-topped counter with a brass rail, marble bistro tables and green pendant shades.
            // Seats, camera and guests keep their old positions.
            Color tileA = Hex("#d8c6a6"), tileB = Hex("#c4ad8a");
            Color wallLow = Hex("#6e4a32"), wallHigh = Hex("#ead9bb"), trim = Hex("#f4ead6");
            Color wood = Hex("#7a4e30"), woodDark = Hex("#4a3426"), woodPanel = Hex("#8a5a37");
            Color zinc = Hex("#cdd3d4"), brass = Hex("#c9a64a"), marble = Hex("#f1ece2"), iron = Hex("#2d3330");
            Color shade = Hex("#2f5a4a"), mirror = Hex("#a9bcc2"), chairRed = Hex("#8a2b2b");
            Color terracotta = new Color(0.72f, 0.42f, 0.30f), sage = new Color(0.43f, 0.55f, 0.45f);

            // Room shell (10 x 9.5 m, 3.3 m high). The roof keeps the sun out: the light comes from the lamps.
            for (int x = -5; x < 5; x++)
                for (int z = -4; z < 5; z++)
                    Box("FloorTile", new Vector3(x + 0.5f, -0.05f, z), new Vector3(1f, 0.1f, 1f),
                        ((x + z) & 1) == 0 ? tileA : tileB, 0.3f);
            Box("Ceiling", new Vector3(0f, 3.3f, 0.25f), new Vector3(10f, 0.1f, 9.5f), trim);
            Box("WallBack", new Vector3(0f, 1.65f, 4.55f), new Vector3(10f, 3.3f, 0.2f), wallHigh);
            Box("WallLeft", new Vector3(-5.05f, 1.65f, 0.25f), new Vector3(0.2f, 3.3f, 9.5f), wallHigh);
            Box("WallFront", new Vector3(0f, 1.65f, -4.55f), new Vector3(10f, 3.3f, 0.2f), wallHigh);
            Box("PanelBack", new Vector3(0f, 0.6f, 4.43f), new Vector3(10f, 1.2f, 0.05f), wallLow);
            Box("PanelLeft", new Vector3(-4.93f, 0.6f, 0.25f), new Vector3(0.05f, 1.2f, 9.5f), wallLow);
            Box("PanelFront", new Vector3(0f, 0.6f, -4.43f), new Vector3(10f, 1.2f, 0.05f), wallLow);
            Box("ChairRailBack", new Vector3(0f, 1.22f, 4.41f), new Vector3(10f, 0.05f, 0.06f), trim);
            Box("ChairRailLeft", new Vector3(-4.91f, 1.22f, 0.25f), new Vector3(0.06f, 0.05f, 9.5f), trim);
            Box("CorniceBack", new Vector3(0f, 3.18f, 4.42f), new Vector3(10f, 0.12f, 0.08f), trim);

            // Right wall: the street window (bright panes) with dark wood mullions.
            Box("WallRightLow", new Vector3(5.05f, 0.45f, 0.25f), new Vector3(0.2f, 0.9f, 9.5f), wallLow);
            Box("WallRightHigh", new Vector3(5.05f, 2.95f, 0.25f), new Vector3(0.2f, 0.7f, 9.5f), wallHigh);
            Box("WindowDaylight", new Vector3(5.1f, 1.75f, 0.25f), new Vector3(0.05f, 1.7f, 9.5f),
                new Color(0.80f, 0.90f, 0.98f), 0.1f, new Color(0.75f, 0.86f, 0.97f) * 1.4f);
            for (int i = 0; i < 6; i++)
                Box("Mullion", new Vector3(5.0f, 1.75f, -4.2f + i * 1.75f), new Vector3(0.08f, 1.7f, 0.08f), woodDark);
            Box("WindowSill", new Vector3(4.92f, 0.92f, 0.25f), new Vector3(0.2f, 0.05f, 9.5f), woodDark);
            // Centred in the pane between the mullions at z 1.05 and 2.8, a little above eye height.
            BuildWindowLettering(new Vector3(4.985f, 1.98f, 1.925f), Quaternion.Euler(0f, 90f, 0f), brass);

            // Back bar: dark panelling, a big mirror and two shelves of bottles.
            Box("BackBarPanel", new Vector3(-2.2f, 1.33f, 4.38f), new Vector3(5.2f, 2.65f, 0.12f), woodDark);
            Box("BackBarMirror", new Vector3(-2.2f, 1.85f, 4.30f), new Vector3(4.9f, 1.05f, 0.02f), mirror, 0.95f);
            string[] bottleColors = { "#3b6b3a", "#8a2b2b", "#d9a441", "#e9e4d8", "#2b4f7a", "#6a3a5a", "#c96f4a" };
            for (int r = 0; r < 2; r++)
            {
                float y = 1.42f + r * 0.52f;
                Box("BottleShelf", new Vector3(-2.2f, y - 0.02f, 4.2f), new Vector3(5.0f, 0.04f, 0.26f), woodDark);
                for (int i = 0; i < 15; i++)
                {
                    float x = -4.5f + i * 0.32f;
                    float h = 0.2f + ((i * 7 + r * 13) % 5) * 0.025f;
                    Cylinder("Bottle", new Vector3(x, y + h * 0.5f, 4.2f), 0.045f, h, Hex(bottleColors[(i + r * 3) % bottleColors.Length]), 0.75f);
                    Cylinder("BottleNeck", new Vector3(x, y + h + 0.035f, 4.2f), 0.018f, 0.07f, Hex("#2b2b2b"), 0.6f);
                }
            }

            // The counter: wood front with panels, zinc top, a brass foot rail.
            Box("CounterBody", new Vector3(-2.2f, 0.53f, 3.25f), new Vector3(4.6f, 1.05f, 0.8f), wood);
            Box("CounterTop", new Vector3(-2.2f, 1.08f, 3.22f), new Vector3(4.7f, 0.05f, 0.95f), zinc, 0.85f);
            for (int i = 0; i < 7; i++)
                Box("CounterPanel", new Vector3(-4.2f + i * 0.66f, 0.52f, 2.84f), new Vector3(0.3f, 0.8f, 0.02f), woodPanel);
            Box("CounterFootRail", new Vector3(-2.2f, 0.16f, 2.74f), new Vector3(4.6f, 0.04f, 0.04f), brass, 0.85f);

            // Chrome espresso machine with a red top, cups on top and steam.
            Box("EspressoBody", new Vector3(-3.3f, 1.33f, 3.35f), new Vector3(0.95f, 0.45f, 0.42f), Hex("#c8ced2"), 0.9f);
            Box("EspressoTop", new Vector3(-3.3f, 1.58f, 3.35f), new Vector3(0.95f, 0.05f, 0.42f), Hex("#b03a2e"), 0.5f);
            Box("EspressoGroup", new Vector3(-3.5f, 1.2f, 3.1f), new Vector3(0.12f, 0.08f, 0.12f), Hex("#2b2b2b"), 0.7f);
            Box("EspressoGroup", new Vector3(-3.1f, 1.2f, 3.1f), new Vector3(0.12f, 0.08f, 0.12f), Hex("#2b2b2b"), 0.7f);
            for (int i = 0; i < 4; i++)
                Cylinder("TopCup", new Vector3(-3.6f + i * 0.2f, 1.64f, 3.35f), 0.045f, 0.06f, Hex("#f6f3ea"), 0.6f);
            steam = new GameObject("Steam").transform;
            steam.SetParent(root, false);
            steam.localPosition = new Vector3(-3.3f, 1.15f, 3.08f);
            for (int i = 0; i < 5; i++)
            {
                Transform puff = Sphere("SteamPuff", Vector3.zero, 0.05f, new Color(1f, 1f, 1f), 0.1f, new Color(0.9f, 0.9f, 0.9f) * 0.4f);
                puff.SetParent(steam, false);
            }
            for (int i = 0; i < 3; i++) Cup(new Vector3(-2.6f + i * 0.22f, 1.11f, 3.3f));

            // Glass pastry case with cornetti, the till and today's paper.
            Box("PastryBase", new Vector3(-1.25f, 1.13f, 3.2f), new Vector3(1.1f, 0.06f, 0.46f), Hex("#efe6d4"));
            Box("PastryGlass", new Vector3(-1.25f, 1.31f, 3.2f), new Vector3(1.04f, 0.3f, 0.4f), Hex("#d6e8ec"), 0.9f,
                new Color(1f, 0.92f, 0.75f) * 0.25f);
            for (int i = 0; i < 5; i++)
                Sphere("Cornetto", new Vector3(-1.65f + i * 0.2f, 1.21f, 3.2f), 0.065f, Hex("#d9a441"));
            Box("Till", new Vector3(-0.15f, 1.2f, 3.3f), new Vector3(0.45f, 0.2f, 0.3f), Hex("#2b2f33"), 0.4f);
            Box("TillScreen", new Vector3(-0.15f, 1.36f, 3.25f), new Vector3(0.35f, 0.12f, 0.08f), Hex("#3a3f44"), 0.5f);
            Box("Newspaper", new Vector3(-0.65f, 1.115f, 3.1f), new Vector3(0.26f, 0.01f, 0.4f), Hex("#efe9dc"));

            // Price list on the back wall (right of the bar) and a notice board — crisp World-Space Canvas (zero overflow!)
            Box("MenuBoardFrame", new Vector3(1.9f, 2.25f, 4.42f), new Vector3(1.6f, 1.1f, 0.04f), woodDark);
            Box("MenuBoard", new Vector3(1.9f, 2.25f, 4.40f), new Vector3(1.48f, 0.98f, 0.02f), Hex("#1d2421"), 0.05f);
            BuildMenuBoardCanvas(new Vector3(1.9f, 2.25f, 4.385f));
            Box("NoticeBoard", new Vector3(3.9f, 2.0f, 4.42f), new Vector3(1.1f, 0.9f, 0.04f), Hex("#6b4a30"));
            for (int i = 0; i < 4; i++)
                Box("Notice", new Vector3(3.62f + (i % 2) * 0.55f, 2.17f - (i / 2) * 0.38f, 4.395f), new Vector3(0.38f, 0.28f, 0.01f),
                    i == 1 ? Hex("#f2d675") : Hex("#f6f1e4"));
            Box("SignBacking", new Vector3(-2.2f, 2.95f, 4.36f), new Vector3(2.6f, 0.46f, 0.04f), Hex("#5a1f1b"), 0.3f,
                new Color(0.25f, 0.08f, 0.06f) * 0.35f);
            BuildMainSignCanvas(new Vector3(-2.2f, 2.95f, 4.335f));

            // Marble bistro tables on dark iron feet: the player's (foreground), Luca's (next table), two empty ones.
            Table(new Vector3(-0.35f, 0f, -1.65f), iron, marble, iron);
            Cup(new Vector3(-0.2f, 0.77f, -1.45f));
            Table(new Vector3(1.0f, 0f, 0.55f), iron, marble, iron);
            Cup(new Vector3(0.82f, 0.77f, 0.42f));
            Box("LucaPhone", new Vector3(1.15f, 0.77f, 0.4f), new Vector3(0.08f, 0.01f, 0.15f), new Color(0.08f, 0.08f, 0.1f), 0.8f);
            Box("LucaNotebook", new Vector3(1.25f, 0.765f, 0.65f), new Vector3(0.25f, 0.02f, 0.32f), new Color(0.25f, 0.35f, 0.55f));
            Table(new Vector3(-1.8f, 0f, 0.9f), iron, marble, iron);
            Table(new Vector3(3.3f, 0f, 2.3f), iron, marble, iron);
            Table(new Vector3(3.4f, 0f, -0.9f), iron, marble, iron);

            // Bistro chairs: red seats on dark legs.
            Chair(new Vector3(-0.35f, 0f, -2.25f), 0f, chairRed);
            Chair(new Vector3(1.0f, 0f, 1.12f), 180f, chairRed);  // Luca's chair, facing his table and the player
            Chair(new Vector3(0.45f, 0f, 0.2f), 70f, chairRed);
            Chair(new Vector3(-1.8f, 0f, 1.45f), 180f, chairRed);
            Chair(new Vector3(-2.35f, 0f, 0.6f), 80f, chairRed);
            Chair(new Vector3(3.3f, 0f, 2.85f), 180f, chairRed);
            Chair(new Vector3(3.4f, 0f, -1.45f), 0f, chairRed);

            // Green pendant shades over the tables and the bar, warm lamp light and a cool window light.
            Pendant(new Vector3(1.0f, 0f, 0.55f), shade);
            Pendant(new Vector3(-1.8f, 0f, 0.9f), shade);
            Pendant(new Vector3(3.3f, 0f, 2.3f), shade);
            Pendant(new Vector3(-3.3f, 0f, 3.0f), shade);
            Pendant(new Vector3(-1.1f, 0f, 3.0f), shade);
            PointLight("FillLight", new Vector3(0f, 2.9f, 0f), Hex("#ffd7a0"), 1.0f, 10f);
            PointLight("BarLight", new Vector3(-2.2f, 2.6f, 2.4f), Hex("#ffd7a0"), 1.1f, 6.5f);
            PointLight("WindowLight", new Vector3(4.2f, 2.0f, 0.3f), new Color(0.80f, 0.88f, 1f), 1.3f, 6.5f);

            // Plants.
            Plant(new Vector3(-4.5f, 0f, -1.5f), terracotta, sage);
            Plant(new Vector3(4.5f, 0f, 4.0f), terracotta, sage);

            // People: Luca Ferri at the next table, the barista behind the counter.
            Transform lucaSeat = new GameObject("LucaFerri").transform;
            lucaSeat.SetParent(root, false);
            lucaSeat.localPosition = new Vector3(1.0f, 0f, 1.12f);
            lucaSeat.localRotation = Quaternion.Euler(0f, 180f, 0f);
            luca = OfficeHumanModelBuilder.Build(lucaSeat, false, 1.80f, 0);
            Tint(luca, 1, new Color(0.22f, 0.44f, 0.36f));   // green hoodie (his portrait)
            Tint(luca, 2, new Color(0.18f, 0.24f, 0.36f));   // jeans
            Tint(luca, 3, new Color(0.22f, 0.44f, 0.36f));   // no office shirt under the hoodie

            // Marta Bianchi (71), Day 3: the window table, a slice of cake, phone in hand.
            Transform martaSeat = new GameObject("MartaBianchi").transform;
            martaSeat.SetParent(root, false);
            martaSeat.localPosition = new Vector3(3.3f, 0f, 2.85f);
            martaSeat.localRotation = Quaternion.Euler(0f, 180f, 0f);
            marta = OfficeHumanModelBuilder.Build(martaSeat, true, 1.60f, 1); // variant 1: hair pulled back in a low bun
            Tint(marta, 1, new Color(0.52f, 0.40f, 0.58f));  // plum cardigan
            Tint(marta, 3, new Color(0.95f, 0.92f, 0.86f));  // cream blouse
            Tint(marta, 2, new Color(0.38f, 0.38f, 0.42f));  // grey skirt/trousers
            GreyHair(marta, new Color(0.80f, 0.80f, 0.82f));
            HideChild(marta.Visual, "CaseFolder");
            HideChild(marta.Visual, "CoffeeCup");
            marta.Visual.gameObject.SetActive(false);
            martaCake = new GameObject("MartaCake").transform;
            martaCake.SetParent(root, false);
            Transform plate = Cylinder("CakePlate", new Vector3(3.15f, 0.765f, 2.2f), 0.09f, 0.01f, Color.white, 0.6f);
            plate.SetParent(martaCake, true);
            Transform cake = Box("CakeSlice", new Vector3(3.15f, 0.80f, 2.2f), new Vector3(0.09f, 0.06f, 0.07f), new Color(0.93f, 0.80f, 0.60f));
            cake.SetParent(martaCake, true);
            Transform icing = Box("CakeIcing", new Vector3(3.15f, 0.835f, 2.2f), new Vector3(0.09f, 0.012f, 0.07f), new Color(0.98f, 0.95f, 0.92f));
            icing.SetParent(martaCake, true);
            Transform phone = Box("MartaPhone", new Vector3(3.42f, 0.77f, 2.15f), new Vector3(0.08f, 0.01f, 0.15f), new Color(0.12f, 0.12f, 0.14f), 0.8f);
            phone.SetParent(martaCake, true);
            Cup(new Vector3(3.45f, 0.77f, 2.35f));
            martaCake.gameObject.SetActive(false);

            Transform baristaSpot = new GameObject("Barista").transform;
            baristaSpot.SetParent(root, false);
            baristaSpot.localPosition = new Vector3(-2.3f, 0f, 3.9f);
            baristaSpot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            barista = OfficeHumanModelBuilder.Build(baristaSpot, true, 1.66f, 3);
            Tint(barista, 1, new Color(0.30f, 0.20f, 0.15f)); // brown apron
            Tint(barista, 3, new Color(0.96f, 0.95f, 0.92f)); // white shirt

            // things you can click in the café (yellow highlight + label on hover, like in Room 504).
            Clickable(baristaSpot, "cafe_barista", "Barista: order a coffee", new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 1.9f, 0.6f));
            Clickable(lucaSeat, "cafe_luca", "Luca Ferri", new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 1.5f, 0.7f));
            Clickable(martaSeat, "cafe_marta", "Marta Bianchi", new Vector3(0f, 0.75f, 0f), new Vector3(0.7f, 1.5f, 0.7f));
            Transform pastry = new GameObject("PastryCaseClick").transform;
            pastry.SetParent(root, false);
            pastry.localPosition = new Vector3(-1.25f, 1.25f, 3.2f);
            InteractableObject pastryIo = Clickable(pastry, "cafe_pastry", "Pastry case", Vector3.zero, new Vector3(1.15f, 0.45f, 0.5f));
            pastryIo.SetHighlightTargets(FindRenderers("PastryGlass", "Cornetto", "PastryBase"));
            Transform paper = new GameObject("NewspaperClick").transform;
            paper.SetParent(root, false);
            paper.localPosition = new Vector3(-0.65f, 1.13f, 3.1f);
            InteractableObject paperIo = Clickable(paper, "cafe_paper", "Today's paper", Vector3.zero, new Vector3(0.4f, 0.12f, 0.5f));
            paperIo.SetHighlightTargets(FindRenderers("Newspaper"));

            root.gameObject.SetActive(false);
        }

        private InteractableObject Clickable(Transform host, string id, string label, Vector3 center, Vector3 size)
        {
            BoxCollider bc = host.gameObject.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
            InteractableObject io = host.gameObject.AddComponent<InteractableObject>();
            io.interactableId = id;
            io.displayLabel = label;
            return io;
        }

        private Renderer[] FindRenderers(params string[] names)
        {
            var list = new List<Renderer>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                foreach (string n in names)
                    if (t.name == n && t.TryGetComponent(out Renderer r)) list.Add(r);
            return list.ToArray();
        }

        // ------------------------------------------------------------------ furniture

        private void Table(Vector3 at, Color wood, Color top, Color metal)
        {
            Cylinder("TableTop", at + new Vector3(0f, 0.74f, 0f), 0.42f, 0.04f, top, 0.6f);
            Cylinder("TableEdge", at + new Vector3(0f, 0.715f, 0f), 0.43f, 0.02f, wood);
            Cylinder("TableStem", at + new Vector3(0f, 0.37f, 0f), 0.035f, 0.7f, metal, 0.7f);
            Cylinder("TableFoot", at + new Vector3(0f, 0.015f, 0f), 0.24f, 0.03f, metal, 0.7f);
        }

        private void Chair(Vector3 at, float yaw, Color wood)
        {
            Transform chair = new GameObject("Chair").transform;
            chair.SetParent(root, false);
            chair.localPosition = at;
            chair.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Color legs = new Color(0.18f, 0.20f, 0.19f);
            Box("Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.05f, 0.42f), wood, 0.35f, null, chair);
            Box("BackTop", new Vector3(0f, 0.86f, -0.2f), new Vector3(0.42f, 0.12f, 0.03f), wood, 0.35f, null, chair);
            for (int x = -1; x <= 1; x += 2)
            {
                Box("BackPost", new Vector3(x * 0.19f, 0.66f, -0.2f), new Vector3(0.025f, 0.42f, 0.025f), legs, 0.5f, null, chair);
                for (int z = -1; z <= 1; z += 2)
                    Box("Leg", new Vector3(x * 0.18f, 0.22f, z * 0.18f), new Vector3(0.025f, 0.44f, 0.025f), legs, 0.5f, null, chair);
            }
        }

        private void Cup(Vector3 at)
        {
            Cylinder("Saucer", at + new Vector3(0f, 0.005f, 0f), 0.06f, 0.01f, Color.white, 0.6f);
            Cylinder("Cup", at + new Vector3(0f, 0.04f, 0f), 0.035f, 0.065f, Color.white, 0.6f);
            Cylinder("Coffee", at + new Vector3(0f, 0.072f, 0f), 0.03f, 0.004f, new Color(0.30f, 0.18f, 0.10f));
        }

        private void Pendant(Vector3 overTable, Color metal)
        {
            Cylinder("PendantCord", overTable + new Vector3(0f, 2.75f, 0f), 0.006f, 1.1f, new Color(0.1f, 0.1f, 0.1f));
            Cylinder("PendantShade", overTable + new Vector3(0f, 2.17f, 0f), 0.24f, 0.14f, metal, 0.6f);
            Cylinder("PendantCap", overTable + new Vector3(0f, 2.27f, 0f), 0.08f, 0.08f, metal, 0.6f);
            Sphere("PendantBulb", overTable + new Vector3(0f, 2.06f, 0f), 0.06f, new Color(1f, 0.95f, 0.8f), 0.2f, new Color(1f, 0.85f, 0.55f) * 2.2f);
            PointLight("PendantLight", overTable + new Vector3(0f, 1.95f, 0f), new Color(1f, 0.82f, 0.58f), 1.6f, 4.2f);
        }

        private void Plant(Vector3 at, Color pot, Color leaves)
        {
            Cylinder("Pot", at + new Vector3(0f, 0.25f, 0f), 0.22f, 0.5f, pot);
            Sphere("Leaves", at + new Vector3(0f, 0.8f, 0f), 0.42f, leaves);
            Sphere("Leaves", at + new Vector3(0.15f, 1.1f, 0.05f), 0.3f, leaves * 0.9f);
        }

        // ------------------------------------------------------------------ building blocks

        private Transform Box(string name, Vector3 localPos, Vector3 size, Color color, float smooth = 0.25f,
                              Color? emission = null, Transform parent = null)
        {
            return Primitive(PrimitiveType.Cube, name, localPos, size, color, smooth, emission, parent);
        }

        private Transform Cylinder(string name, Vector3 localPos, float radius, float height, Color color, float smooth = 0.25f)
        {
            return Primitive(PrimitiveType.Cylinder, name, localPos, new Vector3(radius * 2f, height * 0.5f, radius * 2f), color, smooth, null, null);
        }

        private Transform Sphere(string name, Vector3 localPos, float radius, Color color, float smooth = 0.25f, Color? emission = null)
        {
            return Primitive(PrimitiveType.Sphere, name, localPos, Vector3.one * radius * 2f, color, smooth, emission, null);
        }

        private Transform Primitive(PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Color color,
                                    float smooth, Color? emission, Transform parent)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c); // decoration only: nothing in the café is clickable
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Mat(color, smooth, emission);
            return go.transform;
        }

        private Material Mat(Color color, float smooth, Color? emission)
        {
            string key = ColorUtility.ToHtmlStringRGB(color) + smooth.ToString("0.00") +
                         (emission.HasValue ? ColorUtility.ToHtmlStringRGB(emission.Value) + emission.Value.maxColorComponent.ToString("0.0") : "");
            if (materials.TryGetValue(key, out Material cached)) return cached;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            materials[key] = m;
            owned.Add(m);
            return m;
        }

        private static Color Hex(string html)
        {
            return ColorUtility.TryParseHtmlString(html, out Color c) ? c : Color.magenta;
        }

        private void PointLight(string name, Vector3 localPos, Color color, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private Font LoadCafeFont(string[] names, int size)
        {
            try
            {
                Font f = Font.CreateDynamicFontFromOSFont(names, size);
                if (f != null) return f;
            }
            catch { }
            return CaseUI.UIFont;
        }

        private RectTransform CreateWorldSignCanvas(string name, Vector3 localPos, Quaternion rot, float widthMeters, float heightMeters, float pxWidth, float pxHeight)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(pxWidth, pxHeight);
            rt.localScale = new Vector3(widthMeters / pxWidth, heightMeters / pxHeight, 1f);
            return rt;
        }

        private static Text AddCanvasText(Transform parent, Font font, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            GameObject go = new GameObject("Txt", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Option A (Milanese Wine & Brass): main bar sign with double brass frame and zero overflow.</summary>
        private void BuildMainSignCanvas(Vector3 localPos)
        {
            Font serif = LoadCafeFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 56);
            Font sans = LoadCafeFont(new[] { "Segoe UI", "Arial" }, 24);
            Color gold = Hex("#c9a64a");
            Color cream = Hex("#f7dfb3");

            RectTransform rt = CreateWorldSignCanvas("MainSignCanvas", localPos, Quaternion.identity, 2.52f, 0.42f, 900f, 150f);
            RectTransform bg = CaseUI.MakePanel(rt, "Bg", Hex("#5a1f1b"), false);
            CaseUI.Fill(bg);
            Outline o1 = bg.gameObject.AddComponent<Outline>();
            o1.effectColor = gold; o1.effectDistance = new Vector2(4f, -4f);

            RectTransform inner = CaseUI.MakePanel(bg, "Inner", Hex("#521b18"), false);
            CaseUI.Fill(inner, 10f);
            Outline o2 = inner.gameObject.AddComponent<Outline>();
            o2.effectColor = new Color(gold.r, gold.g, gold.b, 0.55f); o2.effectDistance = new Vector2(2f, -2f);

            Text title = AddCanvasText(inner, serif, "CAFFÈ AURORA", 62, FontStyle.Bold, cream, TextAnchor.MiddleCenter);
            RectTransform tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.30f); tr.anchorMax = new Vector2(1f, 0.98f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;

            Text sub = AddCanvasText(inner, sans, "MEDORA  ·  DAL 1968", 20, FontStyle.Bold, Hex("#d8b982"), TextAnchor.MiddleCenter);
            RectTransform sr = sub.rectTransform;
            sr.anchorMin = new Vector2(0f, 0.04f); sr.anchorMax = new Vector2(1f, 0.34f);
            sr.offsetMin = sr.offsetMax = Vector2.zero;
        }

        /// <summary>Option A (Milanese Chalkboard): crisp 2-column aligned price list with zero overflow.</summary>
        private void BuildMenuBoardCanvas(Vector3 localPos)
        {
            Font serif = LoadCafeFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 34);
            Font mono = LoadCafeFont(new[] { "Consolas", "Segoe UI", "Arial" }, 30);
            Color gold = Hex("#e6c77e");
            Color chalk = Hex("#f3ead6");

            RectTransform rt = CreateWorldSignCanvas("MenuBoardCanvas", localPos, Quaternion.identity, 1.44f, 0.94f, 620f, 405f);
            RectTransform bg = CaseUI.MakePanel(rt, "ChalkBg", Hex("#1d2421"), false);
            CaseUI.Fill(bg);
            RectTransform inner = CaseUI.MakePanel(bg, "InnerFrame", Hex("#1a201d"), false);
            CaseUI.Fill(inner, 14f);
            Outline o = inner.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.79f, 0.65f, 0.29f, 0.45f); o.effectDistance = new Vector2(2f, -2f);

            Text hdr = AddCanvasText(inner, serif, "LISTINO PREZZI", 34, FontStyle.Bold, gold, TextAnchor.MiddleCenter);
            RectTransform hr = hdr.rectTransform;
            hr.anchorMin = new Vector2(0f, 0.78f); hr.anchorMax = new Vector2(1f, 0.97f);
            hr.offsetMin = hr.offsetMax = Vector2.zero;

            RectTransform rule = CaseUI.MakePanel(inner, "Rule", new Color(0.79f, 0.65f, 0.29f, 0.55f), false);
            rule.anchorMin = new Vector2(0.08f, 0.76f); rule.anchorMax = new Vector2(0.92f, 0.76f);
            rule.sizeDelta = new Vector2(0f, 2f); rule.anchoredPosition = Vector2.zero;

            string[] items = { "Espresso", "Cappuccino", "Cornetto", "Spremuta", "Torta del Giorno" };
            string[] prices = { "€ 1.20", "€ 1.60", "€ 1.30", "€ 2.50", "€ 3.20" };

            for (int i = 0; i < items.Length; i++)
            {
                float yTop = 0.72f - i * 0.132f;
                float yBot = yTop - 0.125f;

                Text left = AddCanvasText(inner, serif, items[i], 28, FontStyle.Normal, chalk, TextAnchor.MiddleLeft);
                RectTransform lr = left.rectTransform;
                lr.anchorMin = new Vector2(0.08f, yBot); lr.anchorMax = new Vector2(0.68f, yTop);
                lr.offsetMin = lr.offsetMax = Vector2.zero;

                Text right = AddCanvasText(inner, mono, prices[i], 27, FontStyle.Bold, gold, TextAnchor.MiddleRight);
                RectTransform rr = right.rectTransform;
                rr.anchorMin = new Vector2(0.68f, yBot); rr.anchorMax = new Vector2(0.92f, yTop);
                rr.offsetMin = rr.offsetMax = Vector2.zero;
            }
        }

        private void BuildWindowLettering(Vector3 localPos, Quaternion rot, Color brass)
        {
            // gold-leaf lettering painted on the outside of the glass. Seen from inside it reads mirrored,
            // slightly see-through, with a thin dark outline like real sign-writing.
            Font serif = LoadCafeFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 56);
            RectTransform rt = CreateWorldSignCanvas("WindowLetteringCanvas", localPos, rot, 1.42f, 0.62f, 568f, 248f);
            rt.localScale = new Vector3(-Mathf.Abs(rt.localScale.x), rt.localScale.y, 1f); // mirrored: we are inside

            Color leaf = new Color(brass.r * 1.05f, brass.g * 0.98f, brass.b * 0.80f, 0.86f);
            Color outline = new Color(0.20f, 0.12f, 0.05f, 0.75f);

            Text title = AddCanvasText(rt, serif, "Caffè Aurora", 76, FontStyle.BoldAndItalic, leaf, TextAnchor.MiddleCenter);
            RectTransform tr = title.rectTransform;
            tr.anchorMin = new Vector2(0f, 0.40f); tr.anchorMax = new Vector2(1f, 1f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            Outline to = title.gameObject.AddComponent<Outline>();
            to.effectColor = outline; to.effectDistance = new Vector2(2f, -2f);

            RectTransform rule = CaseUI.MakePanel(rt, "GoldRule", leaf, false);
            rule.anchorMin = new Vector2(0.22f, 0.36f); rule.anchorMax = new Vector2(0.78f, 0.36f);
            rule.sizeDelta = new Vector2(0f, 3f); rule.anchoredPosition = Vector2.zero;

            Text sub = AddCanvasText(rt, serif, "BAR  ·  PASTICCERIA  ·  DAL 1968", 24, FontStyle.Bold, leaf, TextAnchor.MiddleCenter);
            RectTransform sr = sub.rectTransform;
            sr.anchorMin = new Vector2(0f, 0.08f); sr.anchorMax = new Vector2(1f, 0.32f);
            sr.offsetMin = sr.offsetMax = Vector2.zero;
            Outline so = sub.gameObject.AddComponent<Outline>();
            so.effectColor = outline; so.effectDistance = new Vector2(1f, -1f);
        }

        /// <summary>Plain grey hair: drop the rig's hair texture (material 7) and colour it.</summary>
        private static void GreyHair(OfficeHumanModelBuilder.Rig rig, Color color)
        {
            int found = 0;
            foreach (UnityEngine.Object o in rig.Assets)
            {
                if (!(o is Material m)) continue;
                if (found == 7)
                {
                    m.SetTexture("_BaseMap", null);
                    m.SetColor("_BaseColor", color);
                    return;
                }
                found++;
            }
        }

        private static void HideChild(Transform root, string childName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == childName) t.gameObject.SetActive(false);
        }

        /// <summary>Recolours one of the rig's materials: 0 skin, 1 jacket, 2 trousers, 3 shirt, 4 shoes, 5 hair.</summary>
        private static void Tint(OfficeHumanModelBuilder.Rig rig, int materialIndex, Color color)
        {
            int found = 0;
            foreach (UnityEngine.Object o in rig.Assets)
            {
                if (!(o is Material m)) continue;
                if (found == materialIndex)
                {
                    m.SetColor("_BaseColor", color);
                    return;
                }
                found++;
            }
        }

        // ------------------------------------------------------------------ fade + caption overlay

        private void BuildFadeOverlay()
        {
            if (fadeGroup != null) return;
            Canvas canvas = CaseUI.CreateCanvas("Day2_CafeFade", 900);
            canvas.transform.SetParent(transform, false);
            RectTransform black = CaseUI.MakePanel(canvas.transform, "Black", new Color(0.04f, 0.05f, 0.08f, 1f));
            CaseUI.Fill(black);
            fadeGroup = black.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;

            captionTitle = CaseUI.MakeText(canvas.transform, "", 34, new Color(1f, 0.90f, 0.70f), TextAnchor.MiddleCenter);
            RectTransform ct = captionTitle.rectTransform;
            ct.anchorMin = new Vector2(0f, 0f);
            ct.anchorMax = new Vector2(1f, 0f);
            ct.pivot = new Vector2(0.5f, 0f);
            ct.sizeDelta = new Vector2(0f, 50f);
            ct.anchoredPosition = new Vector2(0f, 92f);
            captionTitle.fontStyle = FontStyle.Bold;
            AddShadow(captionTitle);

            captionSub = CaseUI.MakeText(canvas.transform, "", 18, Color.white, TextAnchor.MiddleCenter);
            RectTransform cs = captionSub.rectTransform;
            cs.anchorMin = new Vector2(0f, 0f);
            cs.anchorMax = new Vector2(1f, 0f);
            cs.pivot = new Vector2(0.5f, 0f);
            cs.sizeDelta = new Vector2(-200f, 40f);
            cs.anchoredPosition = new Vector2(0f, 56f);
            AddShadow(captionSub);
            SetCaptionAlpha(0f);

            // you leave the café yourself, with this button (bottom right).
            Button back = CaseUI.MakeButton(canvas.transform, "←   Back to the office", new Color(0.39f, 0.12f, 0.17f, 0.96f), Color.white, () =>
            {
                if (busy || !inside) return;
                SoundManager.Instance?.Play("ui_click", 0.5f);
                Action cb = backAction;
                SetBackButton(false, null);
                cb?.Invoke();
            }, 54f, 20);
            RectTransform br = back.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(1f, 0f);
            br.pivot = new Vector2(1f, 0f);
            br.sizeDelta = new Vector2(320f, 58f);
            br.anchoredPosition = new Vector2(-34f, 34f);
            Sprite rounded = Case01IconLibrary.CrispCardSprite;
            if (rounded != null) { Image bi = back.GetComponent<Image>(); bi.sprite = rounded; bi.type = Image.Type.Sliced; }
            Outline bo = back.gameObject.AddComponent<Outline>();
            bo.effectColor = new Color(0.96f, 0.82f, 0.46f, 1f); bo.effectDistance = new Vector2(2f, -2f);
            backButton = back.gameObject;
            backOutline = bo;
            backButton.SetActive(false);
        }

        private GameObject backButton;
        private Outline backOutline;
        private Action backAction;

        /// <summary>Shows (or hides) "Back to the office" at the bottom right. onBack runs the walk back.</summary>
        public static void SetBackButton(bool show, Action onBack)
        {
            if (Instance == null || Instance.backButton == null) { if (show) onBack?.Invoke(); return; }
            Instance.backAction = show ? onBack : null;
            Instance.backButton.SetActive(show);
            if (show) Instance.backButton.transform.SetAsLastSibling();
        }

        /// <summary>The café panel (Luca/Marta) is open: hide the button for a moment so it doesn't sit on top.</summary>
        public static void HideBackButtonWhilePanel(bool panelOpen)
        {
            if (Instance == null || Instance.backButton == null || Instance.backAction == null) return;
            Instance.backButton.SetActive(!panelOpen);
        }

        private static void AddShadow(Text t)
        {
            Shadow s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.85f);
            s.effectDistance = new Vector2(2f, -2f);
        }

        private IEnumerator Fade(float from, float to)
        {
            fadeGroup.blocksRaycasts = true;
            float t = 0f;
            while (t < FadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                fadeGroup.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / FadeSeconds));
                yield return null;
            }
            fadeGroup.alpha = to;
            fadeGroup.blocksRaycasts = to > 0.01f;
        }

        private IEnumerator FadeCaption(float from, float to)
        {
            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                SetCaptionAlpha(Mathf.Lerp(from, to, t / 0.45f));
                yield return null;
            }
            SetCaptionAlpha(to);
        }

        private void SetCaptionAlpha(float a)
        {
            if (captionTitle == null) return;
            Color c1 = captionTitle.color; c1.a = a; captionTitle.color = c1;
            Color c2 = captionSub.color; c2.a = a; captionSub.color = c2;
        }
    }
}
