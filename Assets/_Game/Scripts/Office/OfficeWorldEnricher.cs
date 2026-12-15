using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HealthFiles
{
    /// <summary>
    /// Runtime 3D Office Enricher (keeps OfficeScene.unity untouched for clean team collaboration!).
    /// - Rebuilds Cabinet Drawer B-01 & B-03 interiors with distinct 3D props and useful collectible items.
    /// - Rebuilds OfficeBookcase with realistic varied book sizes, horizontal stacks, magazine holders, planter & photo frame.
    /// - Wires the Office Entrance Door ('office_door') for Day 1 exit & Day 2 transition.
    /// </summary>
    public class OfficeWorldEnricher : MonoBehaviour
    {
        public static OfficeWorldEnricher Instance { get; private set; }

        private readonly List<Material> runtimeMats = new List<Material>();
        private readonly List<Texture2D> runtimeTextures = new List<Texture2D>();
        private readonly List<Material> eveningCityWindowMats = new List<Material>();
        private readonly List<Renderer> eveningBeaconRenderers = new List<Renderer>();
        private readonly List<Light> eveningStreetLights = new List<Light>();

        private GameObject cheatCardObj;
        private GameObject espressoPodObj;
        private GameObject prevNoteObj;
        private GameObject archiveEnvelopeObj;
        private GameObject coffeeLiquidGroup;
        private Text phoneLcdTopLeft;
        private Text phoneLcdTopRight;
        private Text phoneLcdNumber;
        private Text phoneLcdSub;
        private Image phoneLcdBg;
        private InteractableObject officeDoorInteractable;
        private Light doorExitBeaconLight;
        private Transform switchPaddleL;
        private Transform switchPaddleR;
        private Renderer switchNightLed;

        public Transform DoorSwingPivot { get; private set; }

        private bool isEditorBuild;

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
            OfficeTV.EnsureExists(); // the ceiling TV hangs in Room 504 from the first day (off until Friday)
            MusicDirector.EnsureExists(); // quiet background music (office / café)
            isEditorBuild = false;
            UpgradeCabinetDrawers();
            UpgradeBookcase();
            UpgradeWaterCooler();
            UpgradeVendingMachine();
            UpgradeDeskHandles();
            UpgradeCoffeeMug();
            UpgradeClipboardText();
            UpgradeCitySkyline();
            BuildPhoneLcdDisplay();
            BuildOfficeLightSwitch();
            SetupOfficeEntranceDoor();
            CorridorEnricher.EnsureBuilt();
            OfficeBackWallEnricher.EnsureBuilt();

            // Upgrades above add new child meshes (water cooler, vending machine, mug, bookcase...) after
            // InteractableObject.Awake cached its materials, so those parts would not glow on hover. Refresh.
            foreach (InteractableObject io in FindObjectsByType<InteractableObject>(FindObjectsSortMode.None))
            {
                io.RefreshCachedRenderers();
            }
        }

        /// <summary>
        /// Safely applies the final Bookcase, Cabinet Drawer, Water Cooler, Vending, Skyline, Mug & Light Switch visuals directly in Edit Mode
        /// so Unity Scene View always displays the final office layout.
        /// </summary>
        public static void BuildEditorPreviewInScene()
        {
            GameObject tempHost = new GameObject("__TempWorldEnricher");
            tempHost.hideFlags = HideFlags.HideAndDontSave;
            OfficeWorldEnricher enricher = tempHost.AddComponent<OfficeWorldEnricher>();
            enricher.isEditorBuild = true;
            enricher.UpgradeCabinetDrawers();
            enricher.UpgradeBookcase();
            enricher.UpgradeWaterCooler();
            enricher.UpgradeVendingMachine();
            enricher.UpgradeDeskHandles();
            enricher.UpgradeCoffeeMug();
            enricher.UpgradeClipboardText();
            enricher.UpgradeCitySkyline();
            enricher.BuildPhoneLcdDisplay();
            enricher.BuildOfficeLightSwitch();
            CorridorEnricher.EnsureBuilt();
            enricher.runtimeMats.Clear();// keep materials alive on Edit-Mode preview meshes
            enricher.runtimeTextures.Clear();
            DestroyImmediate(tempHost);
        }

        public void SetDoorBeaconActive(bool active)
        {
            if (doorExitBeaconLight != null) doorExitBeaconLight.enabled = active;
            if (officeDoorInteractable != null)
            {
                officeDoorInteractable.displayLabel = active
                    ? "Leave Office — End Day 1 & Head Home"
                    : "Office Entrance Door (Room 504)";
            }
        }

        private void OnDestroy()
        {
            foreach (Material m in runtimeMats)
            {
                if (m != null) Destroy(m);
            }
            runtimeMats.Clear();
            foreach (Texture2D tex in runtimeTextures)
            {
                if (tex != null) Destroy(tex);
            }
            runtimeTextures.Clear();
        }

        public void MarkDrawerItemCollected(string itemId)
        {
            if (itemId == "drawer_it_cheatcard" && cheatCardObj != null) cheatCardObj.SetActive(false);
            else if (itemId == "drawer_espresso_pod" && espressoPodObj != null) espressoPodObj.SetActive(false);
            else if (itemId == "drawer_prev_note" && prevNoteObj != null) prevNoteObj.SetActive(false);
            else if (itemId == "cabinet_archive_letter_2024" && archiveEnvelopeObj != null) archiveEnvelopeObj.SetActive(false);
        }

        public void ResetDrawerItemsForShiftRestart()
        {
            if (cheatCardObj != null && (Case01ShiftManager.Instance == null || !Case01ShiftManager.Instance.HasBreachCheatCard))
                cheatCardObj.SetActive(true);
            if (espressoPodObj != null && (Case01ShiftManager.Instance == null || (!Case01ShiftManager.Instance.HasPocketCoffeeInInventory && !Case01ShiftManager.Instance.HasUsedPocketCoffee)))
                espressoPodObj.SetActive(true);
            if (prevNoteObj != null)
                prevNoteObj.SetActive(true);
            if (archiveEnvelopeObj != null)
                archiveEnvelopeObj.SetActive(true);

            foreach (SlidingDrawer sd in FindObjectsByType<SlidingDrawer>(FindObjectsSortMode.None))
            {
                sd?.RefreshInnerColliders();
            }
        }

        // ================= DRAWER INTERIORS & COLLECTIBLES =================

        private void UpgradeCabinetDrawers()
        {
            GameObject d1 = GameObject.Find("CabinetDrawer_1");
            if (d1 != null) BuildDrawer1ITSpares(d1);

            GameObject d2 = GameObject.Find("CabinetDrawer_2");
            if (d2 != null) BuildDrawer2Correspondence(d2);

            GameObject d3 = GameObject.Find("CabinetDrawer_3");
            if (d3 != null) BuildDrawer3PersonalStash(d3);
        }

        private void BuildDrawer2Correspondence(GameObject drawer)
        {
            ClearChildrenByPrefixes(drawer.transform, "D2_");

            SlidingDrawer sd2 = drawer.GetComponent<SlidingDrawer>();
            if (sd2 != null)
            {
                sd2.emptyMessage = "Incoming Public Inquiries (B-02) — three citizen envelopes filed inside.";
            }

            // 1. G. Bianchi (Milan) — Pale Sky-Blue Airmail Inquiry Envelope (behind Alex's)
            GameObject envBianchi = new GameObject("D2_CitizenLetter_Bianchi");
            envBianchi.transform.SetParent(drawer.transform, false);
            envBianchi.transform.localPosition = new Vector3(-0.075f, -0.020f, -0.025f);
            envBianchi.transform.localRotation = Quaternion.Euler(0f, 3f, -4f);
            CreateBox(envBianchi.transform, "EnvBody", Vector3.zero, new Vector3(0.013f, 0.220f, 0.310f), new Color(0.84f, 0.90f, 0.96f));
            CreateBox(envBianchi.transform, "EnvStripeT", new Vector3(0.007f, 0.095f, 0f), new Vector3(0.002f, 0.010f, 0.300f), new Color(0.20f, 0.44f, 0.72f));
            CreateBox(envBianchi.transform, "EnvStamp", new Vector3(0.0075f, 0.072f, -0.115f), new Vector3(0.002f, 0.032f, 0.028f), new Color(0.78f, 0.24f, 0.24f));
            AddWorldLabel(envBianchi.transform, "EnvLbl", new Vector3(0.0085f, 0.020f, 0.01f), Quaternion.Euler(0f, -90f, 0f),
                new Vector2(0.24f, 0.09f), "<b>G. BIANCHI · MILAN</b>\n<color=#1E3A8A>PUBLIC INQUIRY #114</color>", 20, new Color(0.10f, 0.16f, 0.26f));
            if (!isEditorBuild)
            {
                AddInnerInteractable(envBianchi, "cabinet_letter_citizen_funny", "Citizen Inquiry — G. Bianchi (Read)",
                    new Vector3(0.036f, 0.23f, 0.32f), Vector3.zero);
            }

            // 2. C. Bellini (Bergamo) — Soft Sage/Cream Wellness Tip Envelope (in front of Alex's)
            GameObject envBellini = new GameObject("D2_CitizenLetter_Bellini");
            envBellini.transform.SetParent(drawer.transform, false);
            envBellini.transform.localPosition = new Vector3(0.165f, -0.024f, 0.025f);
            envBellini.transform.localRotation = Quaternion.Euler(0f, -2f, 3f);
            CreateBox(envBellini.transform, "EnvBody", Vector3.zero, new Vector3(0.013f, 0.215f, 0.305f), new Color(0.91f, 0.94f, 0.87f));
            CreateBox(envBellini.transform, "EnvStripeT", new Vector3(0.007f, 0.092f, 0f), new Vector3(0.002f, 0.010f, 0.295f), new Color(0.18f, 0.52f, 0.38f));
            CreateBox(envBellini.transform, "EnvStamp", new Vector3(0.0075f, 0.068f, -0.110f), new Vector3(0.002f, 0.032f, 0.028f), new Color(0.16f, 0.48f, 0.36f));
            AddWorldLabel(envBellini.transform, "EnvLbl", new Vector3(0.0085f, 0.020f, 0.01f), Quaternion.Euler(0f, -90f, 0f),
                new Vector2(0.24f, 0.09f), "<b>C. BELLINI · BERGAMO</b>\n<color=#166534>WELLNESS CLAIM #119</color>", 20, new Color(0.12f, 0.20f, 0.16f));
            if (!isEditorBuild)
            {
                AddInnerInteractable(envBellini, "cabinet_letter_citizen_detox", "Citizen Tip — C. Bellini (Read)",
                    new Vector3(0.036f, 0.22f, 0.31f), Vector3.zero);
            }

            sd2?.RefreshInnerColliders();
        }

        private void BuildDrawer1ITSpares(GameObject drawer)
        {
            ClearChildrenByPrefixes(drawer.transform, "Folder_1_", "FolderTab_1_", "D1_", "IT_BreachCheatCard");

            SlidingDrawer sd = drawer.GetComponent<SlidingDrawer>();
            if (sd != null)
            {
                sd.emptyMessage = "IT Spares & 2023 Audits — looks like Marco left a laminated Hex Cheat-Sheet inside!";
            }

            // Left side: 2 multi-part archival ring binders with visible page blocks, silver pull rings, spines & clips
            Color navyBinder = new Color(0.15f, 0.23f, 0.35f);
            Color greyBinder = new Color(0.30f, 0.33f, 0.38f);
            Color paperCream = new Color(0.93f, 0.91f, 0.85f);
            Color chrome     = new Color(0.76f, 0.79f, 0.83f);

            // Bottom binder ("AUDITS 23")
            CreateBox(drawer.transform, "D1_BinderBotCoverB", new Vector3(-0.08f, -0.132f, -0.09f), new Vector3(0.32f, 0.006f, 0.24f), navyBinder);
            CreateBox(drawer.transform, "D1_BinderBotPages",  new Vector3(-0.082f, -0.116f, -0.09f), new Vector3(0.30f, 0.026f, 0.22f), paperCream);
            CreateBox(drawer.transform, "D1_BinderBotCoverT", new Vector3(-0.08f, -0.100f, -0.09f), new Vector3(0.32f, 0.006f, 0.24f), navyBinder);
            CreateBox(drawer.transform, "D1_BinderBotSpine",  new Vector3(0.077f, -0.116f, -0.09f), new Vector3(0.008f, 0.038f, 0.24f), navyBinder);
            CreateBox(drawer.transform, "D1_BinderBotTag",    new Vector3(0.082f, -0.116f, -0.09f), new Vector3(0.003f, 0.024f, 0.11f), paperCream);
            CreateCylinder(drawer.transform, "D1_BinderBotRing", new Vector3(0.083f, -0.125f, -0.16f), new Vector3(0.014f, 0.003f, 0.014f), chrome)
                .transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Top binder ("NET LOGS")
            CreateBox(drawer.transform, "D1_BinderTopCoverB", new Vector3(-0.09f, -0.092f, -0.08f), new Vector3(0.30f, 0.006f, 0.23f), greyBinder);
            CreateBox(drawer.transform, "D1_BinderTopPages",  new Vector3(-0.092f, -0.077f, -0.08f), new Vector3(0.28f, 0.024f, 0.21f), paperCream);
            CreateBox(drawer.transform, "D1_BinderTopCoverT", new Vector3(-0.09f, -0.062f, -0.08f), new Vector3(0.30f, 0.006f, 0.23f), greyBinder);
            CreateBox(drawer.transform, "D1_BinderTopSpine",  new Vector3(0.057f, -0.077f, -0.08f), new Vector3(0.008f, 0.036f, 0.23f), greyBinder);
            CreateBox(drawer.transform, "D1_BinderTopTag",    new Vector3(0.062f, -0.077f, -0.08f), new Vector3(0.003f, 0.022f, 0.11f), new Color(0.92f, 0.82f, 0.46f));
            CreateBox(drawer.transform, "D1_BinderClip",      new Vector3(-0.18f, -0.056f, -0.02f), new Vector3(0.028f, 0.010f, 0.042f), new Color(0.14f, 0.16f, 0.19f));

            // Back-right: Compartmented IT organizer caddy with screwdriver, SD card & flash drive
            CreateBox(drawer.transform, "D1_PartsTrayBase",   new Vector3(-0.09f, -0.132f, 0.13f), new Vector3(0.20f, 0.010f, 0.18f), new Color(0.16f, 0.18f, 0.21f));
            CreateBox(drawer.transform, "D1_PartsTrayWallL",  new Vector3(-0.09f, -0.118f, 0.044f), new Vector3(0.20f, 0.026f, 0.010f), new Color(0.20f, 0.22f, 0.26f));
            CreateBox(drawer.transform, "D1_PartsTrayWallR",  new Vector3(-0.09f, -0.118f, 0.216f), new Vector3(0.20f, 0.026f, 0.010f), new Color(0.20f, 0.22f, 0.26f));
            CreateBox(drawer.transform, "D1_PartsTrayDiv",    new Vector3(-0.09f, -0.120f, 0.130f), new Vector3(0.18f, 0.020f, 0.008f), new Color(0.22f, 0.24f, 0.28f));

            // Phillips Screwdriver inside compartment 1
            GameObject sdHandle = CreateCylinder(drawer.transform, "D1_ScrewdriverHandle", new Vector3(-0.12f, -0.116f, 0.088f), new Vector3(0.020f, 0.036f, 0.020f), new Color(0.86f, 0.64f, 0.12f));
            sdHandle.transform.localRotation = Quaternion.Euler(0f, 6f, 90f);
            GameObject sdShaft = CreateCylinder(drawer.transform, "D1_ScrewdriverShaft", new Vector3(-0.045f, -0.116f, 0.088f), new Vector3(0.005f, 0.042f, 0.005f), chrome);
            sdShaft.transform.localRotation = Quaternion.Euler(0f, 6f, 90f);

            // SD Card + Silver USB Stick inside compartment 2
            CreateBox(drawer.transform, "D1_SdCard",    new Vector3(-0.13f, -0.123f, 0.172f), new Vector3(0.032f, 0.004f, 0.024f), new Color(0.14f, 0.36f, 0.68f));
            CreateBox(drawer.transform, "D1_SdGold",    new Vector3(-0.142f, -0.1205f, 0.172f), new Vector3(0.006f, 0.002f, 0.018f), new Color(0.88f, 0.72f, 0.22f));
            CreateBox(drawer.transform, "D1_SpareUsb",  new Vector3(-0.055f, -0.120f, 0.172f), new Vector3(0.042f, 0.009f, 0.018f), new Color(0.70f, 0.73f, 0.78f));
            CreateBox(drawer.transform, "D1_SpareUsbCap", new Vector3(-0.028f, -0.120f, 0.172f), new Vector3(0.014f, 0.008f, 0.015f), new Color(0.18f, 0.20f, 0.24f));

            // Front-right: Realistic coiled blue Cat6 Ethernet cable (6-segment ring + tie + clear RJ45 plug)
            Vector3 coilCenter = new Vector3(0.08f, -0.122f, 0.13f);
            Color cat6 = new Color(0.15f, 0.48f, 0.84f);
            for (int seg = 0; seg < 6; seg++)
            {
                float ang = seg * 60f * Mathf.Deg2Rad;
                Vector3 segPos = coilCenter + new Vector3(Mathf.Cos(ang) * 0.048f, 0f, Mathf.Sin(ang) * 0.048f);
                GameObject loopSeg = CreateBox(drawer.transform, $"D1_Cat6Loop_{seg}", segPos, new Vector3(0.012f, 0.012f, 0.052f), cat6);
                loopSeg.transform.localRotation = Quaternion.Euler(0f, -seg * 60f, 0f);
            }
            CreateBox(drawer.transform, "D1_Cat6Tie",    coilCenter + new Vector3(0.048f, 0f, 0f), new Vector3(0.018f, 0.016f, 0.010f), new Color(0.12f, 0.13f, 0.15f));
            CreateBox(drawer.transform, "D1_Cat6Rj45",   coilCenter + new Vector3(0.070f, 0f, -0.022f), new Vector3(0.018f, 0.012f, 0.014f), new Color(0.76f, 0.86f, 0.94f));

            // Collectible Useful Item: Marco's Hex Breach Cheat-Sheet Card!
            cheatCardObj = new GameObject("IT_BreachCheatCard");
            cheatCardObj.transform.SetParent(drawer.transform, false);
            cheatCardObj.transform.localPosition = new Vector3(0.14f, -0.122f, -0.08f);
            cheatCardObj.transform.localRotation = Quaternion.Euler(0f, -12f, 0f);

            CreateBox(cheatCardObj.transform, "CardBase", Vector3.zero, new Vector3(0.14f, 0.008f, 0.20f), new Color(0.96f, 0.94f, 0.88f));
            CreateBox(cheatCardObj.transform, "CardHeader", new Vector3(0.048f, 0.005f, 0f), new Vector3(0.032f, 0.004f, 0.19f), new Color(0.14f, 0.44f, 0.62f));
            AddWorldLabel(cheatCardObj.transform, "CardTxt", new Vector3(-0.006f, 0.006f, 0f), Quaternion.Euler(90f, -90f, 0f),
                new Vector2(0.18f, 0.09f), "<b>HEX PROTOCOL\n+4s TRACE TIP</b>", 22, new Color(0.10f, 0.18f, 0.28f));

            AddInnerInteractable(cheatCardObj, "drawer_it_cheatcard", "Marco's Hex Breach Cheat-Sheet (+4s Breach Trace Time!)",
                new Vector3(0.16f, 0.05f, 0.22f), Vector3.zero);

            sd?.RefreshInnerColliders();
        }

        private void BuildDrawer3PersonalStash(GameObject drawer)
        {
            ClearChildrenByPrefixes(drawer.transform, "Folder_3_", "FolderTab_3_", "D3_", "Drawer_SpareEspressoPod", "Drawer_PrevSpecialistNote", "Drawer_ArchiveEnvelope2024");

            SlidingDrawer sd = drawer.GetComponent<SlidingDrawer>();
            if (sd != null)
            {
                sd.emptyMessage = "Previous Specialist's stash — a pack of Pocket Coffee and a folded note are tucked inside!";
            }

            // Back-left: Cardboard dossier tube with dark end-caps & elastic band
            GameObject tube = CreateCylinder(drawer.transform, "D3_DossierTube", new Vector3(-0.04f, -0.112f, -0.15f), new Vector3(0.056f, 0.19f, 0.056f), new Color(0.68f, 0.56f, 0.40f));
            tube.transform.localRotation = Quaternion.Euler(0f, 10f, 90f);
            GameObject capL = CreateCylinder(drawer.transform, "D3_TubeCapL", new Vector3(-0.22f, -0.112f, -0.18f), new Vector3(0.060f, 0.014f, 0.060f), new Color(0.18f, 0.19f, 0.22f));
            capL.transform.localRotation = Quaternion.Euler(0f, 10f, 90f);
            GameObject capR = CreateCylinder(drawer.transform, "D3_TubeCapR", new Vector3(0.14f, -0.112f, -0.12f), new Vector3(0.060f, 0.014f, 0.060f), new Color(0.18f, 0.19f, 0.22f));
            capR.transform.localRotation = Quaternion.Euler(0f, 10f, 90f);

            // Multi-part burgundy desktop stapler (rubber base, chrome anvil, hinged upper body)
            CreateBox(drawer.transform, "D3_StaplerBase", new Vector3(-0.14f, -0.130f, 0.04f), new Vector3(0.145f, 0.010f, 0.042f), new Color(0.15f, 0.16f, 0.18f));
            CreateBox(drawer.transform, "D3_StaplerAnvil", new Vector3(-0.09f, -0.124f, 0.04f), new Vector3(0.028f, 0.004f, 0.022f), new Color(0.76f, 0.79f, 0.83f));
            GameObject stArm = CreateBox(drawer.transform, "D3_StaplerArm", new Vector3(-0.138f, -0.112f, 0.04f), new Vector3(0.138f, 0.018f, 0.036f), new Color(0.62f, 0.16f, 0.16f));
            stArm.transform.localRotation = Quaternion.Euler(0f, 0f, -6f);

            // Yellow sticky note pad + tilted top note + ballpoint pen
            CreateBox(drawer.transform, "D3_StickyPad", new Vector3(0.01f, -0.128f, 0.13f), new Vector3(0.088f, 0.018f, 0.088f), new Color(0.96f, 0.86f, 0.42f));
            GameObject topSheet = CreateBox(drawer.transform, "D3_StickyTop", new Vector3(0.012f, -0.118f, 0.132f), new Vector3(0.086f, 0.003f, 0.086f), new Color(0.99f, 0.91f, 0.50f));
            topSheet.transform.localRotation = Quaternion.Euler(0f, 12f, 0f);
            GameObject penBody = CreateCylinder(drawer.transform, "D3_PenBody", new Vector3(-0.01f, -0.112f, 0.11f), new Vector3(0.009f, 0.072f, 0.009f), new Color(0.16f, 0.34f, 0.64f));
            penBody.transform.localRotation = Quaternion.Euler(0f, 38f, 90f);
            GameObject penTip = CreateCylinder(drawer.transform, "D3_PenTip", new Vector3(0.055f, -0.112f, 0.16f), new Vector3(0.007f, 0.012f, 0.007f), new Color(0.80f, 0.82f, 0.86f));
            penTip.transform.localRotation = Quaternion.Euler(0f, 38f, 90f);

            // Old laminated DHIO Visitor Badge on back-left
            CreateBox(drawer.transform, "D3_BadgeCard", new Vector3(-0.12f, -0.130f, 0.15f), new Vector3(0.058f, 0.004f, 0.086f), new Color(0.92f, 0.94f, 0.96f));
            CreateBox(drawer.transform, "D3_BadgeBar",  new Vector3(-0.098f, -0.127f, 0.15f), new Vector3(0.012f, 0.003f, 0.082f), new Color(0.14f, 0.38f, 0.62f));

            // Collectible 1: Classic Italian Pocket Coffee 5-Pack + 2 Liquid Espresso Pralines
            espressoPodObj = new GameObject("Drawer_SpareEspressoPod");
            espressoPodObj.transform.SetParent(drawer.transform, false);
            espressoPodObj.transform.localPosition = new Vector3(0.14f, -0.124f, 0.11f);
            espressoPodObj.transform.localRotation = Quaternion.Euler(0f, -14f, 0f);

            Color cocoaDark = new Color(0.24f, 0.13f, 0.08f);
            Color pocketRed = new Color(0.74f, 0.13f, 0.14f);
            Color pocketGold = new Color(0.88f, 0.70f, 0.24f);
            CreateBox(espressoPodObj.transform, "PocketBoxBase", Vector3.zero, new Vector3(0.125f, 0.022f, 0.048f), cocoaDark);
            CreateBox(espressoPodObj.transform, "PocketRedTop",  new Vector3(0f, 0.0115f, -0.011f), new Vector3(0.125f, 0.002f, 0.024f), pocketRed);
            CreateBox(espressoPodObj.transform, "PocketGoldTrim",new Vector3(0f, 0.0116f,  0.002f), new Vector3(0.125f, 0.002f, 0.004f), pocketGold);
            AddWorldLabel(espressoPodObj.transform, "PocketLbl", new Vector3(0f, 0.0135f, 0.004f), Quaternion.Euler(90f, -90f, 0f),
                new Vector2(0.115f, 0.040f), "<b>POCKET COFFEE</b>\n<color=#FDE047>LIQUID ESPRESSO</color>", 16, Color.white);

            // Two individually wrapped pralines sitting beside the pack
            CreateBox(espressoPodObj.transform, "Praline1_Choc", new Vector3(-0.040f, 0.008f, 0.042f), new Vector3(0.024f, 0.016f, 0.022f), cocoaDark);
            CreateBox(espressoPodObj.transform, "Praline1_Band", new Vector3(-0.040f, 0.009f, 0.042f), new Vector3(0.025f, 0.017f, 0.009f), pocketRed);
            CreateBox(espressoPodObj.transform, "Praline2_Choc", new Vector3(-0.008f, 0.008f, 0.046f), new Vector3(0.024f, 0.016f, 0.022f), cocoaDark);
            CreateBox(espressoPodObj.transform, "Praline2_Gold", new Vector3(-0.008f, 0.009f, 0.046f), new Vector3(0.025f, 0.017f, 0.009f), pocketGold);

            AddInnerInteractable(espressoPodObj, "drawer_espresso_pod", "Pocket Coffee — Liquid Espresso Chocolates (2nd Caffeine Focus!)",
                new Vector3(0.14f, 0.06f, 0.11f), new Vector3(0f, 0.01f, 0.015f));

            // Collectible 2: Folded Secret Note from Previous Specialist
            prevNoteObj = new GameObject("Drawer_PrevSpecialistNote");
            prevNoteObj.transform.SetParent(drawer.transform, false);
            prevNoteObj.transform.localPosition = new Vector3(0.13f, -0.128f, -0.06f);
            prevNoteObj.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
            CreateBox(prevNoteObj.transform, "NotePaper", Vector3.zero, new Vector3(0.13f, 0.008f, 0.17f), new Color(0.95f, 0.92f, 0.82f));
            CreateBox(prevNoteObj.transform, "NoteTape", new Vector3(0.042f, 0.005f, 0f), new Vector3(0.018f, 0.004f, 0.08f), new Color(0.78f, 0.24f, 0.22f));
            AddWorldLabel(prevNoteObj.transform, "NoteTxt", new Vector3(0f, 0.006f, 0f), Quaternion.Euler(90f, -90f, 0f),
                new Vector2(0.15f, 0.08f), "<b>CONFIDENTIAL\nREAD ME</b>", 22, new Color(0.42f, 0.12f, 0.12f));
            AddInnerInteractable(prevNoteObj, "drawer_prev_note", "Previous Specialist's Folded Note (Read)",
                new Vector3(0.15f, 0.05f, 0.19f), Vector3.zero);

            // 2024 MDHA Archive Envelope (matching warm kraft envelope with wine seal tucked inside Drawer B-03)
            archiveEnvelopeObj = new GameObject("Drawer_ArchiveEnvelope2024");
            archiveEnvelopeObj.transform.SetParent(drawer.transform, false);
            archiveEnvelopeObj.transform.localPosition = new Vector3(-0.01f, -0.124f, -0.02f);
            archiveEnvelopeObj.transform.localRotation = Quaternion.Euler(0f, -6f, 0f);
            Color kraft = new Color(0.79f, 0.67f, 0.46f);
            Color waxWine = new Color(0.49f, 0.14f, 0.17f);
            CreateBox(archiveEnvelopeObj.transform, "EnvBody", Vector3.zero, new Vector3(0.145f, 0.010f, 0.205f), kraft);
            CreateBox(archiveEnvelopeObj.transform, "EnvFlapTrim", new Vector3(0f, 0.0055f, 0.045f), new Vector3(0.142f, 0.002f, 0.006f), new Color(0.60f, 0.49f, 0.31f));
            CreateBox(archiveEnvelopeObj.transform, "EnvSeal", new Vector3(0f, 0.0065f, 0.045f), new Vector3(0.026f, 0.003f, 0.026f), waxWine);
            AddWorldLabel(archiveEnvelopeObj.transform, "EnvLbl", new Vector3(0f, 0.007f, -0.032f), Quaternion.Euler(90f, -90f, 0f),
                new Vector2(0.135f, 0.105f), "<color=#4A181D><b>ARCHIVE 2024</b></color>\n<size=14>G. Vale — MDHA</size>", 18, new Color(0.22f, 0.16f, 0.11f));
            AddInnerInteractable(archiveEnvelopeObj, "cabinet_archive_letter_2024", "2024 Archive Envelope — G. Vale (Click to Open)",
                new Vector3(0.16f, 0.05f, 0.22f), Vector3.zero);

            sd?.RefreshInnerColliders();
        }

        private void ClearChildrenByPrefixes(Transform parent, params string[] prefixes)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform ch = parent.GetChild(i);
                for (int p = 0; p < prefixes.Length; p++)
                {
                    if (ch.name.StartsWith(prefixes[p]))
                    {
                        if (isEditorBuild) DestroyImmediate(ch.gameObject);
                        else Destroy(ch.gameObject);
                        break;
                    }
                }
            }
        }

        // ================= REALISTIC BOOKCASE REDESIGN =================

        private void UpgradeBookcase()
        {
            GameObject shelfObj = GameObject.Find("OfficeBookcase");
            if (shelfObj == null) return;
            Transform bc = shelfObj.transform;

            Transform privBook = bc.Find("Book_Privacy101");
            Transform manualBook = bc.Find("InvestigationManual");
            Transform mythsBook = bc.Find("Book_HealthMyths");
            Transform coffeeBook = bc.Find("Book_CoffeeGuide");

            // Remove old uniform decorative Book_ / Bookend_ clones AND any prior BookcaseEnrichedProps container
            // (NEVER touch BC_Back, BC_SideL/R, BC_Shelf_*, BC_DoorL/R cabinet structure!)
            Transform oldContainer = bc.Find("BookcaseEnrichedProps");
            if (oldContainer != null)
            {
                if (isEditorBuild) DestroyImmediate(oldContainer.gameObject);
                else Destroy(oldContainer.gameObject);
            }
            for (int i = bc.childCount - 1; i >= 0; i--)
            {
                Transform ch = bc.GetChild(i);
                if (ch == privBook || ch == manualBook || ch == mythsBook || ch == coffeeBook) continue;
                if (ch.name.StartsWith("Book_") || ch.name.StartsWith("Bookend_"))
                {
                    if (isEditorBuild) DestroyImmediate(ch.gameObject);
                    else Destroy(ch.gameObject);
                }
            }

            GameObject propsGo = new GameObject("BookcaseEnrichedProps");
            propsGo.transform.SetParent(bc, false);
            Transform propsRoot = propsGo.transform;

            Color goldAccent = new Color(0.88f, 0.75f, 0.38f);
            Color silverAccent = new Color(0.84f, 0.86f, 0.90f);
            Color brassMetal = new Color(0.76f, 0.62f, 0.28f);
            Color darkSteel = new Color(0.17f, 0.19f, 0.22f);

            // --- SHELF 1 (Bottom y = 0.678) ---
            CreateMagazineHolder(propsRoot, "MagBox_24", new Vector3(0.02f, 0.678f, -0.535f), new Color(0.18f, 0.22f, 0.28f), "2024");
            CreateMagazineHolder(propsRoot, "MagBox_25", new Vector3(0.02f, 0.678f, -0.443f), new Color(0.22f, 0.26f, 0.32f), "2025");

            CreateBook(propsRoot, "ShelfBook_Ethics",   new Vector3(0.01f, 0.678f, -0.365f), 0.275f, 0.044f, 0.21f, new Color(0.16f, 0.24f, 0.36f), "ETHICS",   goldAccent);
            CreateBook(propsRoot, "ShelfBook_GDPR",     new Vector3(0.025f, 0.678f, -0.321f), 0.236f, 0.038f, 0.19f, new Color(0.42f, 0.20f, 0.20f), "GDPR",     silverAccent);
            CreateBook(propsRoot, "ShelfBook_Clinical", new Vector3(0.005f, 0.678f, -0.275f), 0.286f, 0.048f, 0.22f, new Color(0.19f, 0.31f, 0.29f), "CLINICAL", goldAccent);
            CreateBook(propsRoot, "ShelfBook_Stats",    new Vector3(0.02f, 0.678f, -0.231f), 0.224f, 0.036f, 0.19f, new Color(0.36f, 0.30f, 0.22f), "STATS",    silverAccent);
            CreateBox(propsRoot, "ShelfProp_BrassEnd1", new Vector3(0.01f, 0.748f, -0.202f), new Vector3(0.15f, 0.14f, 0.010f), brassMetal);

            if (privBook != null)
            {
                privBook.localPosition = new Vector3(-0.022f, 0.678f, -0.05f);
                privBook.localRotation = Quaternion.identity;
            }

            CreateHorizontalBook(propsRoot, "ShelfBook_Stack1", new Vector3(0.015f, 0.678f, 0.16f), 0.245f, 0.038f, 0.20f, new Color(0.24f, 0.29f, 0.36f), "INDEX",  silverAccent);
            CreateHorizontalBook(propsRoot, "ShelfBook_Stack2", new Vector3(0.010f, 0.717f, 0.16f), 0.222f, 0.034f, 0.19f, new Color(0.46f, 0.34f, 0.20f), "DIGEST", goldAccent);
            CreateHorizontalBook(propsRoot, "ShelfBook_Stack3", new Vector3(0.018f, 0.752f, 0.16f), 0.195f, 0.028f, 0.18f, new Color(0.28f, 0.34f, 0.28f), "BRIEF",  silverAccent);
            CreateSucculentPot(propsRoot, new Vector3(-0.005f, 0.781f, 0.16f));

            CreateBook(propsRoot, "ShelfBook_Law",      new Vector3(0.015f, 0.678f, 0.385f), 0.282f, 0.048f, 0.22f, new Color(0.38f, 0.18f, 0.20f), "EU LAW", goldAccent);
            CreateBook(propsRoot, "ShelfBook_Audit",    new Vector3(0.010f, 0.678f, 0.433f), 0.248f, 0.042f, 0.20f, new Color(0.22f, 0.30f, 0.38f), "AUDIT",  silverAccent);
            GameObject leanS1 = CreateBook(propsRoot, "ShelfBook_RegsLean", new Vector3(0.020f, 0.678f, 0.515f), 0.245f, 0.036f, 0.19f, new Color(0.35f, 0.26f, 0.21f), "REGS", goldAccent);
            leanS1.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);

            // --- SHELF 2 (Eye-Level y = 1.138) ---
            CreateBook(propsRoot, "ShelfBook_Media",   new Vector3(0.020f, 1.138f, -0.548f), 0.268f, 0.044f, 0.20f, new Color(0.26f, 0.30f, 0.37f), "MEDIA",   silverAccent);
            CreateBook(propsRoot, "ShelfBook_Logic",   new Vector3(0.012f, 1.138f, -0.506f), 0.226f, 0.036f, 0.19f, new Color(0.44f, 0.34f, 0.22f), "LOGIC",   goldAccent);
            CreateBook(propsRoot, "ShelfBook_Data",    new Vector3(0.025f, 1.138f, -0.462f), 0.278f, 0.046f, 0.21f, new Color(0.20f, 0.34f, 0.40f), "DATA",    silverAccent);
            CreateBook(propsRoot, "ShelfBook_Sources", new Vector3(0.018f, 1.138f, -0.417f), 0.250f, 0.040f, 0.20f, new Color(0.20f, 0.30f, 0.26f), "SOURCES", goldAccent);
            GameObject leanS2L = CreateBook(propsRoot, "ShelfBook_FactsLean", new Vector3(0.020f, 1.138f, -0.338f), 0.236f, 0.036f, 0.19f, new Color(0.33f, 0.25f, 0.32f), "FACTS", silverAccent);
            leanS2L.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);

            CreateShelfPhotoFrame(propsRoot, new Vector3(-0.015f, 1.138f, -0.185f));

            if (manualBook != null)
            {
                manualBook.localPosition = new Vector3(-0.042f, 1.138f, -0.01f);
                manualBook.localRotation = Quaternion.Euler(0f, 5f, 0f);
            }
            if (mythsBook != null)
            {
                mythsBook.localPosition = new Vector3(-0.022f, 1.138f, 0.135f);
                mythsBook.localRotation = Quaternion.identity;
            }

            CreateBox(propsRoot, "ShelfProp_SteelEnd2", new Vector3(0.010f, 1.208f, 0.252f), new Vector3(0.15f, 0.14f, 0.010f), darkSteel);
            CreateBook(propsRoot, "ShelfBook_Journal",  new Vector3(0.018f, 1.138f, 0.282f), 0.258f, 0.042f, 0.20f, new Color(0.24f, 0.34f, 0.28f), "JOURNAL", silverAccent);
            CreateBook(propsRoot, "ShelfBook_Notes",    new Vector3(0.025f, 1.138f, 0.324f), 0.218f, 0.036f, 0.19f, new Color(0.46f, 0.38f, 0.26f), "NOTES",   goldAccent);
            CreateBook(propsRoot, "ShelfBook_Trials",   new Vector3(0.012f, 1.138f, 0.368f), 0.280f, 0.046f, 0.21f, new Color(0.24f, 0.27f, 0.36f), "TRIALS",  silverAccent);
            CreateBook(propsRoot, "ShelfBook_PolicyB",  new Vector3(0.020f, 1.138f, 0.415f), 0.248f, 0.040f, 0.20f, new Color(0.38f, 0.22f, 0.20f), "REVIEW",  goldAccent);
            CreateMagazineHolder(propsRoot, "MagBox_Cases", new Vector3(0.020f, 1.138f, 0.510f), new Color(0.28f, 0.24f, 0.20f), "CASES");

            // --- SHELF 3 (Upper y = 1.598) ---
            for (int v = 0; v < 4; v++)
            {
                string[] roman = { "VOL I", "VOL II", "VOL III", "VOL IV" };
                CreateBook(propsRoot, $"ShelfBook_Vol_{v + 1}", new Vector3(0.02f, 1.598f, -0.545f + v * 0.046f), 0.268f, 0.044f, 0.21f, new Color(0.20f, 0.24f, 0.32f), roman[v], goldAccent);
            }
            CreateArchivalBox(propsRoot, new Vector3(0.00f, 1.598f, -0.255f), new Color(0.78f, 0.74f, 0.65f));

            CreateHorizontalBook(propsRoot, "ShelfBook_Who24", new Vector3(0.02f, 1.598f, -0.02f), 0.230f, 0.040f, 0.20f, new Color(0.18f, 0.32f, 0.29f), "WHO 24", goldAccent);
            CreateHorizontalBook(propsRoot, "ShelfBook_Who25", new Vector3(0.02f, 1.639f, -0.02f), 0.210f, 0.036f, 0.19f, new Color(0.38f, 0.20f, 0.20f), "WHO 25", silverAccent);

            if (coffeeBook != null)
            {
                coffeeBook.localPosition = new Vector3(-0.022f, 1.598f, 0.155f);
                coffeeBook.localRotation = Quaternion.identity;
            }

            CreateBook(propsRoot, "ShelfBook_eHealth", new Vector3(0.018f, 1.598f, 0.245f), 0.275f, 0.044f, 0.21f, new Color(0.18f, 0.33f, 0.42f), "eHEALTH", goldAccent);
            CreateBook(propsRoot, "ShelfBook_Atlas",   new Vector3(0.012f, 1.598f, 0.291f), 0.250f, 0.042f, 0.20f, new Color(0.24f, 0.35f, 0.29f), "ATLAS",   silverAccent);
            CreateBook(propsRoot, "ShelfBook_MedRef",  new Vector3(0.024f, 1.598f, 0.339f), 0.286f, 0.048f, 0.22f, new Color(0.20f, 0.23f, 0.33f), "MED REF", goldAccent);
            CreateBook(propsRoot, "ShelfBook_Field",   new Vector3(0.018f, 1.598f, 0.385f), 0.228f, 0.038f, 0.19f, new Color(0.44f, 0.31f, 0.20f), "FIELD",   silverAccent);
            GameObject leanS3 = CreateBook(propsRoot, "ShelfBook_GuideLean", new Vector3(0.020f, 1.598f, 0.468f), 0.238f, 0.036f, 0.19f, new Color(0.32f, 0.23f, 0.28f), "POLICY", silverAccent);
            leanS3.transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
        }

        private GameObject CreateBook(Transform parent, string name, Vector3 bottomCenterLocalPos, float height, float thickness, float depth, Color coverColor, string spineTitle, Color accentColor)
        {
            GameObject book = new GameObject(name);
            book.transform.SetParent(parent, false);
            book.transform.localPosition = bottomCenterLocalPos;

            float boardThick = 0.005f;
            Color pageCream = new Color(0.94f, 0.92f, 0.86f);

            CreateBox(book.transform, "Spine", new Vector3(-depth * 0.5f + 0.005f, height * 0.5f, 0f), new Vector3(0.010f, height, thickness), coverColor);
            CreateBox(book.transform, "CoverL", new Vector3(0f, height * 0.5f, -thickness * 0.5f + boardThick * 0.5f), new Vector3(depth, height, boardThick), coverColor);
            CreateBox(book.transform, "CoverR", new Vector3(0f, height * 0.5f,  thickness * 0.5f - boardThick * 0.5f), new Vector3(depth, height, boardThick), coverColor);
            CreateBox(book.transform, "Pages",  new Vector3(0.005f, height * 0.5f, 0f), new Vector3(depth - 0.012f, height - 0.010f, thickness - boardThick * 2.1f), pageCream);
            CreateBox(book.transform, "BandTop", new Vector3(-depth * 0.5f - 0.001f, height * 0.84f, 0f), new Vector3(0.003f, 0.008f, thickness + 0.001f), accentColor);
            CreateBox(book.transform, "BandBot", new Vector3(-depth * 0.5f - 0.001f, height * 0.16f, 0f), new Vector3(0.003f, 0.008f, thickness + 0.001f), accentColor);

            if (!string.IsNullOrEmpty(spineTitle))
            {
                AddWorldLabel(book.transform, "SpineLbl", new Vector3(-depth * 0.5f - 0.002f, height * 0.50f, 0f),
                    Quaternion.Euler(0f, 90f, 90f), new Vector2(height * 0.68f, thickness * 0.82f),
                    $"<b>{spineTitle}</b>", 34, accentColor);
            }
            return book;
        }

        private void CreateHorizontalBook(Transform parent, string name, Vector3 bottomCenterLocalPos, float lengthZ, float thicknessY, float depthX, Color coverColor, string spineTitle, Color accentColor)
        {
            GameObject book = new GameObject(name);
            book.transform.SetParent(parent, false);
            book.transform.localPosition = bottomCenterLocalPos;

            float boardT = 0.0045f;
            Color pageCream = new Color(0.94f, 0.92f, 0.86f);

            CreateBox(book.transform, "Spine", new Vector3(-depthX * 0.5f + 0.0045f, thicknessY * 0.5f, 0f), new Vector3(0.009f, thicknessY, lengthZ), coverColor);
            CreateBox(book.transform, "CoverB", new Vector3(0f, boardT * 0.5f, 0f), new Vector3(depthX, boardT, lengthZ), coverColor);
            CreateBox(book.transform, "CoverT", new Vector3(0f, thicknessY - boardT * 0.5f, 0f), new Vector3(depthX, boardT, lengthZ), coverColor);
            CreateBox(book.transform, "Pages",  new Vector3(0.004f, thicknessY * 0.5f, 0f), new Vector3(depthX - 0.011f, thicknessY - boardT * 2.1f, lengthZ - 0.010f), pageCream);

            if (!string.IsNullOrEmpty(spineTitle))
            {
                AddWorldLabel(book.transform, "SpineLbl", new Vector3(-depthX * 0.5f - 0.002f, thicknessY * 0.5f, 0f),
                    Quaternion.Euler(0f, 90f, 0f), new Vector2(lengthZ * 0.85f, thicknessY * 0.80f),
                    $"<b>{spineTitle}</b>", 30, accentColor);
            }
        }

        private void CreateMagazineHolder(Transform parent, string name, Vector3 bottomLocalPos, Color col, string code)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = bottomLocalPos;
            float h = 0.295f, w = 0.086f, d = 0.23f;

            CreateBox(box.transform, "Spine", new Vector3(-d * 0.5f + 0.004f, h * 0.5f, 0f), new Vector3(0.008f, h, w), col);
            CreateBox(box.transform, "WallL", new Vector3(0f, h * 0.44f, -w * 0.5f + 0.004f), new Vector3(d, h * 0.88f, 0.008f), col);
            CreateBox(box.transform, "WallR", new Vector3(0f, h * 0.44f,  w * 0.5f - 0.004f), new Vector3(d, h * 0.88f, 0.008f), col);
            CreateBox(box.transform, "Bottom", new Vector3(0f, 0.005f, 0f), new Vector3(d, 0.010f, w), col);
            CreateBox(box.transform, "FoldersIn", new Vector3(0.015f, h * 0.46f, 0f), new Vector3(d - 0.03f, h * 0.82f, w - 0.02f), new Color(0.88f, 0.84f, 0.72f));
            CreateBox(box.transform, "TagCard", new Vector3(-d * 0.5f - 0.001f, h * 0.70f, 0f), new Vector3(0.003f, 0.056f, w * 0.65f), new Color(0.95f, 0.93f, 0.87f));
            AddWorldLabel(box.transform, "TagTxt", new Vector3(-d * 0.5f - 0.003f, h * 0.70f, 0f), Quaternion.Euler(0f, 90f, 0f),
                new Vector2(w * 0.60f, 0.048f), $"<b>{code}</b>", 28, new Color(0.14f, 0.16f, 0.20f));
        }

        private void CreateSucculentPot(Transform parent, Vector3 bottomLocalPos)
        {
            GameObject pot = new GameObject("BC_SucculentPot");
            pot.transform.SetParent(parent, false);
            pot.transform.localPosition = bottomLocalPos;

            CreateCylinder(pot.transform, "TerraPot", new Vector3(0f, 0.034f, 0f), new Vector3(0.078f, 0.034f, 0.078f), new Color(0.72f, 0.38f, 0.24f));
            CreateCylinder(pot.transform, "Soil",     new Vector3(0f, 0.066f, 0f), new Vector3(0.068f, 0.004f, 0.068f), new Color(0.24f, 0.18f, 0.14f));
            Color leaf1 = new Color(0.24f, 0.48f, 0.28f);
            Color leaf2 = new Color(0.32f, 0.56f, 0.34f);
            for (int l = 0; l < 6; l++)
            {
                float ang = l * 60f * Mathf.Deg2Rad;
                GameObject lf = CreateBox(pot.transform, $"Leaf_{l}", new Vector3(Mathf.Cos(ang) * 0.022f, 0.088f, Mathf.Sin(ang) * 0.022f),
                    new Vector3(0.024f, 0.036f, 0.016f), (l % 2 == 0) ? leaf1 : leaf2);
                lf.transform.localRotation = Quaternion.Euler(Mathf.Sin(ang) * 26f, -l * 60f, -Mathf.Cos(ang) * 26f);
            }
        }

        private void CreateShelfPhotoFrame(Transform parent, Vector3 bottomLocalPos)
        {
            GameObject frm = new GameObject("BC_ShelfPhotoFrame");
            frm.transform.SetParent(parent, false);
            frm.transform.localPosition = bottomLocalPos;
            frm.transform.localRotation = Quaternion.Euler(0f, -18f, -10f);

            Color walnut = new Color(0.24f, 0.16f, 0.11f);
            CreateBox(frm.transform, "FrameBody", new Vector3(0f, 0.085f, 0f), new Vector3(0.014f, 0.17f, 0.13f), walnut);
            CreateBox(frm.transform, "MatBoard",  new Vector3(-0.006f, 0.085f, 0f), new Vector3(0.004f, 0.142f, 0.106f), new Color(0.95f, 0.93f, 0.89f));
            // Layered minimalist Milan sunset/horizon print inside mat
            CreateBox(frm.transform, "ArtSky",    new Vector3(-0.0082f, 0.104f, 0f), new Vector3(0.002f, 0.062f, 0.078f), new Color(0.56f, 0.72f, 0.84f));
            CreateBox(frm.transform, "ArtGlow",   new Vector3(-0.0085f, 0.086f, 0.012f), new Vector3(0.002f, 0.022f, 0.022f), new Color(0.96f, 0.82f, 0.54f));
            CreateBox(frm.transform, "ArtHills",  new Vector3(-0.0086f, 0.064f, 0f), new Vector3(0.002f, 0.036f, 0.078f), new Color(0.20f, 0.30f, 0.38f));
            CreateBox(frm.transform, "ArtGround", new Vector3(-0.0088f, 0.048f, 0f), new Vector3(0.002f, 0.022f, 0.078f), new Color(0.14f, 0.20f, 0.26f));
            CreateBox(frm.transform, "StandProp", new Vector3(0.034f, 0.045f, 0f), new Vector3(0.06f, 0.08f, 0.02f), walnut);
        }

        private void CreateArchivalBox(Transform parent, Vector3 bottomLocalPos, Color col)
        {
            GameObject box = new GameObject("BC_ArchivalBox");
            box.transform.SetParent(parent, false);
            box.transform.localPosition = bottomLocalPos;
            CreateBox(box.transform, "Body", new Vector3(0f, 0.075f, 0f), new Vector3(0.22f, 0.15f, 0.18f), col);
            CreateBox(box.transform, "Lid",  new Vector3(0f, 0.155f, 0f), new Vector3(0.23f, 0.026f, 0.19f), col * 0.92f);
            CreateBox(box.transform, "Label", new Vector3(-0.112f, 0.085f, 0f), new Vector3(0.004f, 0.048f, 0.095f), new Color(0.96f, 0.95f, 0.90f));
            AddWorldLabel(box.transform, "BoxTxt", new Vector3(-0.115f, 0.085f, 0f), Quaternion.Euler(0f, 90f, 0f),
                new Vector2(0.088f, 0.042f), "<b>DHIO ARCH</b>", 22, new Color(0.18f, 0.20f, 0.24f));
        }

        // ================= OFFICE ENTRANCE DOOR =================

        private void SetupOfficeEntranceDoor()
        {
            GameObject glassPane = GameObject.Find("Door_GlassPane");
            if (glassPane == null) return;

            EnsureDoorPlaqueFacesCorridor();

            Transform doorParent = glassPane.transform.parent;
            GameObject pivotGo = new GameObject("OfficeDoorSwingPivot");
            pivotGo.transform.SetParent(doorParent, false);
            pivotGo.transform.position = new Vector3(-2.34f, 0f, 3.55f);
            DoorSwingPivot = pivotGo.transform;

            string[] leafParts =
            {
                "DoorLeaf_StileL", "DoorLeaf_StileR", "DoorLeaf_TopRail", "DoorLeaf_Kickplate",
                "Door_GlassPane", "Door_FrostBand", "DoorHandle_BarIn", "DoorHandle_BarOut",
                "DoorHandle_MountTop", "DoorHandle_MountBot", "DoorPlaque", "DoorPlaqueText"
            };
            foreach (string partName in leafParts)
            {
                GameObject part = GameObject.Find(partName);
                if (part != null) part.transform.SetParent(DoorSwingPivot, worldPositionStays: true);
            }

            BoxCollider bc = glassPane.GetComponent<BoxCollider>();
            if (bc == null) bc = glassPane.AddComponent<BoxCollider>();
            bc.size = new Vector3(1.12f, 2.15f, 0.14f);
            bc.center = Vector3.zero;
            officeDoorInteractable = glassPane.GetComponent<InteractableObject>();
            if (officeDoorInteractable == null) officeDoorInteractable = glassPane.AddComponent<InteractableObject>();
            officeDoorInteractable.interactableId = "office_door";
            officeDoorInteractable.displayLabel = "Office Entrance Door (Room 504)";
            officeDoorInteractable.focusViewpointId = "";
            officeDoorInteractable.requiredViewpointId = "";

            GameObject beaconGo = new GameObject("DoorExitBeaconLight");
            beaconGo.transform.SetParent(DoorSwingPivot, false);
            beaconGo.transform.position = new Vector3(-1.32f, 1.32f, 3.32f);
            doorExitBeaconLight = beaconGo.AddComponent<Light>();
            doorExitBeaconLight.type = LightType.Point;
            doorExitBeaconLight.color = new Color(1.0f, 0.78f, 0.36f);
            doorExitBeaconLight.intensity = 1.4f;
            doorExitBeaconLight.range = 1.8f;
            doorExitBeaconLight.shadows = LightShadows.None;
            doorExitBeaconLight.enabled = false;
        }

        /// <summary>
        /// The Room 504 name plate belongs on the corridor side of the glass door (z &gt; 3.55) and must read from the corridor.
        /// Older scene data had it on the office side facing in; this corrects it every time the office is enriched.
        /// </summary>
        public static void EnsureDoorPlaqueFacesCorridor()
        {
            GameObject plaque = GameObject.Find("DoorPlaque");
            GameObject text = GameObject.Find("DoorPlaqueText");
            if (plaque != null && plaque.transform.parent != null && plaque.transform.parent.name.Contains("SwingPivot")) return; // already attached to the swinging leaf
            if (plaque != null)
            {
                Vector3 p = plaque.transform.position;
                plaque.transform.position = new Vector3(p.x, p.y, 3.58f);
                plaque.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
            if (text != null)
            {
                Vector3 p = text.transform.position;
                text.transform.position = new Vector3(p.x, p.y, 3.592f);
                text.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        // ================= WALL LIGHT SWITCH, VENDING BRANDING & WATER COOLER =================

        public void UpdateWallSwitchVisual(bool lightsOn, bool isDark)
        {
            if (switchPaddleL != null) switchPaddleL.localRotation = Quaternion.Euler(0f, 0f, lightsOn ? -11f : 11f);
            if (switchPaddleR != null) switchPaddleR.localRotation = Quaternion.Euler(0f, 0f, lightsOn ? -11f : 11f);
            if (switchNightLed != null && switchNightLed.sharedMaterial != null)
            {
                Material m = switchNightLed.sharedMaterial;
                m.EnableKeyword("_EMISSION");
                Color ledCol = lightsOn
                    ? new Color(0.18f, 0.35f, 0.24f)
                    : (isDark ? new Color(0.98f, 0.72f, 0.22f) : new Color(0.32f, 0.72f, 0.42f));
                float boost = lightsOn ? 0.15f : (isDark ? 1.85f : 0.75f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", ledCol);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", ledCol * boost);
            }
        }

        private void BuildOfficeLightSwitch()
        {
            GameObject leftWall = GameObject.Find("LeftWall");
            if (leftWall == null) return;
            Transform existing = leftWall.transform.parent != null
                ? leftWall.transform.parent.Find("OfficeWallLightSwitch")
                : GameObject.Find("OfficeWallLightSwitch")?.transform;
            if (existing != null)
            {
                if (isEditorBuild) DestroyImmediate(existing.gameObject);
                else Destroy(existing.gameObject);
            }

            GameObject sw = new GameObject("OfficeWallLightSwitch");
            if (leftWall.transform.parent != null) sw.transform.SetParent(leftWall.transform.parent, false);
            sw.transform.position = new Vector3(-3.265f, 1.32f, 2.95f);

            Color plateWhite = new Color(0.93f, 0.93f, 0.91f);
            Color innerGrey  = new Color(0.78f, 0.79f, 0.81f);
            CreateBox(sw.transform, "SwitchPlate",  Vector3.zero, new Vector3(0.014f, 0.125f, 0.115f), plateWhite);
            CreateBox(sw.transform, "SwitchRecess", new Vector3(0.006f, 0f, 0f), new Vector3(0.008f, 0.088f, 0.084f), innerGrey);

            GameObject pL = CreateBox(sw.transform, "SwitchPaddleL", new Vector3(0.012f, 0f, -0.019f), new Vector3(0.012f, 0.074f, 0.034f), new Color(0.97f, 0.97f, 0.95f));
            GameObject pR = CreateBox(sw.transform, "SwitchPaddleR", new Vector3(0.012f, 0f,  0.019f), new Vector3(0.012f, 0.074f, 0.034f), new Color(0.97f, 0.97f, 0.95f));
            pL.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
            pR.transform.localRotation = Quaternion.Euler(0f, 0f, 11f);
            switchPaddleL = pL.transform;
            switchPaddleR = pR.transform;

            GameObject ledObj = CreateBox(sw.transform, "SwitchNightLed", new Vector3(0.009f, 0.048f, 0f), new Vector3(0.006f, 0.008f, 0.024f), new Color(0.32f, 0.72f, 0.42f));
            switchNightLed = ledObj.GetComponent<Renderer>();
            UpdateWallSwitchVisual(false, false);

            BoxCollider bc = sw.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.05f, 0.18f, 0.16f);
            InteractableObject io = sw.AddComponent<InteractableObject>();
            io.interactableId = "office_light_switch";
            io.displayLabel = "Office Ceiling Light Switch (Toggle Room 504 Lights)";
            io.requiredViewpointId = "";
            io.focusViewpointId = "";
        }

        private void UpgradeVendingMachine()
        {
            GameObject vm = GameObject.Find("Corr_VendingMachine");
            if (vm == null) return;

            // Remove any previously spawned external overlay completely
            Transform oldOv = vm.transform.Find("VendingBrandOverlay");
            if (oldOv != null)
            {
                if (isEditorBuild) DestroyImmediate(oldOv.gameObject);
                else Destroy(oldOv.gameObject);
            }

            // Generate crisp patterned packaging textures directly for the internal products
            Texture2D[] chipsTex =
            {
                CreatePackagingTexture(new Color(0.84f, 0.18f, 0.16f), new Color(0.98f, 0.80f, 0.22f), new Color(0.98f, 0.96f, 0.90f), 0),
                CreatePackagingTexture(new Color(0.16f, 0.56f, 0.30f), new Color(0.95f, 0.92f, 0.78f), new Color(0.10f, 0.26f, 0.14f), 1),
                CreatePackagingTexture(new Color(0.16f, 0.44f, 0.78f), new Color(0.96f, 0.64f, 0.14f), new Color(0.96f, 0.98f, 1.00f), 2)
            };
            Texture2D[] canTex =
            {
                CreatePackagingTexture(new Color(0.76f, 0.12f, 0.15f), new Color(0.96f, 0.96f, 0.96f), new Color(0.15f, 0.05f, 0.06f), 1),
                CreatePackagingTexture(new Color(0.14f, 0.62f, 0.38f), new Color(0.92f, 0.95f, 0.32f), new Color(0.08f, 0.28f, 0.16f), 2),
                CreatePackagingTexture(new Color(0.14f, 0.52f, 0.86f), new Color(0.82f, 0.95f, 1.00f), new Color(0.08f, 0.22f, 0.42f), 0),
                CreatePackagingTexture(new Color(0.86f, 0.48f, 0.12f), new Color(0.24f, 0.14f, 0.08f), new Color(0.98f, 0.88f, 0.52f), 1)
            };
            Texture2D[] barTex =
            {
                CreatePackagingTexture(new Color(0.32f, 0.17f, 0.10f), new Color(0.92f, 0.74f, 0.26f), new Color(0.98f, 0.94f, 0.86f), 2),
                CreatePackagingTexture(new Color(0.68f, 0.16f, 0.24f), new Color(0.96f, 0.90f, 0.78f), new Color(0.22f, 0.08f, 0.12f), 0),
                CreatePackagingTexture(new Color(0.16f, 0.26f, 0.44f), new Color(0.86f, 0.92f, 0.98f), new Color(0.96f, 0.78f, 0.30f), 1)
            };

            MeshRenderer[] rends = vm.GetComponentsInChildren<MeshRenderer>(true);
            int itemIdx = 0;
            foreach (MeshRenderer mr in rends)
            {
                if (mr == null) continue;
                string n = mr.gameObject.name.ToLowerInvariant();
                bool isChips = n.StartsWith("vendingmachine_chips");
                bool isCan = n.StartsWith("vendingmachine_can");
                bool isBar = n.StartsWith("vendingmachine_bar");
                if (!isChips && !isCan && !isBar) continue;

                MeshFilter mf = mr.GetComponent<MeshFilter>();
                Vector2 tiling = ComputeUvAutoTiling(mf != null ? mf.sharedMesh : null);

                Material[] mats = mr.sharedMaterials;
                if (mats == null || mats.Length == 0) continue;

                Texture2D chosenTex = isChips
                    ? chipsTex[itemIdx % chipsTex.Length]
                    : (isCan ? canTex[itemIdx % canTex.Length] : barTex[itemIdx % barTex.Length]);
                itemIdx++;

                Material[] updated = new Material[mats.Length];
                for (int s = 0; s < mats.Length; s++)
                {
                    updated[s] = mats[s];
                    bool applySlot = (isChips && s == 0) || (isCan && s == 1) || (isBar && s >= 1);
                    if (!applySlot) continue;

                    Shader sh = (mats[s] != null && mats[s].shader != null)
                        ? mats[s].shader
                        : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    Material m = new Material(sh);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                    else m.color = Color.white;
                    if (m.HasProperty("_BaseMap"))
                    {
                        m.SetTexture("_BaseMap", chosenTex);
                        m.SetTextureScale("_BaseMap", tiling);
                    }
                    m.mainTexture = chosenTex;
                    m.mainTextureScale = tiling;
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", isCan ? 0.65f : 0.32f);
                    runtimeMats.Add(m);
                    updated[s] = m;
                }
                mr.sharedMaterials = updated;
            }
        }

        private static Vector2 ComputeUvAutoTiling(Mesh mesh)
        {
            if (mesh == null || !mesh.isReadable) return new Vector2(2f, 2f);
            Vector2[] uvs = mesh.uv;
            if (uvs == null || uvs.Length < 3) return new Vector2(2f, 2f);

            float minU = float.MaxValue, maxU = float.MinValue;
            float minV = float.MaxValue, maxV = float.MinValue;
            for (int i = 0; i < uvs.Length; i++)
            {
                Vector2 uv = uvs[i];
                if (uv.x < minU) minU = uv.x;
                if (uv.x > maxU) maxU = uv.x;
                if (uv.y < minV) minV = uv.y;
                if (uv.y > maxV) maxV = uv.y;
            }
            float spanU = Mathf.Max(0.06f, maxU - minU);
            float spanV = Mathf.Max(0.06f, maxV - minV);
            return new Vector2(Mathf.Clamp(1.5f / spanU, 1f, 16f), Mathf.Clamp(1.5f / spanV, 1f, 16f));
        }

        private Texture2D CreatePackagingTexture(Color primary, Color accent, Color ink, int style)
        {
            const int sz = 128;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[sz * sz];

            for (int y = 0; y < sz; y++)
            {
                float ny = y / (float)sz;
                for (int x = 0; x < sz; x++)
                {
                    float nx = x / (float)sz;
                    Color c = primary;

                    // Crisp package top/bottom seal bands
                    if (ny < 0.11f || ny > 0.89f) c = Color.Lerp(primary, ink, 0.35f);
                    else if (style == 0)
                    {
                        // Diagonal bold label band + scribbled wordmark dashes + barcode ticks
                        float diag = nx * 0.55f + ny;
                        if (diag > 0.58f && diag < 0.82f) c = accent;
                        if (ny > 0.44f && ny < 0.58f && nx > 0.16f && nx < 0.84f && ((x / 6 + y / 4) % 3 != 0))
                            c = ink;
                    }
                    else if (style == 1)
                    {
                        // Horizontal emblem stripe + wavy highlight + mini nutrition grid scribbles
                        float wave = 0.52f + 0.08f * Mathf.Sin(nx * Mathf.PI * 4f);
                        if (Mathf.Abs(ny - wave) < 0.11f) c = accent;
                        if (Mathf.Abs(ny - wave) < 0.032f && nx > 0.15f && nx < 0.85f) c = ink;
                        if (ny > 0.18f && ny < 0.30f && nx > 0.62f && nx < 0.90f && (x % 5 < 2)) c = ink;
                    }
                    else
                    {
                        // Vertical twin race stripes + center seal badge
                        if (Mathf.Abs(nx - 0.24f) < 0.07f || Mathf.Abs(nx - 0.76f) < 0.07f) c = accent;
                        float dx = nx - 0.5f, dy = ny - 0.52f;
                        if (dx * dx + dy * dy < 0.045f) c = accent;
                        if (dx * dx + dy * dy < 0.020f && (y % 7 < 3)) c = ink;
                    }
                    px[y * sz + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            runtimeTextures.Add(tex);
            return tex;
        }

        private void UpgradeDeskHandles()
        {
            Color offWhite = new Color(0.93f, 0.94f, 0.92f);
            string[] names = { "Desk_Handle1", "Desk_Handle2", "Desk_Handle3" };
            foreach (string hName in names)
            {
                GameObject h = GameObject.Find(hName);
                if (h == null) continue;
                Renderer r = h.GetComponent<Renderer>();
                if (r != null) ApplyColor(r, offWhite);
            }
        }

        private void UpgradeCoffeeMug()
        {
            GameObject mug = GameObject.Find("CoffeeMug");
            if (mug == null) return;

            Transform oldLiq = mug.transform.Find("CoffeeLiquidGroup");
            if (oldLiq != null)
            {
                if (isEditorBuild) DestroyImmediate(oldLiq.gameObject);
                else Destroy(oldLiq.gameObject);
            }

            GameObject liqGroup = new GameObject("CoffeeLiquidGroup");
            liqGroup.transform.SetParent(mug.transform, false);
            coffeeLiquidGroup = liqGroup;

            // Measure the mug opening so the liquid sits inside the rim (the mug mesh is not centred on its pivot)
            Vector3 rimCenter = new Vector3(0f, 0.094f, -0.0136f);
            float innerRadius = 0.034f;
            MeasureMugOpening(mug.transform, ref rimCenter, ref innerRadius);
            liqGroup.transform.localPosition = new Vector3(rimCenter.x, 0f, rimCenter.z);

            float surfaceY = rimCenter.y - 0.016f;
            float d = innerRadius * 2f * 0.94f;
            // Rich dark espresso liquid + warm hazelnut crema rim inside the mug
            CreateCylinder(liqGroup.transform, "CoffeeSurface",   new Vector3(0f, surfaceY, 0f), new Vector3(d, 0.0028f, d), new Color(0.11f, 0.055f, 0.028f));
            CreateCylinder(liqGroup.transform, "CoffeeCremaRing", new Vector3(0f, surfaceY + 0.0022f, 0f), new Vector3(d * 0.94f, 0.0010f, d * 0.94f), new Color(0.42f, 0.25f, 0.12f));
            CreateCylinder(liqGroup.transform, "CoffeeCenter",    new Vector3(0f, surfaceY + 0.0028f, 0f), new Vector3(d * 0.68f, 0.0011f, d * 0.68f), new Color(0.09f, 0.045f, 0.022f));

            bool filled = isEditorBuild || Case01ShiftManager.Instance == null || !Case01ShiftManager.Instance.HasUsedCoffeeMug;
            SetCoffeeMugFilled(filled);
            if (!isEditorBuild) mug.GetComponent<InteractableObject>()?.RefreshCachedRenderers();
        }

        /// <summary>Finds the mug body mesh and measures its top opening (centre + inner radius) in mug-root local space.</summary>
        private static void MeasureMugOpening(Transform mugRoot, ref Vector3 rimCenter, ref float innerRadius)
        {
            MeshFilter body = null;
            foreach (MeshFilter mf in mugRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name == "mug_body") { body = mf; break; }
            }
            if (body == null || body.sharedMesh == null || !body.sharedMesh.isReadable) return;

            Vector3[] verts = body.sharedMesh.vertices;
            if (verts.Length == 0) return;
            var local = new Vector3[verts.Length];
            float maxY = float.MinValue;
            for (int i = 0; i < verts.Length; i++)
            {
                local[i] = mugRoot.InverseTransformPoint(body.transform.TransformPoint(verts[i]));
                if (local[i].y > maxY) maxY = local[i].y;
            }

            Vector3 c = Vector3.zero;
            int n = 0;
            for (int i = 0; i < local.Length; i++)
            {
                if (local[i].y > maxY - 0.003f) { c += local[i]; n++; }
            }
            if (n == 0) return;
            c /= n;

            float rMin = float.MaxValue;
            for (int i = 0; i < local.Length; i++)
            {
                if (local[i].y > maxY - 0.004f)
                {
                    float r = new Vector2(local[i].x - c.x, local[i].z - c.z).magnitude;
                    if (r > 0.01f && r < rMin) rMin = r;
                }
            }
            rimCenter = new Vector3(c.x, maxY, c.z);
            if (rMin < 0.2f) innerRadius = rMin;
        }

        public void SetCoffeeMugFilled(bool filled)
        {
            if (coffeeLiquidGroup != null)
            {
                coffeeLiquidGroup.SetActive(filled);
            }
        }

        private void UpgradeClipboardText()
        {
            GameObject canvasGo = GameObject.Find("ClipboardPaperTextCanvas");
            if (canvasGo == null) return;

            Transform hdrT = canvasGo.transform.Find("HeaderBar/HeaderTxt");
            if (hdrT != null)
            {
                Text h = hdrT.GetComponent<Text>();
                if (h != null) h.text = "DAILY BRIEF";
            }

            Transform bodyT = canvasGo.transform.Find("LogText3D");
            if (bodyT != null)
            {
                Text b = bodyT.GetComponent<Text>();
                if (b != null)
                {
                    b.fontSize = 36;
                    b.lineSpacing = 1.15f;
                    b.text =
                        "<b>FROM THE DIRECTOR</b>\n" +
                        "──────────────────────\n" +
                        "<i>Check the facts,\nnot the noise.</i>\n\n" +
                        "<b>TODAY</b>\n" +
                        "☐  ______________\n" +
                        "☐  ______________\n" +
                        "☐  ______________\n\n" +
                        "<color=#9E1A1A><b>Mail: Drawer B-02</b></color>";
                }
            }
        }

        private void BuildPhoneLcdDisplay()
        {
            GameObject screenObj = GameObject.Find("IPPhone_LCDScreen");
            if (screenObj == null || screenObj.transform.parent == null) return;

            Transform console = screenObj.transform.parent;
            Transform oldLcd = console.Find("PhoneLCDCanvas");
            if (oldLcd != null)
            {
                if (isEditorBuild) DestroyImmediate(oldLcd.gameObject);
                else Destroy(oldLcd.gameObject);
            }

            GameObject go = new GameObject("PhoneLCDCanvas");
            go.transform.SetParent(console, false);
            go.transform.localPosition = screenObj.transform.localPosition + new Vector3(0f, 0.0032f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            const float pxPerMeter = 2400f;
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0.106f * pxPerMeter, 0.050f * pxPerMeter); // 254 x 120 px
            rt.localScale = new Vector3(1f / pxPerMeter, 1f / pxPerMeter, 1f / pxPerMeter);

            GameObject bgGo = new GameObject("LcdBg");
            bgGo.transform.SetParent(go.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            phoneLcdBg = bgGo.AddComponent<Image>();
            phoneLcdBg.color = new Color(0.05f, 0.21f, 0.34f, 1f);
            phoneLcdBg.raycastTarget = false;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            phoneLcdTopLeft = CreateLcdText(bgGo.transform, "TopL", "DHIO · EXT. 504", 15, new Color(0.62f, 0.88f, 1f), TextAnchor.MiddleLeft, true,
                new Vector2(0.04f, 0.70f), new Vector2(0.68f, 0.96f));
            phoneLcdTopLeft.font = font;

            phoneLcdTopRight = CreateLcdText(bgGo.transform, "TopR", "09:00", 15, new Color(0.84f, 0.94f, 1f), TextAnchor.MiddleRight, true,
                new Vector2(0.68f, 0.70f), new Vector2(0.96f, 0.96f));
            phoneLcdTopRight.font = font;

            phoneLcdNumber = CreateLcdText(bgGo.transform, "MainNum", "09:00", 28, Color.white, TextAnchor.MiddleCenter, true,
                new Vector2(0.04f, 0.28f), new Vector2(0.96f, 0.70f));
            phoneLcdNumber.font = font;

            phoneLcdSub = CreateLcdText(bgGo.transform, "Sub", "LINE 1 · READY", 15, new Color(0.74f, 0.93f, 0.82f), TextAnchor.MiddleCenter, false,
                new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.29f));
            phoneLcdSub.font = font;
        }

        private static Text CreateLcdText(Transform parent, string name, string txt, int size, Color col, TextAnchor align, bool bold, Vector2 aMin, Vector2 aMax)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.text = txt;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = col;
            t.alignment = align;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = size;
            t.raycastTarget = false;
            return t;
        }

        public void UpdatePhoneLcd(bool ringing, string topTag, string numberText, string subText, string clockText)
        {
            if (phoneLcdBg == null) return;
            phoneLcdBg.color = ringing ? new Color(0.07f, 0.28f, 0.44f, 1f) : new Color(0.05f, 0.20f, 0.32f, 1f);
            if (phoneLcdTopLeft != null) phoneLcdTopLeft.text = topTag;
            if (phoneLcdTopRight != null) phoneLcdTopRight.text = clockText;
            if (phoneLcdNumber != null) phoneLcdNumber.text = numberText;
            if (phoneLcdSub != null)
            {
                phoneLcdSub.color = ringing ? new Color(1f, 0.88f, 0.46f) : new Color(0.74f, 0.93f, 0.82f);
                phoneLcdSub.text = subText;
            }
        }

        private void UpgradeCitySkyline()
        {
            GameObject mid1 = GameObject.Find("City_Mid1");
            if (mid1 == null) return;
            Transform ext = mid1.transform.parent != null ? mid1.transform.parent : null;
            if (ext == null) return;

            eveningCityWindowMats.Clear();
            eveningBeaconRenderers.Clear();
            eveningStreetLights.Clear();

            Transform oldEnriched = ext.Find("CitySkylineEnriched");
            if (oldEnriched != null)
            {
                if (isEditorBuild) DestroyImmediate(oldEnriched.gameObject);
                else Destroy(oldEnriched.gameObject);
            }

            GameObject root = new GameObject("CitySkylineEnriched");
            root.transform.SetParent(ext, false);

            // 1. Wide street ground & distant horizon ridge so zero infinite void ever peeks between buildings
            CreateBox(root.transform, "City_HorizonGround", new Vector3(26f, -11.35f, -4f), new Vector3(58f, 0.4f, 96f), new Color(0.32f, 0.35f, 0.39f));
            CreateBox(root.transform, "City_HorizonHazeWall", new Vector3(44f, -3.5f, -4f), new Vector3(2f, 16f, 100f), new Color(0.56f, 0.64f, 0.74f));

            // 2. Enrich existing foreground buildings (rooftop parapets, HVAC units, antennas, entrance canopies & evening lit windows)
            string[] fgNames = { "City_FarRightLow1", "City_FarRightLow2", "City_Mid1", "City_Mid2", "City_Mid3", "City_Mid4", "City_Mid5" };
            int winCounter = 0;
            foreach (string fgName in fgNames)
            {
                GameObject fg = GameObject.Find(fgName);
                if (fg == null) continue;

                Renderer[] rds = fg.GetComponentsInChildren<Renderer>(true);
                if (rds.Length > 0)
                {
                    Bounds b = rds[0].bounds;
                    for (int i = 1; i < rds.Length; i++)
                    {
                        if (rds[i] != null) b.Encapsulate(rds[i].bounds);
                    }
                    AddRooftopDetails(root.transform, fgName + "_Roof", b, includeBeacon: fgName == "City_Mid2" || fgName == "City_Mid4");
                }

                foreach (Renderer r in rds)
                {
                    if (r == null) continue;
                    if (r.gameObject.name.Contains("_W_"))
                    {
                        winCounter++;
                        if (winCounter % 3 == 0 && !isEditorBuild)
                        {
                            Material wm = r.material;
                            eveningCityWindowMats.Add(wm);
                        }
                    }
                }
            }

            // 3. Layer 2 Mid-Far Buildings (staggered directly behind foreground gaps!)
            CreateDetailedSkyscraper(root.transform, "City_L2_1", new Vector3(21.0f, -11f, -24.5f), new Vector3(4.8f, 20.5f, 5.4f), new Color(0.58f, 0.63f, 0.70f), 7, 4, true);
            CreateDetailedSkyscraper(root.transform, "City_L2_2", new Vector3(22.0f, -11f, -18.5f), new Vector3(5.0f, 24.0f, 5.2f), new Color(0.66f, 0.63f, 0.60f), 8, 4, false);
            CreateDetailedSkyscraper(root.transform, "City_L2_3", new Vector3(21.5f, -11f, -12.6f), new Vector3(4.6f, 27.5f, 5.0f), new Color(0.52f, 0.60f, 0.69f), 9, 5, true);
            CreateDetailedSkyscraper(root.transform, "City_L2_4", new Vector3(22.4f, -11f,  -7.2f), new Vector3(5.0f, 22.0f, 5.2f), new Color(0.68f, 0.65f, 0.61f), 7, 4, false);
            CreateDetailedSkyscraper(root.transform, "City_L2_5", new Vector3(21.2f, -11f,  -2.2f), new Vector3(4.8f, 29.0f, 5.0f), new Color(0.54f, 0.61f, 0.70f), 10, 5, true);
            CreateDetailedSkyscraper(root.transform, "City_L2_6", new Vector3(22.6f, -11f,   3.0f), new Vector3(5.2f, 25.0f, 5.4f), new Color(0.64f, 0.62f, 0.60f), 8, 4, false);
            CreateDetailedSkyscraper(root.transform, "City_L2_7", new Vector3(21.6f, -11f,   8.8f), new Vector3(4.8f, 26.5f, 5.4f), new Color(0.55f, 0.62f, 0.71f), 9, 4, true);
            CreateDetailedSkyscraper(root.transform, "City_L2_8", new Vector3(22.0f, -11f,  14.8f), new Vector3(5.2f, 21.5f, 5.8f), new Color(0.63f, 0.64f, 0.66f), 7, 4, false);

            // 4. Layer 3 Far Horizon Skyline (tall atmospheric backdrop blocking 100% of horizon gaps)
            for (int i = 0; i < 9; i++)
            {
                float zPos = -30f + i * 6.4f;
                float h = 25f + ((i * 7) % 13);
                float wZ = 6.8f;
                Color farCol = Color.Lerp(new Color(0.46f, 0.54f, 0.65f), new Color(0.56f, 0.60f, 0.68f), (i % 3) * 0.45f);
                CreateDetailedSkyscraper(root.transform, $"City_L3_Tower_{i}", new Vector3(31.5f + (i % 2) * 2.2f, -11f, zPos),
                    new Vector3(5.6f, h, wZ), farCol, 6, 3, i % 3 == 1);
            }

            // 5. Upgrade existing Boulevard Trees (replace primitive box trunks + 4 spheres with organic multi-branch trees & planters!)
            for (int t = 0; t < 4; t++)
            {
                GameObject tree = GameObject.Find($"City_Tree_{t}");
                if (tree != null) RebuildDetailedTree(tree);
            }
            // Extra boulevard trees + slim Milan streetlamps along the avenue
            Vector3[] extraTreePos =
            {
                new Vector3(10.5f, -11f, -17.8f),
                new Vector3(10.3f, -11f,  -0.9f),
                new Vector3(10.7f, -11f,   5.8f)
            };
            for (int e = 0; e < extraTreePos.Length; e++)
            {
                GameObject extraTree = new GameObject($"City_Tree_Extra_{e}");
                extraTree.transform.SetParent(root.transform, false);
                extraTree.transform.position = extraTreePos[e];
                extraTree.transform.rotation = Quaternion.Euler(0f, 45f + e * 95f, 0f);
                RebuildDetailedTree(extraTree);
            }

            float[] lampZs = { -15.5f, -6.0f, 4.2f };
            for (int l = 0; l < lampZs.Length; l++)
            {
                CreateBoulevardLamp(root.transform, $"City_StreetLamp_{l}", new Vector3(9.4f, -11f, lampZs[l]));
            }
        }

        private void AddRooftopDetails(Transform parent, string name, Bounds b, bool includeBeacon)
        {
            float topY = b.max.y;
            Color parapetCol = new Color(0.42f, 0.44f, 0.47f);
            Color hvacCol = new Color(0.55f, 0.57f, 0.60f);

            // Perimeter parapet trim + rooftop penthouse / HVAC units
            CreateBox(parent, name + "_Parapet", new Vector3(b.center.x, topY + 0.14f, b.center.z),
                new Vector3(b.size.x + 0.14f, 0.28f, b.size.z + 0.14f), parapetCol);
            CreateBox(parent, name + "_Penthouse", new Vector3(b.center.x + 0.2f, topY + 0.72f, b.center.z - 0.3f),
                new Vector3(b.size.x * 0.42f, 0.95f, b.size.z * 0.38f), hvacCol);
            CreateBox(parent, name + "_Hvac1", new Vector3(b.center.x - 0.4f, topY + 0.46f, b.center.z + 0.55f),
                new Vector3(0.85f, 0.45f, 0.75f), new Color(0.48f, 0.51f, 0.55f));

            if (includeBeacon)
            {
                CreateCylinder(parent, name + "_Mast", new Vector3(b.center.x, topY + 2.35f, b.center.z),
                    new Vector3(0.08f, 1.8f, 0.08f), new Color(0.68f, 0.70f, 0.74f));
                GameObject beacon = CreateBox(parent, name + "_Beacon", new Vector3(b.center.x, topY + 4.18f, b.center.z),
                    new Vector3(0.18f, 0.18f, 0.18f), new Color(0.95f, 0.20f, 0.18f));
                Renderer br = beacon.GetComponent<Renderer>();
                if (br != null) eveningBeaconRenderers.Add(br);
            }
        }

        private void CreateDetailedSkyscraper(Transform parent, string name, Vector3 groundPos, Vector3 size, Color col, int floors, int cols, bool includeBeacon)
        {
            GameObject bldg = new GameObject(name);
            bldg.transform.SetParent(parent, false);
            bldg.transform.position = groundPos;

            CreateBox(bldg.transform, "Body", new Vector3(0f, size.y * 0.5f, 0f), size, col);
            CreateBox(bldg.transform, "Plinth", new Vector3(0f, 1.4f, 0f), new Vector3(size.x + 0.24f, 2.8f, size.z + 0.24f), col * 0.78f);
            CreateBox(bldg.transform, "RoofCap", new Vector3(0f, size.y + 0.22f, 0f), new Vector3(size.x + 0.22f, 0.44f, size.z + 0.22f), col * 0.84f);
            CreateBox(bldg.transform, "RoofCore", new Vector3(0.2f, size.y + 0.92f, 0f), new Vector3(size.x * 0.46f, 1.0f, size.z * 0.44f), new Color(0.50f, 0.53f, 0.57f));

            if (includeBeacon)
            {
                CreateCylinder(bldg.transform, "Mast", new Vector3(0f, size.y + 2.4f, 0f), new Vector3(0.09f, 1.8f, 0.09f), new Color(0.68f, 0.70f, 0.74f));
                GameObject beacon = CreateBox(bldg.transform, "Beacon", new Vector3(0f, size.y + 4.2f, 0f), new Vector3(0.20f, 0.20f, 0.20f), new Color(0.95f, 0.20f, 0.18f));
                Renderer br = beacon.GetComponent<Renderer>();
                if (br != null) eveningBeaconRenderers.Add(br);
            }

            // Horizontal architectural cornice bands + recessed dark/lit window panels facing the office (-X)
            Color glassOff = new Color(0.22f, 0.30f, 0.38f);
            for (int f = 0; f < floors; f++)
            {
                float fy = 4.0f + f * ((size.y - 5.5f) / Mathf.Max(1, floors));
                if (f % 2 == 0)
                {
                    CreateBox(bldg.transform, $"Cornice_{f}", new Vector3(-size.x * 0.5f - 0.04f, fy - 0.85f, 0f),
                        new Vector3(0.12f, 0.18f, size.z + 0.06f), col * 0.86f);
                }
                for (int c = 0; c < cols; c++)
                {
                    float fz = -size.z * 0.36f + c * ((size.z * 0.72f) / Mathf.Max(1, cols - 1));
                    GameObject win = CreateBox(bldg.transform, $"Win_{f}_{c}", new Vector3(-size.x * 0.5f - 0.02f, fy, fz),
                        new Vector3(0.05f, 1.25f, (size.z * 0.58f) / cols), glassOff);
                    if (((f * 7 + c * 3) % 3 == 0))
                    {
                        Renderer wr = win.GetComponent<Renderer>();
                        if (wr != null && wr.sharedMaterial != null)
                        {
                            eveningCityWindowMats.Add(wr.sharedMaterial);
                        }
                    }
                }
            }
        }

        private void RebuildDetailedTree(GameObject tree)
        {
            for (int i = tree.transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = tree.transform.GetChild(i);
                if (isEditorBuild) DestroyImmediate(ch.gameObject);
                else Destroy(ch.gameObject);
            }

            // Stone planter curb + dark soil + multi-branch cylindrical trunk + 12 layered leaf puffs
            CreateCylinder(tree.transform, "PlanterCurb", new Vector3(0f, 0.20f, 0f), new Vector3(1.55f, 0.20f, 1.55f), new Color(0.62f, 0.61f, 0.58f));
            CreateCylinder(tree.transform, "SoilBed",     new Vector3(0f, 0.32f, 0f), new Vector3(1.36f, 0.08f, 1.36f), new Color(0.22f, 0.17f, 0.13f));

            Color bark = new Color(0.32f, 0.24f, 0.18f);
            CreateCylinder(tree.transform, "TrunkLower", new Vector3(0f, 2.4f, 0f), new Vector3(0.52f, 2.4f, 0.52f), bark);
            CreateCylinder(tree.transform, "TrunkUpper", new Vector3(0.06f, 6.2f, -0.04f), new Vector3(0.36f, 2.2f, 0.36f), bark);

            Vector3[] branchAngles = { new Vector3(28f, 0f, 18f), new Vector3(-24f, 110f, -22f), new Vector3(22f, 230f, -18f) };
            for (int b = 0; b < branchAngles.Length; b++)
            {
                GameObject br = CreateCylinder(tree.transform, $"Branch_{b}", new Vector3(0f, 8.2f, 0f), new Vector3(0.18f, 1.35f, 0.18f), bark);
                br.transform.localRotation = Quaternion.Euler(branchAngles[b]);
            }

            Color[] leafPalette =
            {
                new Color(0.22f, 0.42f, 0.24f),
                new Color(0.27f, 0.49f, 0.28f),
                new Color(0.32f, 0.54f, 0.32f),
                new Color(0.18f, 0.36f, 0.21f)
            };
            Vector3[] clusterPos =
            {
                new Vector3(0.0f,  9.6f,  0.0f), new Vector3(0.2f, 10.9f,  0.1f), new Vector3(-0.9f, 9.4f,  0.8f),
                new Vector3(0.9f,  9.2f, -0.9f), new Vector3(-0.8f, 9.0f, -0.8f), new Vector3( 0.8f, 9.8f,  0.9f),
                new Vector3(0.0f, 10.2f, -1.1f), new Vector3(-1.2f,10.0f,  0.1f), new Vector3( 1.2f,10.1f, -0.1f),
                new Vector3(0.3f,  8.6f,  1.1f), new Vector3(-0.4f, 8.7f, -1.1f), new Vector3( 0.0f,11.4f, -0.2f)
            };
            for (int c = 0; c < clusterPos.Length; c++)
            {
                float s = (c == 0 || c == 1) ? 2.1f : (1.35f + (c % 3) * 0.28f);
                CreateCoolerMesh(tree.transform, PrimitiveType.Sphere, $"LeafCluster_{c}", clusterPos[c],
                    new Vector3(s * 1.08f, s * 0.82f, s), CreateOpaqueMat(leafPalette[c % leafPalette.Length]));
            }
        }

        private void CreateBoulevardLamp(Transform parent, string name, Vector3 groundPos)
        {
            GameObject lamp = new GameObject(name);
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = groundPos;

            CreateCylinder(lamp.transform, "Pole", new Vector3(0f, 3.2f, 0f), new Vector3(0.10f, 3.2f, 0.10f), new Color(0.22f, 0.25f, 0.29f));
            CreateBox(lamp.transform, "Arm", new Vector3(0.32f, 6.32f, 0f), new Vector3(0.70f, 0.08f, 0.10f), new Color(0.22f, 0.25f, 0.29f));
            GameObject bulb = CreateBox(lamp.transform, "LampHead", new Vector3(0.58f, 6.24f, 0f), new Vector3(0.26f, 0.06f, 0.16f), new Color(0.95f, 0.88f, 0.68f));
            Renderer r = bulb.GetComponent<Renderer>();
            if (r != null) eveningBeaconRenderers.Add(r);
        }

        public void UpdateCityEveningWindows(float dusk)
        {
            Color offGlass = new Color(0.22f, 0.30f, 0.38f);
            Color warmLit = new Color(1.00f, 0.86f, 0.52f);
            foreach (Material m in eveningCityWindowMats)
            {
                if (m == null) continue;
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(offGlass, warmLit, dusk));
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", warmLit * (dusk * 1.45f));
            }
            foreach (Renderer r in eveningBeaconRenderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                Material m = r.sharedMaterial;
                m.EnableKeyword("_EMISSION");
                bool isBeacon = r.gameObject.name.Contains("Beacon");
                Color em = isBeacon ? new Color(1f, 0.18f, 0.16f) : new Color(1f, 0.86f, 0.54f);
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", em * (dusk * (isBeacon ? 1.8f : 1.35f)));
            }
        }

        private Material CreateOpaqueMat(Color color)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;
            runtimeMats.Add(m);
            return m;
        }

        private void UpgradeWaterCooler()
        {
            GameObject cooler = GameObject.Find("OfficeWaterCooler");
            if (cooler == null) return;

            for (int i = cooler.transform.childCount - 1; i >= 0; i--)
            {
                Transform ch = cooler.transform.GetChild(i);
                if (ch.name.StartsWith("Cooler_") || ch.name.StartsWith("Jug_") || ch.name.StartsWith("WC_"))
                {
                    if (isEditorBuild) DestroyImmediate(ch.gameObject);
                    else Destroy(ch.gameObject);
                }
            }

            Color bodyOffWhite = new Color(0.91f, 0.92f, 0.94f);
            Color darkSlate    = new Color(0.15f, 0.17f, 0.20f);
            Color brushedSteel = new Color(0.72f, 0.75f, 0.79f);
            Color navyAccent   = new Color(0.12f, 0.24f, 0.38f);

            // 1. Sleek Modern Milan Dispenser Tower + Base Plinth + Front Fascia
            CreateBox(cooler.transform, "WC_Plinth",     new Vector3(0f, 0.022f, 0f), new Vector3(0.39f, 0.044f, 0.39f), darkSlate);
            CreateBox(cooler.transform, "WC_BodyMain",   new Vector3(-0.01f, 0.48f, 0f), new Vector3(0.35f, 0.88f, 0.35f), bodyOffWhite);
            CreateBox(cooler.transform, "WC_SideTrimL",  new Vector3(0.165f, 0.48f, -0.17f), new Vector3(0.016f, 0.86f, 0.016f), darkSlate);
            CreateBox(cooler.transform, "WC_SideTrimR",  new Vector3(0.165f, 0.48f,  0.17f), new Vector3(0.016f, 0.86f, 0.016f), darkSlate);
            CreateBox(cooler.transform, "WC_FrontLower", new Vector3(0.168f, 0.28f, 0f), new Vector3(0.018f, 0.46f, 0.32f), new Color(0.84f, 0.86f, 0.89f));

            // Top Control Fascia + Status LEDs (Hot Red / Cold Blue) + "DHIO HYDRATION" Badge
            CreateBox(cooler.transform, "WC_ControlFascia", new Vector3(0.168f, 0.875f, 0f), new Vector3(0.022f, 0.095f, 0.32f), darkSlate);
            CreateBox(cooler.transform, "WC_HotLed",  new Vector3(0.180f, 0.89f, -0.075f), new Vector3(0.006f, 0.012f, 0.012f), new Color(0.95f, 0.26f, 0.22f));
            CreateBox(cooler.transform, "WC_ColdLed", new Vector3(0.180f, 0.89f,  0.075f), new Vector3(0.006f, 0.012f, 0.012f), new Color(0.24f, 0.68f, 0.98f));
            AddWorldLabel(cooler.transform, "WC_BadgeTxt", new Vector3(0.182f, 0.862f, 0f), Quaternion.Euler(0f, -90f, 0f),
                new Vector2(0.18f, 0.032f), "<b>DHIO HYDRATION</b>", 16, new Color(0.80f, 0.88f, 0.96f));

            // 2. Deep Recessed Alcove + Slotted Stainless Drip Tray + Sculpted Lever Taps & Chrome Spigots
            CreateBox(cooler.transform, "WC_AlcoveBack",  new Vector3(0.140f, 0.675f, 0f), new Vector3(0.095f, 0.26f, 0.27f), new Color(0.10f, 0.11f, 0.14f));
            CreateBox(cooler.transform, "WC_DripPan",     new Vector3(0.192f, 0.555f, 0f), new Vector3(0.105f, 0.026f, 0.27f), darkSlate);
            for (int bar = -2; bar <= 2; bar++)
            {
                CreateBox(cooler.transform, $"WC_DripGrate_{bar}", new Vector3(0.195f, 0.569f, bar * 0.044f),
                    new Vector3(0.088f, 0.004f, 0.012f), brushedSteel);
            }
            // Hot & Cold Lever Paddles + Chrome Spigots
            CreateBox(cooler.transform, "WC_LeverHot",   new Vector3(0.195f, 0.780f, -0.062f), new Vector3(0.038f, 0.042f, 0.026f), new Color(0.86f, 0.18f, 0.18f));
            CreateCylinder(cooler.transform, "WC_SpigotHot",  new Vector3(0.198f, 0.742f, -0.062f), new Vector3(0.014f, 0.018f, 0.014f), brushedSteel);
            CreateBox(cooler.transform, "WC_LeverCold",  new Vector3(0.195f, 0.780f,  0.062f), new Vector3(0.038f, 0.042f, 0.026f), new Color(0.16f, 0.48f, 0.90f));
            CreateCylinder(cooler.transform, "WC_SpigotCold", new Vector3(0.198f, 0.742f,  0.062f), new Vector3(0.014f, 0.018f, 0.014f), brushedSteel);

            // 3. Side Smoked-Glass Cup Dispenser Tube with 4 Visible Stacked White Paper Cups
            CreateBox(cooler.transform, "WC_CupBracket", new Vector3(0.01f, 0.72f, 0.19f), new Vector3(0.045f, 0.24f, 0.035f), darkSlate);
            Material tubeMat = CreateTranslucentMat(new Color(0.76f, 0.84f, 0.90f, 0.34f));
            GameObject cupTube = CreateCoolerMesh(cooler.transform, PrimitiveType.Cylinder, "WC_CupTube", new Vector3(0.01f, 0.72f, 0.232f), new Vector3(0.076f, 0.155f, 0.076f), tubeMat);
            CreateCylinder(cooler.transform, "WC_CupLid", new Vector3(0.01f, 0.878f, 0.232f), new Vector3(0.080f, 0.010f, 0.080f), darkSlate);
            for (int c = 0; c < 4; c++)
            {
                CreateCylinder(cooler.transform, $"WC_PaperCup_{c}", new Vector3(0.01f, 0.625f + c * 0.038f, 0.232f),
                    new Vector3(0.056f, 0.024f, 0.056f), new Color(0.97f, 0.96f, 0.93f));
            }
            _ = cupTube;

            // 4. Tapered Collar Seat + Sculpted 19L Acqua Alpina Damacana Bottle
            CreateCylinder(cooler.transform, "WC_Collar", new Vector3(0f, 0.945f, 0f), new Vector3(0.24f, 0.030f, 0.24f), new Color(0.78f, 0.81f, 0.85f));
            CreateCylinder(cooler.transform, "WC_CollarRing", new Vector3(0f, 0.968f, 0f), new Vector3(0.12f, 0.016f, 0.12f), navyAccent);

            Material jugGlass = CreateTranslucentMat(new Color(0.32f, 0.74f, 0.96f, 0.42f));
            Material jugRibs  = CreateTranslucentMat(new Color(0.20f, 0.60f, 0.88f, 0.56f));
            Material waterMat = CreateTranslucentMat(new Color(0.16f, 0.58f, 0.92f, 0.54f));

            CreateCoolerMesh(cooler.transform, PrimitiveType.Cylinder, "Jug_Neck",     new Vector3(0f, 0.995f, 0f), new Vector3(0.088f, 0.045f, 0.088f), jugGlass);
            CreateCoolerMesh(cooler.transform, PrimitiveType.Sphere,   "Jug_Shoulder", new Vector3(0f, 1.078f, 0f), new Vector3(0.275f, 0.145f, 0.275f), jugGlass);
            CreateCoolerMesh(cooler.transform, PrimitiveType.Cylinder, "Jug_Body",     new Vector3(0f, 1.255f, 0f), new Vector3(0.275f, 0.175f, 0.275f), jugGlass);
            CreateCoolerMesh(cooler.transform, PrimitiveType.Sphere,   "Jug_TopDome",  new Vector3(0f, 1.425f, 0f), new Vector3(0.270f, 0.072f, 0.270f), jugGlass);

            for (int r = 0; r < 4; r++)
            {
                CreateCoolerMesh(cooler.transform, PrimitiveType.Cylinder, $"Jug_Rib_{r}",
                    new Vector3(0f, 1.14f + r * 0.075f, 0f), new Vector3(0.282f, 0.010f, 0.282f), jugRibs);
            }

            // Inner water body (preserves exact 'Jug_WaterInside' name for OfficePropInteractions rising bubbles!)
            CreateCoolerMesh(cooler.transform, PrimitiveType.Cylinder, "Jug_WaterInside", new Vector3(0f, 1.20f, 0f), new Vector3(0.244f, 0.130f, 0.244f), waterMat);
            CreateCoolerMesh(cooler.transform, PrimitiveType.Cylinder, "Jug_WaterMeniscus", new Vector3(0f, 1.328f, 0f), new Vector3(0.246f, 0.005f, 0.246f),
                CreateTranslucentMat(new Color(0.62f, 0.90f, 1.0f, 0.65f)));

            // Crisp wrap-around "ACQUA ALPINA • 19L" brand label facing the room
            CreateBox(cooler.transform, "WC_LabelBand", new Vector3(0.137f, 1.25f, 0f), new Vector3(0.006f, 0.078f, 0.175f), new Color(0.96f, 0.98f, 1f));
            CreateBox(cooler.transform, "WC_LabelTop",  new Vector3(0.138f, 1.282f, 0f), new Vector3(0.005f, 0.014f, 0.175f), navyAccent);
            AddWorldLabel(cooler.transform, "WC_LabelTxt", new Vector3(0.142f, 1.244f, 0f), Quaternion.Euler(0f, -90f, 0f),
                new Vector2(0.165f, 0.056f), "<b>ACQUA ALPINA</b>\n<color=#0284C7>19L PURE SPRING</color>", 18, new Color(0.08f, 0.18f, 0.30f));
        }

        private GameObject CreateCoolerMesh(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>();
            if (c != null)
            {
                if (isEditorBuild) DestroyImmediate(c);
                else Destroy(c);
            }
            Renderer r = obj.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return obj;
        }

        private Material CreateTranslucentMat(Color color)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.88f);
            runtimeMats.Add(m);
            return m;
        }

        // ================= HELPERS =================

        private static void AddInnerInteractable(GameObject target, string id, string label, Vector3 size, Vector3 center)
        {
            BoxCollider bc = target.GetComponent<BoxCollider>();
            if (bc == null) bc = target.AddComponent<BoxCollider>();
            bc.size = size;
            bc.center = center;
            InteractableObject io = target.GetComponent<InteractableObject>();
            if (io == null) io = target.AddComponent<InteractableObject>();
            io.interactableId = id;
            io.displayLabel = label;
            io.requiredViewpointId = "Cabinet";
            io.focusViewpointId = "";
        }

        private static void AddWorldLabel(Transform parent, string name, Vector3 localPos, Quaternion localRot, Vector2 sizeMeters, string text, int fontSize, Color col)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;

            // Uniform 1:1 world-to-pixel scale so typography NEVER stretches or squishes regardless of aspect ratio!
            const float pxPerMeter = 1200f;
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(Mathf.Max(20f, sizeMeters.x * pxPerMeter), Mathf.Max(14f, sizeMeters.y * pxPerMeter));
            rt.localScale = new Vector3(1f / pxPerMeter, 1f / pxPerMeter, 1f / pxPerMeter);

            GameObject tGo = new GameObject("T");
            tGo.transform.SetParent(go.transform, false);
            RectTransform tr = tGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = Vector2.zero; tr.offsetMax = Vector2.zero;
            Text t = tGo.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text;
            int maxFit = Mathf.Clamp(Mathf.RoundToInt(rt.sizeDelta.y * 0.68f), 12, Mathf.Max(14, fontSize));
            t.fontSize = maxFit;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 8;
            t.resizeTextMaxSize = maxFit;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = col;
            t.raycastTarget = false;
        }

        private GameObject CreateBox(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>();
            if (c != null)
            {
                if (isEditorBuild) DestroyImmediate(c);
                else Destroy(c);
            }
            ApplyColor(obj.GetComponent<Renderer>(), color);
            return obj;
        }

        private GameObject CreateCylinder(Transform parent, string name, Vector3 localPos, Vector3 scale, Color color)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            Collider c = obj.GetComponent<Collider>();
            if (c != null)
            {
                if (isEditorBuild) DestroyImmediate(c);
                else Destroy(c);
            }
            ApplyColor(obj.GetComponent<Renderer>(), color);
            return obj;
        }

        private void ApplyColor(Renderer r, Color c)
        {
            if (r == null) return;
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(sh);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            else mat.color = c;
            runtimeMats.Add(mat);
            r.sharedMaterial = mat;
        }
    }
}
