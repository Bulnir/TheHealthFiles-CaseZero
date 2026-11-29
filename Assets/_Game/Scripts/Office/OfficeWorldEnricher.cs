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
        private GameObject cheatCardObj;
        private GameObject espressoPodObj;
        private GameObject prevNoteObj;
        private InteractableObject officeDoorInteractable;
        private Light doorExitBeaconLight;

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
            isEditorBuild = false;
            UpgradeCabinetDrawers();
            UpgradeBookcase();
            SetupOfficeEntranceDoor();
        }

        /// <summary>
        /// Safely applies the final Bookcase and Cabinet Drawer interiors directly in Edit Mode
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
            enricher.runtimeMats.Clear(); // keep materials alive on Edit-Mode preview meshes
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
        }

        public void MarkDrawerItemCollected(string itemId)
        {
            if (itemId == "drawer_it_cheatcard" && cheatCardObj != null) cheatCardObj.SetActive(false);
            else if (itemId == "drawer_espresso_pod" && espressoPodObj != null) espressoPodObj.SetActive(false);
            else if (itemId == "drawer_prev_note" && prevNoteObj != null) prevNoteObj.SetActive(false);
        }

        public void ResetDrawerItemsForShiftRestart()
        {
            if (cheatCardObj != null && (Case01ShiftManager.Instance == null || !Case01ShiftManager.Instance.HasBreachCheatCard))
                cheatCardObj.SetActive(true);
            if (espressoPodObj != null && (Case01ShiftManager.Instance == null || !Case01ShiftManager.Instance.HasSpareEspressoPod))
                espressoPodObj.SetActive(true);
            if (prevNoteObj != null)
                prevNoteObj.SetActive(true);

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
            if (d2 != null)
            {
                SlidingDrawer sd2 = d2.GetComponent<SlidingDrawer>();
                sd2?.RefreshInnerColliders();
            }

            GameObject d3 = GameObject.Find("CabinetDrawer_3");
            if (d3 != null) BuildDrawer3PersonalStash(d3);
        }

        private void BuildDrawer1ITSpares(GameObject drawer)
        {
            ClearChildrenByPrefixes(drawer.transform, "Folder_1_", "FolderTab_1_", "D1_", "IT_BreachCheatCard");

            SlidingDrawer sd = drawer.GetComponent<SlidingDrawer>();
            if (sd != null)
            {
                sd.emptyMessage = "IT Spares & 2023 Audits — looks like Marco left a laminated Hex Cheat-Sheet inside!";
            }

            // Left side: 2 flat thick archival ring binders stacked cleanly
            Color navyBinder = new Color(0.16f, 0.24f, 0.36f);
            Color greyBinder = new Color(0.32f, 0.35f, 0.40f);
            CreateBox(drawer.transform, "D1_BinderBot", new Vector3(-0.08f, -0.115f, -0.09f), new Vector3(0.32f, 0.044f, 0.24f), navyBinder);
            CreateBox(drawer.transform, "D1_BinderSpineB", new Vector3(0.082f, -0.115f, -0.09f), new Vector3(0.008f, 0.036f, 0.16f), new Color(0.90f, 0.88f, 0.80f));

            CreateBox(drawer.transform, "D1_BinderTop", new Vector3(-0.09f, -0.068f, -0.08f), new Vector3(0.30f, 0.042f, 0.23f), greyBinder);
            CreateBox(drawer.transform, "D1_BinderSpineT", new Vector3(0.062f, -0.068f, -0.08f), new Vector3(0.008f, 0.032f, 0.15f), new Color(0.92f, 0.82f, 0.46f));

            // Right side: Dark plastic IT parts caddy + coiled blue spare Cat6 cable
            CreateBox(drawer.transform, "D1_PartsTray", new Vector3(-0.04f, -0.120f, 0.13f), new Vector3(0.24f, 0.038f, 0.18f), new Color(0.18f, 0.20f, 0.23f));
            CreateCylinder(drawer.transform, "D1_SpareCable", new Vector3(-0.05f, -0.095f, 0.13f), new Vector3(0.11f, 0.014f, 0.11f), new Color(0.15f, 0.48f, 0.82f));
            CreateBox(drawer.transform, "D1_UsbPack", new Vector3(0.14f, -0.128f, 0.12f), new Vector3(0.09f, 0.022f, 0.11f), new Color(0.76f, 0.78f, 0.82f));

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
            ClearChildrenByPrefixes(drawer.transform, "Folder_3_", "FolderTab_3_", "D3_", "Drawer_SpareEspressoPod", "Drawer_PrevSpecialistNote");

            SlidingDrawer sd = drawer.GetComponent<SlidingDrawer>();
            if (sd != null)
            {
                sd.emptyMessage = "Previous Specialist's stash — a spare espresso pod and a folded note are tucked inside!";
            }

            // Back-left: Cardboard rolled blueprint/dossier tube + burgundy stapler
            GameObject tube = CreateCylinder(drawer.transform, "D3_DossierTube", new Vector3(-0.04f, -0.112f, -0.15f), new Vector3(0.062f, 0.22f, 0.062f), new Color(0.68f, 0.56f, 0.40f));
            tube.transform.localRotation = Quaternion.Euler(0f, 10f, 90f);
            CreateBox(drawer.transform, "D3_Stapler", new Vector3(-0.14f, -0.122f, 0.04f), new Vector3(0.14f, 0.036f, 0.046f), new Color(0.62f, 0.16f, 0.16f));
            // Yellow sticky note pad stack
            CreateBox(drawer.transform, "D3_StickyPad", new Vector3(0.02f, -0.130f, 0.14f), new Vector3(0.09f, 0.020f, 0.09f), new Color(0.96f, 0.86f, 0.42f));

            // Collectible 1: Spare Espresso Pod (bypasses 1 Caffeine Focus cooldown!)
            espressoPodObj = new GameObject("Drawer_SpareEspressoPod");
            espressoPodObj.transform.SetParent(drawer.transform, false);
            espressoPodObj.transform.localPosition = new Vector3(0.15f, -0.118f, 0.11f);
            CreateBox(espressoPodObj.transform, "PodBox", Vector3.zero, new Vector3(0.085f, 0.042f, 0.085f), new Color(0.24f, 0.15f, 0.10f));
            CreateCylinder(espressoPodObj.transform, "PodCap", new Vector3(0f, 0.026f, 0f), new Vector3(0.042f, 0.012f, 0.042f), new Color(0.84f, 0.66f, 0.26f));
            AddInnerInteractable(espressoPodObj, "drawer_espresso_pod", "Spare Espresso Pod (Instant Caffeine Focus Recharge!)",
                new Vector3(0.11f, 0.07f, 0.11f), Vector3.zero);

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
