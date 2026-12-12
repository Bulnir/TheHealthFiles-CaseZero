using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4, Day 2 (Screenplay 2.6): Caffè Aurora as its own 3D place. The player leaves Room 504 through the glass
    /// door, the screen fades, and the camera sits at a small table in the café: counter, espresso machine, pastry
    /// case, menu board, pendant lamps, a barista behind the counter and a guest:
    /// Luca Ferri at the next table (Day 2, 12:00) or Marta Bianchi at the window table (Day 3, 15:00, WP5).
    /// LucaCafePanel (the search results) then opens on top of the café. Leaving fades back to the desk.
    ///
    /// Everything is built by code, far away from the office (zero edits to OfficeScene.unity), and only once.
    /// The office camera is borrowed through CameraViewpointController.SetTemporaryOverridePose.
    /// Without an office camera (the WP4 test scene) Enter/Exit simply run their callbacks.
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
        public static void Exit(string leavingLine, Action onBack)
        {
            if (Instance == null || !Instance.inside)
            {
                onBack?.Invoke();
                return;
            }
            Instance.StartCoroutine(Instance.ExitRoutine(leavingLine, onBack));
        }

        private static CafeAuroraScene Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("WP4_CafeAuroraScene");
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

        private IEnumerator ExitRoutine(string leavingLine, Action onBack)
        {
            if (busy) yield break;
            busy = true;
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
                cam.IsCameraLockedByModal = false;
                cam.JumpToViewpointImmediate("Desk");
            }
            inside = false;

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

            Color cream = new Color(0.94f, 0.89f, 0.80f);
            Color terracotta = new Color(0.72f, 0.42f, 0.30f);
            Color tileLight = new Color(0.93f, 0.88f, 0.79f);
            Color walnut = new Color(0.33f, 0.21f, 0.14f);
            Color oak = new Color(0.60f, 0.43f, 0.28f);
            Color marble = new Color(0.92f, 0.91f, 0.88f);
            Color sage = new Color(0.43f, 0.55f, 0.45f);
            Color brass = new Color(0.80f, 0.63f, 0.33f);
            Color chalk = new Color(0.13f, 0.17f, 0.15f);

            // Room shell (9 x 9 m, 3.3 m high). The roof keeps the sun out: the light comes from the lamps.
            for (int x = -5; x < 5; x++)
                for (int z = -4; z < 5; z++)
                    Box("FloorTile", new Vector3(x + 0.5f, -0.05f, z), new Vector3(1f, 0.1f, 1f),
                        ((x + z) & 1) == 0 ? terracotta : tileLight, 0.3f);
            Box("Ceiling", new Vector3(0f, 3.3f, 0.25f), new Vector3(10f, 0.1f, 9.5f), new Color(0.97f, 0.95f, 0.90f));
            Box("WallBack", new Vector3(0f, 1.65f, 4.55f), new Vector3(10f, 3.3f, 0.2f), cream);
            Box("WallLeft", new Vector3(-5.05f, 1.65f, 0.25f), new Vector3(0.2f, 3.3f, 9.5f), cream);
            Box("WallFront", new Vector3(0f, 1.65f, -4.55f), new Vector3(10f, 3.3f, 0.2f), cream);
            Box("WainscotBack", new Vector3(0f, 0.5f, 4.43f), new Vector3(10f, 1.0f, 0.05f), sage);
            Box("WainscotLeft", new Vector3(-4.93f, 0.5f, 0.25f), new Vector3(0.05f, 1.0f, 9.5f), sage);
            Box("PictureRail", new Vector3(0f, 2.2f, 4.42f), new Vector3(10f, 0.05f, 0.04f), walnut);

            // Right wall: a big street window (bright panes) with dark mullions.
            Box("WallRightLow", new Vector3(5.05f, 0.45f, 0.25f), new Vector3(0.2f, 0.9f, 9.5f), cream);
            Box("WallRightHigh", new Vector3(5.05f, 2.95f, 0.25f), new Vector3(0.2f, 0.7f, 9.5f), cream);
            Box("WindowDaylight", new Vector3(5.1f, 1.75f, 0.25f), new Vector3(0.05f, 1.7f, 9.5f),
                new Color(0.80f, 0.90f, 0.98f), 0.1f, new Color(0.75f, 0.86f, 0.97f) * 1.4f);
            for (int i = 0; i < 6; i++)
                Box("Mullion", new Vector3(5.0f, 1.75f, -4.2f + i * 1.75f), new Vector3(0.08f, 1.7f, 0.08f), walnut);
            Box("WindowSill", new Vector3(4.92f, 0.92f, 0.25f), new Vector3(0.2f, 0.05f, 9.5f), walnut);
            TextLabel("WindowLettering", new Vector3(4.98f, 2.35f, 1.2f), Quaternion.Euler(0f, 90f, 0f),
                "CAFFÈ AURORA", 0.07f, new Color(0.62f, 0.45f, 0.20f));

            // Counter along the back, left side.
            Box("CounterBody", new Vector3(-2.2f, 0.55f, 3.25f), new Vector3(4.4f, 1.1f, 0.8f), walnut);
            Box("CounterTop", new Vector3(-2.2f, 1.13f, 3.22f), new Vector3(4.6f, 0.06f, 0.95f), marble, 0.6f);
            for (int i = 0; i < 6; i++)
                Box("CounterPanel", new Vector3(-4.0f + i * 0.72f, 0.55f, 2.84f), new Vector3(0.6f, 0.8f, 0.02f), oak);
            Box("CounterFootRail", new Vector3(-2.2f, 0.18f, 2.72f), new Vector3(4.4f, 0.04f, 0.04f), brass, 0.8f);

            // Espresso machine with steam, cups, pastry case.
            Box("EspressoBody", new Vector3(-3.3f, 1.4f, 3.35f), new Vector3(0.75f, 0.48f, 0.45f), new Color(0.75f, 0.76f, 0.78f), 0.85f);
            Box("EspressoTop", new Vector3(-3.3f, 1.66f, 3.35f), new Vector3(0.8f, 0.04f, 0.5f), new Color(0.55f, 0.15f, 0.13f), 0.5f);
            Box("EspressoGroup", new Vector3(-3.3f, 1.26f, 3.1f), new Vector3(0.14f, 0.08f, 0.12f), new Color(0.2f, 0.2f, 0.22f), 0.7f);
            steam = new GameObject("Steam").transform;
            steam.SetParent(root, false);
            steam.localPosition = new Vector3(-3.3f, 1.2f, 3.08f);
            for (int i = 0; i < 5; i++)
            {
                Transform puff = Sphere("SteamPuff", Vector3.zero, 0.05f, new Color(1f, 1f, 1f), 0.1f, new Color(0.9f, 0.9f, 0.9f) * 0.4f);
                puff.SetParent(steam, false);
            }
            for (int i = 0; i < 3; i++) Cup(new Vector3(-2.6f + i * 0.22f, 1.16f, 3.3f));
            Box("PastryCase", new Vector3(-1.25f, 1.36f, 3.15f), new Vector3(1.3f, 0.42f, 0.62f),
                new Color(0.98f, 0.92f, 0.78f), 0.4f, new Color(1f, 0.85f, 0.55f) * 0.55f);
            for (int i = 0; i < 4; i++)
                Sphere("Cornetto", new Vector3(-1.7f + i * 0.3f, 1.3f, 3.1f), 0.07f, new Color(0.85f, 0.58f, 0.27f));

            // Back wall: shelves with jars, menu board, sign.
            for (int s = 0; s < 2; s++)
            {
                float y = 1.55f + s * 0.45f;
                Box("Shelf", new Vector3(-2.6f, y, 4.33f), new Vector3(2.6f, 0.04f, 0.25f), oak);
                for (int j = 0; j < 7; j++)
                    Cylinder("Jar", new Vector3(-3.7f + j * 0.36f, y + 0.12f, 4.33f), 0.07f, 0.2f,
                             Color.HSVToRGB(0.05f + 0.08f * ((j + s) % 5), 0.45f, 0.75f), 0.5f);
            }
            Box("MenuBoardFrame", new Vector3(-2.3f, 2.68f, 4.42f), new Vector3(2.5f, 0.95f, 0.04f), walnut);
            Box("MenuBoard", new Vector3(-2.3f, 2.68f, 4.40f), new Vector3(2.35f, 0.82f, 0.02f), chalk, 0.05f);
            TextLabel("MenuTitle", new Vector3(-2.3f, 2.95f, 4.38f), Quaternion.identity, "MENU", 0.045f, new Color(0.95f, 0.93f, 0.85f));
            TextLabel("MenuItems", new Vector3(-2.3f, 2.6f, 4.38f), Quaternion.identity,
                "Espresso  1.20     Cappuccino  1.60\nCornetto  1.30     Spremuta  2.50", 0.028f, new Color(0.95f, 0.93f, 0.85f));
            Box("SignBacking", new Vector3(2.2f, 2.6f, 4.42f), new Vector3(3.0f, 0.7f, 0.04f),
                new Color(0.32f, 0.14f, 0.12f), 0.3f, new Color(0.25f, 0.08f, 0.06f) * 0.4f);
            TextLabel("Sign", new Vector3(2.2f, 2.62f, 4.39f), Quaternion.identity, "Caffè Aurora", 0.075f, new Color(1f, 0.86f, 0.55f));

            // Tables: the player's (foreground), Luca's (next table), two empty ones.
            Table(new Vector3(-0.35f, 0f, -1.65f), oak, marble, brass);
            Cup(new Vector3(-0.2f, 0.77f, -1.45f));
            Table(new Vector3(1.0f, 0f, 0.55f), oak, marble, brass);
            Cup(new Vector3(0.82f, 0.77f, 0.42f));
            Box("LucaPhone", new Vector3(1.15f, 0.77f, 0.4f), new Vector3(0.08f, 0.01f, 0.15f), new Color(0.08f, 0.08f, 0.1f), 0.8f);
            Box("LucaNotebook", new Vector3(1.25f, 0.765f, 0.65f), new Vector3(0.25f, 0.02f, 0.32f), new Color(0.25f, 0.35f, 0.55f));
            Table(new Vector3(-1.8f, 0f, 0.9f), oak, marble, brass);
            Table(new Vector3(3.3f, 0f, 2.3f), oak, marble, brass);
            Table(new Vector3(3.4f, 0f, -0.9f), oak, marble, brass);

            Chair(new Vector3(-0.35f, 0f, -2.25f), 0f, walnut);
            Chair(new Vector3(1.0f, 0f, 1.12f), 180f, walnut);  // Luca's chair, facing his table and the player
            Chair(new Vector3(0.45f, 0f, 0.2f), 70f, walnut);
            Chair(new Vector3(-1.8f, 0f, 1.45f), 180f, walnut);
            Chair(new Vector3(-2.35f, 0f, 0.6f), 80f, walnut);
            Chair(new Vector3(3.3f, 0f, 2.85f), 180f, walnut);
            Chair(new Vector3(3.4f, 0f, -1.45f), 0f, walnut);

            // Pendant lamps over the tables + a soft fill light and a cool window light.
            Pendant(new Vector3(1.0f, 0f, 0.55f), brass);
            Pendant(new Vector3(-1.8f, 0f, 0.9f), brass);
            Pendant(new Vector3(3.3f, 0f, 2.3f), brass);
            Pendant(new Vector3(-2.2f, 0f, 3.1f), brass);
            PointLight("FillLight", new Vector3(0f, 2.9f, 0f), new Color(1f, 0.90f, 0.78f), 1.1f, 10f);
            PointLight("WindowLight", new Vector3(4.2f, 2.0f, 0.3f), new Color(0.80f, 0.88f, 1f), 1.4f, 6.5f);

            // Plants.
            Plant(new Vector3(-4.5f, 0f, 4.0f), terracotta, sage);
            Plant(new Vector3(4.5f, 0f, 4.0f), terracotta, sage);
            Plant(new Vector3(-4.5f, 0f, -1.5f), terracotta, sage);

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

            root.gameObject.SetActive(false);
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
            Box("Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.42f), wood, 0.3f, null, chair);
            Box("Back", new Vector3(0f, 0.72f, -0.2f), new Vector3(0.42f, 0.5f, 0.03f), wood, 0.3f, null, chair);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Box("Leg", new Vector3(x * 0.18f, 0.22f, z * 0.18f), new Vector3(0.03f, 0.44f, 0.03f), wood, 0.3f, null, chair);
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
            Cylinder("PendantShade", overTable + new Vector3(0f, 2.15f, 0f), 0.2f, 0.16f, metal, 0.7f);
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

        private void TextLabel(string name, Vector3 localPos, Quaternion rotation, string text, float charSize, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation;
            TextMesh tm = go.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = charSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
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
            Canvas canvas = WP4UI.CreateCanvas("WP4_CafeFade", 900);
            canvas.transform.SetParent(transform, false);
            RectTransform black = WP4UI.MakePanel(canvas.transform, "Black", new Color(0.04f, 0.05f, 0.08f, 1f));
            WP4UI.Fill(black);
            fadeGroup = black.gameObject.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;

            captionTitle = WP4UI.MakeText(canvas.transform, "", 34, new Color(1f, 0.90f, 0.70f), TextAnchor.MiddleCenter);
            RectTransform ct = captionTitle.rectTransform;
            ct.anchorMin = new Vector2(0f, 0f);
            ct.anchorMax = new Vector2(1f, 0f);
            ct.pivot = new Vector2(0.5f, 0f);
            ct.sizeDelta = new Vector2(0f, 50f);
            ct.anchoredPosition = new Vector2(0f, 92f);
            captionTitle.fontStyle = FontStyle.Bold;
            AddShadow(captionTitle);

            captionSub = WP4UI.MakeText(canvas.transform, "", 18, Color.white, TextAnchor.MiddleCenter);
            RectTransform cs = captionSub.rectTransform;
            cs.anchorMin = new Vector2(0f, 0f);
            cs.anchorMax = new Vector2(1f, 0f);
            cs.pivot = new Vector2(0.5f, 0f);
            cs.sizeDelta = new Vector2(-200f, 40f);
            cs.anchoredPosition = new Vector2(0f, 56f);
            AddShadow(captionSub);
            SetCaptionAlpha(0f);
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
