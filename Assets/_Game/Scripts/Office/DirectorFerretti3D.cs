using System.Collections;
using UnityEngine;

namespace HealthFiles
{
    /// <summary>
    /// High-craft stylized 3D Director Elena Ferretti in Meeting Room 505 (zero edits to OfficeScene.unity).
    /// Uses bespoke procedural UnityEngine.Mesh geometry + 512x512 painted editorial face & hair textures
    /// (NO puffy balloon spheres/capsules!), faithfully styled after Portraits/supervisor.png:
    /// - Sculpted oval head mesh with smooth jawline, integrated nose bridge & painted hazel eyes / brows / smile / blink
    /// - Sleek custom-lofted side-parted chestnut-espresso bob hair shell with directional strand texture
    /// - Ultra-slim brushed titanium rectangular glasses
    /// - Tailored lofted charcoal-slate blazer with crisp sloped shoulders, flush notched lapels, ivory collared blouse & MDHA pin
    /// - Natural breathing, blinking, conversational hand/head animation, approval nods
    /// - Full stand-up & walk-out animation: exits Meeting Room 505 through the swinging glass door and walks down the corridor to her own office!
    /// </summary>
    public class DirectorFerretti3D : MonoBehaviour
    {
        public static DirectorFerretti3D Instance { get; private set; }

        public Transform MeetingDoorSwingPivot { get; private set; }
        public bool IsBuilt { get; private set; }
        public bool HasLeftMeetingRoom { get; private set; }

        private Transform characterRoot;
        private Transform bodyRig;
        private Transform torsoPivot;
        private Transform headPivot;
        private Transform leftArmPivot;
        private Transform rightArmPivot;
        private Transform leftForearmPivot;
        private Transform rightForearmPivot;
        private Transform leftThighPivot;
        private Transform rightThighPivot;
        private Transform leftKneePivot;
        private Transform rightKneePivot;
        private Transform tableFolderRoot;

        private Material headFaceMaterial;
        private Texture2D faceTexOpen;
        private Texture2D faceTexBlink;
        private Texture2D faceTexTalk;

        private Vector3 torsoBaseLocalPos;
        private Quaternion leftArmSeatedRot;
        private Quaternion rightArmSeatedRot;
        private Quaternion leftForearmSeatedRot;
        private Quaternion rightForearmSeatedRot;

        private float tableTopY = 0.75f;
        private float tableCenterX = 0.55f;
        private float tableFrontZ = 7.78f;
        private float tableBackZ = 8.72f;
        private float seatY = 0.45f;

        private bool isTalking;
        private bool isPlayerInMeeting;
        private bool isWalkingOut;
        private float blinkTimer = 2.9f;
        private float blinkPhase = -1f;
        private float approvalNodTimer;
        private float talkBlend;
        private int lastMouthTexState = -1; // 0=open/idle, 1=blink, 2=talk

        private Coroutine walkOutRoutine;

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
            EnsureBuilt();
        }

        public void EnsureBuilt()
        {
            if (IsBuilt) return;
            IsBuilt = true;

            SetupAcrossMeetingDoor();
            MeasureConferenceTableAndArrangeChairs();
            BuildDirectorFerrettiModel();
        }

        public void SetTalking(bool talking)
        {
            isTalking = talking;
        }

        public void SetPlayerInMeeting(bool inMeeting)
        {
            isPlayerInMeeting = inMeeting;
        }

        public void TriggerApprovalNod()
        {
            approvalNodTimer = 1.15f;
        }

        public void SetMeetingDoorAngle(float yAngleDeg)
        {
            if (MeetingDoorSwingPivot != null)
            {
                MeetingDoorSwingPivot.localRotation = Quaternion.Euler(0f, yAngleDeg, 0f);
            }
        }

        /// <summary>Hides Ferretti immediately when Day 0 is skipped (e.g. Replay or WP4 Sofia shortcut).</summary>
        public void HideImmediately()
        {
            if (walkOutRoutine != null)
            {
                StopCoroutine(walkOutRoutine);
                walkOutRoutine = null;
            }
            isWalkingOut = false;
            HasLeftMeetingRoom = true;
            if (characterRoot != null) characterRoot.gameObject.SetActive(false);
        }

        /// <summary>
        /// After the player walks back to Room 504, Director Ferretti stands up, opens Meeting Room 505's
        /// glass door, walks out into the corridor, and heads down the hallway to her own office!
        /// </summary>
        public void WalkOutToOwnOffice(float initialDelay = 1.0f)
        {
            if (!IsBuilt || HasLeftMeetingRoom || isWalkingOut || characterRoot == null) return;
            if (walkOutRoutine != null) StopCoroutine(walkOutRoutine);
            walkOutRoutine = StartCoroutine(WalkOutToOwnOfficeRoutine(initialDelay));
        }

        public Vector3 GetPlayerSeatCameraPos()
        {
            EnsureBuilt();
            return new Vector3(tableCenterX, tableTopY + 0.56f, tableFrontZ - 0.52f);
        }

        public Vector3 GetPlayerApproachPos()
        {
            EnsureBuilt();
            return new Vector3(tableCenterX - 0.15f, 1.58f, tableFrontZ - 0.60f);
        }

        public Vector3 GetFerrettiLookTarget()
        {
            EnsureBuilt();
            if (headPivot != null)
            {
                return headPivot.position + new Vector3(0f, -0.14f, 0f);
            }
            return new Vector3(tableCenterX, tableTopY + 0.44f, tableBackZ + 0.30f);
        }

        private void Update()
        {
            if (characterRoot == null || !characterRoot.gameObject.activeSelf || isWalkingOut) return;

            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            talkBlend = Mathf.MoveTowards(talkBlend, isTalking ? 1f : 0f, dt * 5.0f);

            // 1. Subtle calm breathing
            if (torsoPivot != null)
            {
                float breath = Mathf.Sin(t * 1.55f) * 0.0035f;
                torsoPivot.localPosition = torsoBaseLocalPos + new Vector3(0f, breath, 0f);
            }

            // 2. Natural blinking & talking texture swap (zero protruding eyelid or lip blocks!)
            bool isBlinkingNow = false;
            if (blinkPhase < 0f)
            {
                blinkTimer -= dt;
                if (blinkTimer <= 0f)
                {
                    blinkPhase = 0f;
                    blinkTimer = Random.Range(3.2f, 5.2f);
                }
            }
            else
            {
                blinkPhase += dt * 7.4f;
                isBlinkingNow = blinkPhase > 0.18f && blinkPhase < 0.82f;
                if (blinkPhase >= 1f) blinkPhase = -1f;
            }

            bool mouthOpenNow = talkBlend > 0.25f && Mathf.Sin(t * 12.5f) > 0.15f;
            int desiredState = isBlinkingNow ? 1 : (mouthOpenNow ? 2 : 0);
            if (desiredState != lastMouthTexState && headFaceMaterial != null)
            {
                lastMouthTexState = desiredState;
                Texture2D tex = desiredState == 1 ? faceTexBlink : (desiredState == 2 ? faceTexTalk : faceTexOpen);
                if (headFaceMaterial.HasProperty("_BaseMap")) headFaceMaterial.SetTexture("_BaseMap", tex);
                headFaceMaterial.mainTexture = tex;
            }

            // 3. Attentive natural head motion & approval nods
            if (headPivot != null)
            {
                float yaw = isPlayerInMeeting
                    ? (Mathf.Sin(t * 0.68f) * 2.8f + Mathf.Sin(t * 1.9f) * 1.2f * talkBlend)
                    : (Mathf.Sin(t * 0.45f) * 7.5f);
                float pitch = isPlayerInMeeting
                    ? (-1.5f + Mathf.Sin(t * 1.25f) * 1.4f + Mathf.Sin(t * 3.4f) * 2.0f * talkBlend)
                    : 8.0f;
                float roll = Mathf.Sin(t * 0.55f) * 1.5f;

                if (approvalNodTimer > 0f)
                {
                    approvalNodTimer = Mathf.Max(0f, approvalNodTimer - dt);
                    float u = 1f - (approvalNodTimer / 1.15f);
                    pitch += Mathf.Sin(u * Mathf.PI * 4f) * 7.0f * (1f - u);
                }

                headPivot.localRotation = Quaternion.Slerp(
                    headPivot.localRotation,
                    Quaternion.Euler(pitch, yaw, roll),
                    Mathf.Clamp01(dt * 6f));
            }

            // 4. Poised conversational hand gesture when talking
            if (rightArmPivot != null)
            {
                float lift = -talkBlend * (4.5f + Mathf.Sin(t * 2.4f) * 3.5f);
                float turn = talkBlend * Mathf.Cos(t * 1.8f) * 3.0f;
                rightArmPivot.localRotation = Quaternion.Slerp(
                    rightArmPivot.localRotation,
                    rightArmSeatedRot * Quaternion.Euler(lift, turn, 0f),
                    Mathf.Clamp01(dt * 5f));
            }
            if (rightForearmPivot != null)
            {
                float foreLift = -talkBlend * (6.0f + Mathf.Sin(t * 2.4f - 0.5f) * 5.0f);
                rightForearmPivot.localRotation = Quaternion.Slerp(
                    rightForearmPivot.localRotation,
                    rightForearmSeatedRot * Quaternion.Euler(foreLift, 0f, 0f),
                    Mathf.Clamp01(dt * 5f));
            }
        }

        private IEnumerator WalkOutToOwnOfficeRoutine(float initialDelay)
        {
            isWalkingOut = true;
            isTalking = false;
            isPlayerInMeeting = false;

            if (initialDelay > 0f) yield return new WaitForSecondsRealtime(initialDelay);

            // Reset face texture to calm neutral
            if (headFaceMaterial != null && faceTexOpen != null)
            {
                if (headFaceMaterial.HasProperty("_BaseMap")) headFaceMaterial.SetTexture("_BaseMap", faceTexOpen);
                headFaceMaterial.mainTexture = faceTexOpen;
            }

            // Phase 1: Stand up smoothly from her chair & lower arms to sides
            Vector3 startPos = characterRoot.position;
            Vector3 standPos = new Vector3(tableCenterX - 0.12f, 0f, tableBackZ + 0.44f);
            Vector3 rigSeatedPos = bodyRig.localPosition;
            Vector3 rigStandingPos = new Vector3(0f, 0.84f, 0f);

            Quaternion lThighStart = leftThighPivot.localRotation;
            Quaternion rThighStart = rightThighPivot.localRotation;
            Quaternion lKneeStart  = leftKneePivot.localRotation;
            Quaternion rKneeStart  = rightKneePivot.localRotation;
            Quaternion lArmStart   = leftArmPivot.localRotation;
            Quaternion rArmStart   = rightArmPivot.localRotation;
            Quaternion lForeStart  = leftForearmPivot.localRotation;
            Quaternion rForeStart  = rightForearmPivot.localRotation;

            const float standDur = 0.85f;
            float elapsed = 0f;
            while (elapsed < standDur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / standDur));
                characterRoot.position = Vector3.Lerp(startPos, standPos, u);
                bodyRig.localPosition = Vector3.Lerp(rigSeatedPos, rigStandingPos, u);
                torsoPivot.localRotation = Quaternion.Slerp(Quaternion.Euler(3.5f, 0f, 0f), Quaternion.identity, u);
                headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.identity, u);

                leftThighPivot.localRotation  = Quaternion.Slerp(lThighStart, Quaternion.identity, u);
                rightThighPivot.localRotation = Quaternion.Slerp(rThighStart, Quaternion.identity, u);
                leftKneePivot.localRotation   = Quaternion.Slerp(lKneeStart,  Quaternion.identity, u);
                rightKneePivot.localRotation  = Quaternion.Slerp(rKneeStart,  Quaternion.identity, u);

                leftArmPivot.localRotation      = Quaternion.Slerp(lArmStart,  Quaternion.Euler(0f, 0f, -5f), u);
                rightArmPivot.localRotation     = Quaternion.Slerp(rArmStart,  Quaternion.Euler(0f, 0f,  5f), u);
                leftForearmPivot.localRotation  = Quaternion.Slerp(lForeStart, Quaternion.Euler(-12f, 0f, 0f), u);
                rightForearmPivot.localRotation = Quaternion.Slerp(rForeStart, Quaternion.Euler(-12f, 0f, 0f), u);
                yield return null;
            }

            // Pick up her briefing folder as she leaves
            if (tableFolderRoot != null) tableFolderRoot.gameObject.SetActive(false);

            // Phase 2: Walk around table -> through Meeting Room 505 glass door -> down corridor to her office (+X end door)
            Vector3[] waypoints =
            {
                standPos,
                new Vector3(-1.45f, 0f, tableBackZ + 0.35f), // Around left side of conference table
                new Vector3(-1.62f, 0f, 7.05f),              // Inside Meeting Room 505 doorway
                new Vector3(-1.62f, 0f, 5.15f),              // Step out into corridor
                new Vector3( 1.20f, 0f, 5.15f),              // Walk past Room 504's glass wall
                new Vector3( 5.15f, 0f, 5.15f)               // Reach end-of-hallway executive office door
            };

            const float walkSpeed = 1.28f;
            float walkClock = 0f;
            bool doorOpened = false;
            bool doorClosed = false;

            for (int w = 0; w < waypoints.Length - 1; w++)
            {
                Vector3 a = waypoints[w];
                Vector3 b = waypoints[w + 1];
                float dist = Vector3.Distance(a, b);
                float segDur = Mathf.Max(0.25f, dist / walkSpeed);
                float segT = 0f;

                // Open Meeting Room 505 door as she approaches segment 1->2
                if (w == 1 && !doorOpened)
                {
                    doorOpened = true;
                    StartCoroutine(AnimateMeetingDoorRoutine(0f, -72f, 0.45f));
                }
                // Close Meeting Room 505 door behind her once in corridor (segment 3->4)
                if (w == 3 && !doorClosed)
                {
                    doorClosed = true;
                    StartCoroutine(AnimateMeetingDoorRoutine(-72f, 0f, 0.55f));
                }

                Vector3 dir = (b - a);
                dir.y = 0f;
                Quaternion targetRot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : characterRoot.rotation;

                while (segT < segDur)
                {
                    segT += Time.deltaTime;
                    walkClock += Time.deltaTime;
                    float frac = Mathf.Clamp01(segT / segDur);

                    characterRoot.position = Vector3.Lerp(a, b, frac);
                    characterRoot.rotation = Quaternion.Slerp(characterRoot.rotation, targetRot, Mathf.Clamp01(Time.deltaTime * 7.5f));

                    // Natural walking stride & subtle bob
                    float swing = Mathf.Sin(walkClock * 6.8f);
                    float bob = Mathf.Abs(swing) * 0.022f;
                    bodyRig.localPosition = rigStandingPos + new Vector3(0f, bob, 0f);

                    leftThighPivot.localRotation  = Quaternion.Euler( swing * 24f, 0f, 0f);
                    rightThighPivot.localRotation = Quaternion.Euler(-swing * 24f, 0f, 0f);
                    leftKneePivot.localRotation   = Quaternion.Euler(Mathf.Max(0f, -swing) * 26f, 0f, 0f);
                    rightKneePivot.localRotation  = Quaternion.Euler(Mathf.Max(0f,  swing) * 26f, 0f, 0f);

                    leftArmPivot.localRotation  = Quaternion.Euler(-swing * 16f, 0f, -5f);
                    rightArmPivot.localRotation = Quaternion.Euler( swing * 16f, 0f,  5f);
                    yield return null;
                }
            }

            SetMeetingDoorAngle(0f);
            HasLeftMeetingRoom = true;
            isWalkingOut = false;
            characterRoot.gameObject.SetActive(false);
            walkOutRoutine = null;
        }

        private IEnumerator AnimateMeetingDoorRoutine(float fromDeg, float toDeg, float dur)
        {
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                SetMeetingDoorAngle(Mathf.SmoothStep(fromDeg, toDeg, Mathf.Clamp01(elapsed / dur)));
                yield return null;
            }
            SetMeetingDoorAngle(toDeg);
        }

        // =========================================================================
        // MEETING ROOM 505 DOOR & FURNITURE LAYOUT
        // =========================================================================

        private void SetupAcrossMeetingDoor()
        {
            GameObject stileL = GameObject.Find("AcrossDoor_StileL");
            if (stileL == null) return;

            Transform extParent = stileL.transform.parent;
            Transform existingPivot = extParent != null ? extParent.Find("AcrossDoorSwingPivot") : null;
            if (existingPivot != null)
            {
                MeetingDoorSwingPivot = existingPivot;
                return;
            }

            GameObject pivotGo = new GameObject("AcrossDoorSwingPivot");
            pivotGo.transform.SetParent(extParent, false);
            pivotGo.transform.position = new Vector3(-2.19f, 0f, 6.48f);
            MeetingDoorSwingPivot = pivotGo.transform;

            string[] doorParts =
            {
                "AcrossDoor_StileL", "AcrossDoor_StileR", "AcrossDoor_TopRail", "AcrossDoor_Kickplate",
                "AcrossDoor_HandleIn", "AcrossDoor_HandleOut", "AcrossDoor_MountTop", "AcrossDoor_MountBot",
                "AcrossDoor_Plaque", "AcrossDoor_PlaqueText"
            };
            foreach (string partName in doorParts)
            {
                GameObject part = GameObject.Find(partName);
                if (part != null) part.transform.SetParent(MeetingDoorSwingPivot, worldPositionStays: true);
            }

            GameObject acrossGlass = GameObject.Find("Across_GlassPane");
            if (acrossGlass != null)
            {
                Renderer glassRend = acrossGlass.GetComponent<Renderer>();
                Material glassMat = glassRend != null ? glassRend.sharedMaterial : null;

                acrossGlass.transform.position = new Vector3(1.08f, 1.42f, 6.48f);
                acrossGlass.transform.localScale = new Vector3(4.30f, 2.60f, 0.03f);

                GameObject doorGlass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                doorGlass.name = "AcrossDoor_GlassLeaf";
                doorGlass.transform.SetParent(MeetingDoorSwingPivot, false);
                doorGlass.transform.localPosition = new Vector3(0.54f, 1.18f, 0f);
                doorGlass.transform.localScale = new Vector3(0.98f, 1.92f, 0.024f);
                Collider dc = doorGlass.GetComponent<Collider>();
                if (dc != null) Destroy(dc);
                if (glassMat != null) doorGlass.GetComponent<Renderer>().sharedMaterial = glassMat;

                GameObject transomGlass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                transomGlass.name = "AcrossDoor_TransomGlass";
                transomGlass.transform.SetParent(extParent, false);
                transomGlass.transform.position = new Vector3(-1.65f, 2.50f, 6.48f);
                transomGlass.transform.localScale = new Vector3(1.12f, 0.46f, 0.024f);
                Collider tc = transomGlass.GetComponent<Collider>();
                if (tc != null) Destroy(tc);
                if (glassMat != null) transomGlass.GetComponent<Renderer>().sharedMaterial = glassMat;
            }
        }

        private void MeasureConferenceTableAndArrangeChairs()
        {
            GameObject tableObj = GameObject.Find("Across_ConfTable");
            if (tableObj != null)
            {
                Renderer[] rends = tableObj.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    tableTopY = Mathf.Clamp(b.max.y, 0.68f, 0.86f);
                    tableCenterX = b.center.x;
                    tableFrontZ = b.min.z;
                    tableBackZ = b.max.z;
                }
            }

            // Push flanking red chairs neatly outward so Ferretti's close-up composition stays clean and executive
            ShiftObjectIfFound("Across_Chair1", new Vector3(tableCenterX - 1.24f, 0f, tableFrontZ - 0.28f));
            ShiftObjectIfFound("Across_Chair2", new Vector3(tableCenterX + 1.24f, 0f, tableFrontZ - 0.28f));
            ShiftObjectIfFound("Across_Chair3", new Vector3(tableCenterX - 1.28f, 0f, tableBackZ + 0.30f));
            ShiftObjectIfFound("Across_Chair4", new Vector3(tableCenterX + 1.28f, 0f, tableBackZ + 0.30f));
        }

        private static void ShiftObjectIfFound(string objName, Vector3 targetPos)
        {
            GameObject go = GameObject.Find(objName);
            if (go != null)
            {
                go.transform.position = new Vector3(targetPos.x, go.transform.position.y, targetPos.z);
            }
        }

        // =========================================================================
        // BESPOKE PROCEDURAL-MESH DIRECTOR ELENA FERRETTI (FAITHFUL TO supervisor.png)
        // =========================================================================

        private void BuildDirectorFerrettiModel()
        {
            Transform extParent = GameObject.Find("Exterior_CorridorAndAcrossOffice")?.transform;

            seatY = Mathf.Clamp(tableTopY - 0.28f, 0.42f, 0.50f);

            // Build Executive Chair separately in Meeting Room 505 so it stays behind when Ferretti stands up & leaves!
            Material matLeather = MakeMat(new Color(0.17f, 0.16f, 0.17f), 0.18f, 0.04f);
            Material matWalnut  = MakeMat(new Color(0.32f, 0.20f, 0.13f), 0.22f, 0.02f);
            Material matChrome  = MakeMat(new Color(0.72f, 0.75f, 0.78f), 0.78f, 0.85f);
            BuildExecutiveChair(extParent, new Vector3(tableCenterX, 0f, tableBackZ + 0.36f), seatY, matLeather, matWalnut, matChrome);

            GameObject root = new GameObject("DirectorElenaFerretti_3D");
            if (extParent != null) root.transform.SetParent(extParent, false);
            root.transform.position = new Vector3(tableCenterX, 0f, tableBackZ + 0.34f);
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Local +Z faces player across table
            characterRoot = root.transform;

            // Matte editorial PBR materials (LOW smoothness so ZERO plastic/balloon shine!)
            Material matBlazer     = MakeMat(new Color(0.19f, 0.20f, 0.23f), 0.08f, 0.02f); // charcoal tailored wool
            Material matLapel      = MakeMat(new Color(0.14f, 0.15f, 0.18f), 0.10f, 0.02f);
            Material matBlouse     = MakeMat(new Color(0.89f, 0.86f, 0.81f), 0.06f, 0.00f); // warm matte ivory (never blown out!)
            Material matTrousers   = MakeMat(new Color(0.16f, 0.17f, 0.20f), 0.08f, 0.02f);
            Material matSkin       = MakeMat(new Color(0.84f, 0.69f, 0.58f), 0.09f, 0.00f); // warm matte Mediterranean skin
            Material matTitanium   = MakeMat(new Color(0.34f, 0.36f, 0.40f), 0.68f, 0.82f); // crisp slim gunmetal-titanium glasses
            Material matLens       = MakeGlassMat(new Color(0.90f, 0.95f, 0.99f, 0.10f));
            Material matGold       = MakeMat(new Color(0.78f, 0.62f, 0.26f), 0.65f, 0.75f);
            Material matBurgundy   = MakeMat(new Color(0.49f, 0.15f, 0.16f), 0.16f, 0.02f);

            // Procedural painted 512x512 face textures (open, blink, subtle talk) + brushed chestnut hair texture
            faceTexOpen  = CreateFerrettiFaceTexture(eyesClosed: false, mouthOpen: false);
            faceTexBlink = CreateFerrettiFaceTexture(eyesClosed: true,  mouthOpen: false);
            faceTexTalk  = CreateFerrettiFaceTexture(eyesClosed: false, mouthOpen: true);
            headFaceMaterial = MakeTexturedMat(faceTexOpen, smoothness: 0.09f);

            Texture2D hairTex = CreateChestnutHairTexture();
            Material matHair = MakeTexturedMat(hairTex, smoothness: 0.16f);

            // Body Rig root (moves smoothly up from seated hip height to standing hip height when leaving!)
            GameObject rigGo = new GameObject("BodyRig");
            rigGo.transform.SetParent(characterRoot, false);
            rigGo.transform.localPosition = new Vector3(0f, seatY + 0.08f, 0.02f);
            bodyRig = rigGo.transform;

            // === 1. ARTICULATED LEGS (SEATED -> STANDING/WALKING) ===
            Mesh thighMesh = BuildLoftedTubeMesh(0.42f, 0.068f, 0.052f, 16);
            Mesh calfMesh  = BuildLoftedTubeMesh(0.40f, 0.050f, 0.036f, 16);

            leftThighPivot  = CreateLegLimb(bodyRig, "LeftLeg",  -0.085f, thighMesh, calfMesh, matTrousers, matLeather, out leftKneePivot);
            rightThighPivot = CreateLegLimb(bodyRig, "RightLeg",  0.085f, thighMesh, calfMesh, matTrousers, matLeather, out rightKneePivot);

            // Seated bend
            leftThighPivot.localRotation  = Quaternion.Euler(-84f,  4f, 0f);
            rightThighPivot.localRotation = Quaternion.Euler(-84f, -4f, 0f);
            leftKneePivot.localRotation   = Quaternion.Euler( 84f,  0f, 0f);
            rightKneePivot.localRotation  = Quaternion.Euler( 84f,  0f, 0f);

            // === 2. TAILORED LOFTED BLAZER TORSO (ZERO BALLOON SPHERES!) ===
            GameObject torsoGo = new GameObject("TorsoPivot");
            torsoGo.transform.SetParent(bodyRig, false);
            torsoBaseLocalPos = new Vector3(0f, 0.02f, 0f);
            torsoGo.transform.localPosition = torsoBaseLocalPos;
            torsoGo.transform.localRotation = Quaternion.Euler(3.5f, 0f, 0f);
            torsoPivot = torsoGo.transform;

            // Single seamless architectural blazer torso with clean tapered waist & natural sloped executive shoulders
            Mesh blazerMesh = BuildTailoredBlazerTorsoMesh();
            CreateMeshPart(torsoPivot, "TailoredBlazer", blazerMesh, Vector3.zero, Quaternion.identity, matBlazer);

            // Flush V-neck ivory blouse inset (conforms right inside the jacket opening!)
            Mesh blouseMesh = BuildBlouseVInsetMesh();
            CreateMeshPart(torsoPivot, "IvoryBlouseFront", blouseMesh, new Vector3(0f, 0f, 0.002f), Quaternion.identity, matBlouse);

            // Clean slim open shirt collar blades framing the neck (exact supervisor.png neckline!)
            Mesh collarL = BuildSlimFlatWedge(0.044f, 0.058f, 0.008f);
            CreateMeshPart(torsoPivot, "ShirtCollarL", collarL, new Vector3(-0.042f, 0.442f, 0.054f), Quaternion.Euler(14f,  26f, -18f), matBlouse);
            CreateMeshPart(torsoPivot, "ShirtCollarR", collarL, new Vector3( 0.042f, 0.442f, 0.054f), Quaternion.Euler(14f, -26f,  18f), matBlouse);
            CreatePart(torsoPivot, PrimitiveType.Cylinder, "ShirtCollarBack", new Vector3(0f, 0.448f, 0.002f), new Vector3(0.106f, 0.020f, 0.098f), Quaternion.identity, matBlouse);

            // Flush tailored notched blazer lapels lying neatly along the V-opening
            Mesh lapelMesh = BuildSlimFlatWedge(0.042f, 0.205f, 0.009f);
            CreateMeshPart(torsoPivot, "LapelL", lapelMesh, new Vector3(-0.064f, 0.340f, 0.098f), Quaternion.Euler(6f,  18f, -17f), matLapel);
            CreateMeshPart(torsoPivot, "LapelR", lapelMesh, new Vector3( 0.064f, 0.340f, 0.098f), Quaternion.Euler(6f, -18f,  17f), matLapel);

            // Delicate MDHA Director Lapel Pin on her left lapel
            CreatePart(torsoPivot, PrimitiveType.Cylinder, "MdhaPinRim",  new Vector3(0.072f, 0.365f, 0.108f), new Vector3(0.015f, 0.003f, 0.015f), Quaternion.Euler(90f, 0f, 0f), matGold);
            CreatePart(torsoPivot, PrimitiveType.Cylinder, "MdhaPinCore", new Vector3(0.072f, 0.365f, 0.110f), new Vector3(0.009f, 0.003f, 0.009f), Quaternion.Euler(90f, 0f, 0f), matBurgundy);

            // === 3. SLIM TAILORED ARMS & HANDS (ZERO BULKY BICEPS!) ===
            Mesh upperArmMesh = BuildLoftedTubeMesh(0.255f, 0.044f, 0.036f, 16);
            Mesh forearmMesh  = BuildLoftedTubeMesh(0.235f, 0.035f, 0.026f, 16);
            Mesh handMesh     = BuildStylizedHandMesh();

            leftArmPivot  = CreateTailoredArm(torsoPivot, "LeftArm",  -0.172f, upperArmMesh, forearmMesh, handMesh, matBlazer, matBlouse, matSkin, out leftForearmPivot);
            rightArmPivot = CreateTailoredArm(torsoPivot, "RightArm",  0.172f, upperArmMesh, forearmMesh, handMesh, matBlazer, matBlouse, matSkin, out rightForearmPivot);

            // Graceful seated executive pose resting near the dossier on the table
            leftArmSeatedRot      = Quaternion.Euler(-16f,  10f, -8f);
            rightArmSeatedRot     = Quaternion.Euler(-16f, -10f,  8f);
            leftForearmSeatedRot  = Quaternion.Euler(-74f,  22f,  0f);
            rightForearmSeatedRot = Quaternion.Euler(-74f, -22f,  0f);

            leftArmPivot.localRotation      = leftArmSeatedRot;
            rightArmPivot.localRotation     = rightArmSeatedRot;
            leftForearmPivot.localRotation  = leftForearmSeatedRot;
            rightForearmPivot.localRotation = rightForearmSeatedRot;

            // === 4. SLENDER NECK, SCULPTED HEAD + 512x512 EDITORIAL FACE, TITANIUM GLASSES & SLEEK BOB HAIR ===
            Mesh neckMesh = BuildLoftedTubeMesh(0.095f, 0.046f, 0.042f, 18);
            CreateMeshPart(torsoPivot, "Neck", neckMesh, new Vector3(0f, 0.515f, 0.006f), Quaternion.identity, matSkin);

            GameObject headGo = new GameObject("HeadPivot");
            headGo.transform.SetParent(torsoPivot, false);
            headGo.transform.localPosition = new Vector3(0f, 0.585f, 0.012f);
            headPivot = headGo.transform;

            // Custom sculpted stylized head mesh with contoured jawline, delicate cheekbones & built-in subtle nose ridge!
            Mesh headMesh = BuildSculptedHeadMesh();
            CreateMeshPart(headPivot, "SculptedHead", headMesh, Vector3.zero, Quaternion.identity, headFaceMaterial);

            // Ultra-slim brushed titanium rectangular glasses (exact supervisor.png silhouette!)
            BuildSlimTitaniumGlasses(headPivot, matTitanium, matLens);

            // Custom sculpted sleek shoulder-length side-parted chestnut bob hair shell (ZERO lumpy spheres!)
            Mesh bobHairMesh = BuildSleekBobHairMesh();
            CreateMeshPart(headPivot, "SleekChestnutBob", bobHairMesh, Vector3.zero, Quaternion.identity, matHair);

            // === 5. CONFERENCE TABLE PROPS & SOFT BALANCED KEY LIGHT ===
            BuildConferenceTableProps(extParent, matGold, matBurgundy);

            GameObject keyGo = new GameObject("FerrettiMeetingKeyLight");
            keyGo.transform.SetParent(characterRoot, false);
            keyGo.transform.localPosition = new Vector3(-0.42f, 1.92f, 1.15f);
            Light keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.color = new Color(1.00f, 0.95f, 0.88f);
            keyLight.intensity = 1.05f; // Balanced — never blows out face or blouse!
            keyLight.range = 4.0f;
            keyLight.shadows = LightShadows.None;
        }

        private static Transform CreateLegLimb(Transform parent, string name, float xOffset, Mesh thighMesh, Mesh calfMesh, Material matTrousers, Material matShoe, out Transform kneePivotOut)
        {
            GameObject hipGo = new GameObject($"{name}_HipPivot");
            hipGo.transform.SetParent(parent, false);
            hipGo.transform.localPosition = new Vector3(xOffset, 0f, 0f);
            CreateMeshPart(hipGo.transform, $"{name}_Thigh", thighMesh, Vector3.zero, Quaternion.identity, matTrousers);

            GameObject kneeGo = new GameObject($"{name}_KneePivot");
            kneeGo.transform.SetParent(hipGo.transform, false);
            kneeGo.transform.localPosition = new Vector3(0f, -0.42f, 0f);
            CreateMeshPart(kneeGo.transform, $"{name}_Calf", calfMesh, Vector3.zero, Quaternion.identity, matTrousers);

            CreatePart(kneeGo.transform, PrimitiveType.Cube, $"{name}_Shoe", new Vector3(0f, -0.42f, 0.045f), new Vector3(0.075f, 0.055f, 0.175f), Quaternion.identity, matShoe);
            kneePivotOut = kneeGo.transform;
            return hipGo.transform;
        }

        private static Transform CreateTailoredArm(Transform torso, string name, float xOffset, Mesh upperMesh, Mesh foreMesh, Mesh handMesh, Material matBlazer, Material matBlouse, Material matSkin, out Transform forePivotOut)
        {
            GameObject shGo = new GameObject($"{name}_ShoulderPivot");
            shGo.transform.SetParent(torso, false);
            shGo.transform.localPosition = new Vector3(xOffset, 0.375f, 0.002f);

            // Subtle smooth shoulder cap matching sleeve radius (0.045m, flush with tailored blazer shoulder — NOT a giant ball!)
            CreatePart(shGo.transform, PrimitiveType.Sphere, $"{name}_Cap", Vector3.zero, new Vector3(0.088f, 0.086f, 0.090f), Quaternion.identity, matBlazer);
            CreateMeshPart(shGo.transform, $"{name}_Upper", upperMesh, Vector3.zero, Quaternion.identity, matBlazer);

            GameObject elGo = new GameObject($"{name}_ElbowPivot");
            elGo.transform.SetParent(shGo.transform, false);
            elGo.transform.localPosition = new Vector3(0f, -0.255f, 0f);
            CreateMeshPart(elGo.transform, $"{name}_Forearm", foreMesh, Vector3.zero, Quaternion.identity, matBlazer);
            CreatePart(elGo.transform, PrimitiveType.Cylinder, $"{name}_Cuff", new Vector3(0f, -0.232f, 0f), new Vector3(0.052f, 0.012f, 0.052f), Quaternion.identity, matBlouse);
            CreateMeshPart(elGo.transform, $"{name}_Hand", handMesh, new Vector3(0f, -0.245f, 0f), Quaternion.identity, matSkin);

            forePivotOut = elGo.transform;
            return shGo.transform;
        }

        private static void BuildSlimTitaniumGlasses(Transform head, Material matMetal, Material matLens)
        {
            Transform gRoot = new GameObject("TitaniumGlasses").transform;
            gRoot.SetParent(head, false);
            gRoot.localPosition = new Vector3(0f, 0.015f, 0.089f);

            const float rimT  = 0.0024f;
            const float lensW = 0.039f;
            const float lensH = 0.023f;

            foreach (float sign in new[] { -1f, 1f })
            {
                float cx = sign * 0.031f;
                // Sleek rectangular wire rims matching supervisor.png (thin top & bottom wire, crisp edges)
                CreatePart(gRoot, PrimitiveType.Cube, $"RimTop_{sign}", new Vector3(cx,  lensH * 0.5f, 0f), new Vector3(lensW, rimT, rimT), Quaternion.identity, matMetal);
                CreatePart(gRoot, PrimitiveType.Cube, $"RimBot_{sign}", new Vector3(cx, -lensH * 0.5f, 0f), new Vector3(lensW * 0.92f, rimT * 0.72f, rimT * 0.72f), Quaternion.identity, matMetal);
                CreatePart(gRoot, PrimitiveType.Cube, $"RimOut_{sign}", new Vector3(cx + sign * (lensW * 0.5f), 0f, 0f), new Vector3(rimT, lensH, rimT), Quaternion.identity, matMetal);
                CreatePart(gRoot, PrimitiveType.Cube, $"RimIn_{sign}",  new Vector3(cx - sign * (lensW * 0.5f), 0f, 0f), new Vector3(rimT, lensH * 0.88f, rimT), Quaternion.identity, matMetal);
                CreatePart(gRoot, PrimitiveType.Cube, $"Lens_{sign}",   new Vector3(cx, 0f, 0f), new Vector3(lensW - rimT, lensH - rimT, 0.0012f), Quaternion.identity, matLens);
                CreatePart(gRoot, PrimitiveType.Cube, $"Temple_{sign}", new Vector3(sign * 0.062f, 0.003f, -0.050f), new Vector3(0.0022f, 0.0024f, 0.102f), Quaternion.Euler(0f, sign * 11f, 0f), matMetal);
            }
            CreatePart(gRoot, PrimitiveType.Cube, "NoseBridgeBar", new Vector3(0f, 0.004f, 0.001f), new Vector3(0.023f, rimT, rimT), Quaternion.identity, matMetal);
        }

        private static void BuildExecutiveChair(Transform parent, Vector3 worldPos, float seatY, Material matLeather, Material matWalnut, Material matChrome)
        {
            GameObject chair = new GameObject("DirectorExecutiveChair_505");
            if (parent != null) chair.transform.SetParent(parent, false);
            chair.transform.position = worldPos;
            chair.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            CreatePart(chair.transform, PrimitiveType.Cube,     "ChairSeat",     new Vector3(0f, seatY - 0.02f, -0.02f), new Vector3(0.50f, 0.075f, 0.46f), Quaternion.identity, matLeather);
            CreatePart(chair.transform, PrimitiveType.Cube,     "ChairBack",     new Vector3(0f, seatY + 0.36f, -0.22f), new Vector3(0.46f, 0.66f, 0.065f), Quaternion.Euler(-6f, 0f, 0f), matLeather);
            CreatePart(chair.transform, PrimitiveType.Cube,     "ChairBackTrim", new Vector3(0f, seatY + 0.36f, -0.255f), new Vector3(0.48f, 0.68f, 0.018f), Quaternion.Euler(-6f, 0f, 0f), matWalnut);
            CreatePart(chair.transform, PrimitiveType.Cube,     "ArmrestL",      new Vector3(-0.26f, seatY + 0.16f, -0.02f), new Vector3(0.048f, 0.038f, 0.32f), Quaternion.identity, matWalnut);
            CreatePart(chair.transform, PrimitiveType.Cube,     "ArmrestR",      new Vector3( 0.26f, seatY + 0.16f, -0.02f), new Vector3(0.048f, 0.038f, 0.32f), Quaternion.identity, matWalnut);
            CreatePart(chair.transform, PrimitiveType.Cylinder, "ChairPost",     new Vector3(0f, seatY * 0.48f, -0.03f), new Vector3(0.050f, seatY * 0.48f, 0.050f), Quaternion.identity, matChrome);
            CreatePart(chair.transform, PrimitiveType.Cylinder, "ChairBase",     new Vector3(0f, 0.032f, -0.03f), new Vector3(0.44f, 0.032f, 0.44f), Quaternion.identity, matChrome);
        }

        private void BuildConferenceTableProps(Transform extParent, Material matGold, Material matBurgundy)
        {
            GameObject props = new GameObject("MeetingRoom505_BriefingProps");
            if (extParent != null) props.transform.SetParent(extParent, false);
            props.transform.position = new Vector3(tableCenterX, tableTopY + 0.004f, tableBackZ - 0.24f);

            Material matManila = MakeMat(new Color(0.82f, 0.74f, 0.58f), 0.10f, 0.00f);
            Material matPaper  = MakeMat(new Color(0.92f, 0.89f, 0.83f), 0.08f, 0.00f);
            Material matInk    = MakeMat(new Color(0.24f, 0.25f, 0.28f), 0.10f, 0.00f);
            Material matPorc   = MakeMat(new Color(0.92f, 0.90f, 0.86f), 0.48f, 0.02f);
            Material matCoffee = MakeMat(new Color(0.18f, 0.10f, 0.05f), 0.65f, 0.00f);

            GameObject folderGo = new GameObject("DirectorBriefingFolder");
            folderGo.transform.SetParent(props.transform, false);
            tableFolderRoot = folderGo.transform;

            CreatePart(folderGo.transform, PrimitiveType.Cube, "FolderCover", new Vector3(0f, 0.005f, 0f), new Vector3(0.35f, 0.007f, 0.25f), Quaternion.Euler(0f, 5f, 0f), matManila);
            CreatePart(folderGo.transform, PrimitiveType.Cube, "FolderSheet", new Vector3(0.01f, 0.009f, 0f), new Vector3(0.30f, 0.003f, 0.21f), Quaternion.Euler(0f, 5f, 0f), matPaper);
            CreatePart(folderGo.transform, PrimitiveType.Cube, "SheetHeader", new Vector3(0.01f, 0.011f, -0.068f), new Vector3(0.24f, 0.002f, 0.022f), Quaternion.Euler(0f, 5f, 0f), matBurgundy);
            CreatePart(folderGo.transform, PrimitiveType.Cube, "SheetLine1",  new Vector3(0.01f, 0.011f, -0.020f), new Vector3(0.22f, 0.002f, 0.009f), Quaternion.Euler(0f, 5f, 0f), matInk);
            CreatePart(folderGo.transform, PrimitiveType.Cube, "SheetLine2",  new Vector3(0.01f, 0.011f,  0.018f), new Vector3(0.19f, 0.002f, 0.009f), Quaternion.Euler(0f, 5f, 0f), matInk);
            CreatePart(folderGo.transform, PrimitiveType.Cylinder, "DirectorPen", new Vector3(-0.21f, 0.008f, -0.02f), new Vector3(0.008f, 0.072f, 0.008f), Quaternion.Euler(90f, 22f, 0f), matGold);

            CreatePart(props.transform, PrimitiveType.Cylinder, "CupSaucer",   new Vector3(-0.34f, 0.006f, 0.04f), new Vector3(0.110f, 0.006f, 0.110f), Quaternion.identity, matPorc);
            CreatePart(props.transform, PrimitiveType.Cylinder, "CupBody",     new Vector3(-0.34f, 0.040f, 0.04f), new Vector3(0.064f, 0.034f, 0.064f), Quaternion.identity, matPorc);
            CreatePart(props.transform, PrimitiveType.Cylinder, "CupEspresso", new Vector3(-0.34f, 0.068f, 0.04f), new Vector3(0.054f, 0.007f, 0.054f), Quaternion.identity, matCoffee);
        }

        // =========================================================================
        // PROCEDURAL MESH GENERATORS (TAILORED BLAZER, SCULPTED HEAD, SLEEK BOB HAIR)
        // =========================================================================

        private static Mesh BuildTailoredBlazerTorsoMesh()
        {
            // Clean architectural cross-sections (y, rx, rz, zOffset) — slim waist, subtle bust, crisp sloped executive shoulders!
            (float y, float rx, float rz, float zOff)[] rings =
            {
                (-0.04f, 0.150f, 0.104f,  0.000f), // hip hem
                ( 0.04f, 0.136f, 0.095f,  0.000f), // lower waist
                ( 0.13f, 0.128f, 0.090f,  0.002f), // tailored waist
                ( 0.23f, 0.148f, 0.106f,  0.008f), // ribcage
                ( 0.31f, 0.162f, 0.112f,  0.010f), // upper chest
                ( 0.38f, 0.180f, 0.098f,  0.004f), // tailored executive shoulders
                ( 0.425f,0.125f, 0.078f,  0.002f), // crisp sloped trapezius
                ( 0.455f,0.064f, 0.060f,  0.002f)  // collar base
            };
            return BuildLoftedEllipticalMesh("TailoredBlazerMesh", rings, 24, capBottom: true, capTop: true);
        }

        private static Mesh BuildBlouseVInsetMesh()
        {
            // Clean V-shaped ivory blouse front nestled flush inside the charcoal blazer
            Mesh m = new Mesh { name = "BlouseVInsetMesh" };
            Vector3[] verts =
            {
                new Vector3( 0.000f, 0.185f, 0.104f), // bottom V tip
                new Vector3(-0.056f, 0.330f, 0.112f), // mid-left
                new Vector3( 0.056f, 0.330f, 0.112f), // mid-right
                new Vector3(-0.068f, 0.435f, 0.074f), // top-left collar
                new Vector3( 0.068f, 0.435f, 0.074f), // top-right collar
                new Vector3( 0.000f, 0.440f, 0.080f)  // top-center neck V
            };
            int[] tris =
            {
                0, 2, 1,
                1, 2, 5,
                1, 5, 3,
                2, 4, 5
            };
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSculptedHeadMesh()
        {
            // Smooth, gracefully tapered stylized oval head with integrated nose bridge & planar-cylindrical face UV mapping
            const int segs = 32;
            (float y, float rx, float rz, float zOff)[] rings =
            {
                (-0.096f, 0.022f, 0.026f,  0.012f), // chin tip
                (-0.082f, 0.044f, 0.052f,  0.012f), // chin curve
                (-0.062f, 0.062f, 0.068f,  0.008f), // tapered jaw
                (-0.036f, 0.073f, 0.078f,  0.005f), // lower cheek
                (-0.008f, 0.078f, 0.084f,  0.003f), // cheekbone
                ( 0.020f, 0.078f, 0.086f,  0.001f), // eye level
                ( 0.048f, 0.076f, 0.086f, -0.002f), // forehead
                ( 0.076f, 0.068f, 0.078f, -0.006f), // upper forehead
                ( 0.098f, 0.048f, 0.056f, -0.008f), // crown
                ( 0.110f, 0.016f, 0.020f, -0.008f)  // top
            };

            int rowCount = rings.Length;
            int vertCount = rowCount * (segs + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs   = new Vector2[vertCount];
            int[] tris      = new int[(rowCount - 1) * segs * 6];

            for (int r = 0; r < rowCount; r++)
            {
                float y = rings[r].y;
                float rx = rings[r].rx;
                float rz = rings[r].rz;
                float zOff = rings[r].zOff;
                float v = Mathf.InverseLerp(-0.096f, 0.110f, y);

                for (int s = 0; s <= segs; s++)
                {
                    // Angle 0 = front (+Z), goes -PI .. +PI so U = 0.5 is dead-center of the face!
                    float u = (float)s / segs;
                    float ang = (u - 0.5f) * Mathf.PI * 2f;
                    float sinA = Mathf.Sin(ang);
                    float cosA = Mathf.Cos(ang);

                    float px = sinA * rx;
                    float pz = cosA * rz + zOff;

                    // Subtle integrated nose-bridge ridge right at front center (cosA > 0.92, y in [-0.032..0.022])
                    if (cosA > 0.90f && y > -0.035f && y < 0.026f)
                    {
                        float noseAng = Mathf.Pow(Mathf.InverseLerp(0.90f, 1.0f, cosA), 2f);
                        float noseY = 1f - Mathf.Abs((y + 0.008f) / 0.032f);
                        pz += Mathf.Clamp01(noseY) * noseAng * 0.011f;
                    }

                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(px, y, pz);
                    uvs[idx]   = new Vector2(u, v);
                }
            }

            int ti = 0;
            for (int r = 0; r < rowCount - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + (segs + 1);
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                }
            }

            Mesh m = new Mesh { name = "SculptedHeadMesh" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSleekBobHairMesh()
        {
            // Sleek, tailored side-parted shoulder-length bob hair shell (exact silhouette of supervisor.png — ZERO sausage lumps!)
            // Covers crown, back, and smoothly curved side curtains curving inward cleanly at chin/collarbone level!
            const int segs = 36;
            const int rows = 14;
            float[] ys =
            {
                -0.145f, -0.120f, -0.090f, -0.058f, -0.025f, 0.008f,
                 0.038f,  0.064f,  0.086f,  0.104f,  0.118f, 0.125f, 0.126f, 0.124f
            };
            float[] rxs =
            {
                0.084f, 0.096f, 0.103f, 0.105f, 0.104f, 0.102f,
                0.099f, 0.094f, 0.084f, 0.068f, 0.044f, 0.022f, 0.008f, 0.002f
            };
            float[] rzs =
            {
                0.088f, 0.098f, 0.104f, 0.106f, 0.106f, 0.106f,
                0.105f, 0.102f, 0.094f, 0.078f, 0.052f, 0.026f, 0.010f, 0.002f
            };

            // Build double-sided smooth bob shell by wrapping angle around the BACK & SIDES, leaving the face opening cleanly framed!
            // Angle 0 = BACK (-Z), +/-PI = FRONT (+Z).
            int vertCount = rows * (segs + 1);
            Vector3[] verts = new Vector3[vertCount];
            Vector2[] uvs   = new Vector2[vertCount];

            for (int r = 0; r < rows; r++)
            {
                float y = ys[r];
                float rx = rxs[r];
                float rz = rzs[r];
                float v = (float)r / (rows - 1);

                // Face opening narrows at forehead (side-part sweep!) and opens gracefully around cheeks/chin
                float faceHalfGapRad;
                if (y >= 0.082f)      faceHalfGapRad = 0.0f;  // full crown coverage on top
                else if (y >= 0.056f) faceHalfGapRad = Mathf.Lerp(0.72f, 0.0f, (y - 0.056f) / 0.026f); // forehead hairline
                else if (y >= -0.05f) faceHalfGapRad = 0.86f; // clean framing beside glasses & cheeks
                else                  faceHalfGapRad = Mathf.Lerp(0.68f, 0.86f, (y + 0.145f) / 0.095f); // curves gently inward at chin tips!

                float maxSpan = Mathf.PI - faceHalfGapRad; // angular span on each side from back (-Z)

                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    // Asymmetric subtle side-part offset near forehead (matching supervisor.png!)
                    float partShift = (y > 0.02f && y < 0.09f) ? 0.10f * Mathf.Sin(Mathf.InverseLerp(0.02f, 0.09f, y) * Mathf.PI) : 0f;
                    float angFromBack = Mathf.Lerp(-maxSpan, maxSpan, u) + partShift;

                    float sinA = Mathf.Sin(angFromBack);
                    float cosA = Mathf.Cos(angFromBack);

                    // Subtle soft bevel taper on the bottom bob edge so it hugs inward neatly
                    float px = sinA * rx;
                    float pz = -cosA * rz - 0.006f;

                    // Keep front hair tips slightly forward past ears so bob frames face nicely
                    if (y < 0.04f && Mathf.Abs(angFromBack) > 1.3f)
                    {
                        pz += 0.012f;
                    }

                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(px, y, pz);
                    uvs[idx]   = new Vector2(u * 2f, v);
                }
            }

            // Two-sided triangles so inner underside of bob hair tips never looks hollow!
            int quadCount = (rows - 1) * segs;
            int[] tris = new int[quadCount * 12];
            int ti = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + (segs + 1);
                    int d = c + 1;
                    // Outer face
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                    // Inner face
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m = new Mesh { name = "SleekBobHairMesh" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLoftedTubeMesh(float length, float topRadius, float bottomRadius, int segs)
        {
            (float y, float rx, float rz, float zOff)[] rings =
            {
                (-length,        bottomRadius, bottomRadius, 0f),
                (-length * 0.5f, Mathf.Lerp(topRadius, bottomRadius, 0.5f), Mathf.Lerp(topRadius, bottomRadius, 0.5f), 0f),
                ( 0f,            topRadius,    topRadius,    0f)
            };
            return BuildLoftedEllipticalMesh("LoftedTube", rings, segs, capBottom: true, capTop: true);
        }

        private static Mesh BuildStylizedHandMesh()
        {
            (float y, float rx, float rz, float zOff)[] rings =
            {
                (-0.088f, 0.018f, 0.008f, 0.002f), // fingertips
                (-0.045f, 0.028f, 0.013f, 0.001f), // palm
                ( 0.000f, 0.022f, 0.015f, 0.000f)  // wrist
            };
            return BuildLoftedEllipticalMesh("StylizedHand", rings, 14, capBottom: true, capTop: true);
        }

        private static Mesh BuildSlimFlatWedge(float width, float height, float depth)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            float hd = depth * 0.5f;
            Mesh m = new Mesh { name = "SlimWedge" };
            Vector3[] v =
            {
                new Vector3(-hw * 0.45f, -hh,  hd), new Vector3( hw * 0.45f, -hh,  hd),
                new Vector3( hw,          hh,  hd), new Vector3(-hw,          hh,  hd),
                new Vector3(-hw * 0.45f, -hh, -hd), new Vector3( hw * 0.45f, -hh, -hd),
                new Vector3( hw,          hh, -hd), new Vector3(-hw,          hh, -hd)
            };
            int[] t =
            {
                0,2,1, 0,3,2, // front
                5,7,4, 5,6,7, // back
                4,3,0, 4,7,3, // left
                1,6,5, 1,2,6, // right
                3,6,2, 3,7,6, // top
                4,1,5, 4,0,1  // bottom
            };
            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildLoftedEllipticalMesh(string meshName, (float y, float rx, float rz, float zOff)[] rings, int segs, bool capBottom, bool capTop)
        {
            int rowCount = rings.Length;
            int sideVerts = rowCount * (segs + 1);
            int totalVerts = sideVerts + (capBottom ? 1 : 0) + (capTop ? 1 : 0);
            Vector3[] verts = new Vector3[totalVerts];
            Vector2[] uvs   = new Vector2[totalVerts];

            for (int r = 0; r < rowCount; r++)
            {
                float v = (float)r / Mathf.Max(1, rowCount - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(
                        Mathf.Sin(ang) * rings[r].rx,
                        rings[r].y,
                        Mathf.Cos(ang) * rings[r].rz + rings[r].zOff);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            int botCenterIdx = -1;
            int topCenterIdx = -1;
            int nextV = sideVerts;
            if (capBottom)
            {
                botCenterIdx = nextV++;
                verts[botCenterIdx] = new Vector3(0f, rings[0].y, rings[0].zOff);
                uvs[botCenterIdx] = new Vector2(0.5f, 0f);
            }
            if (capTop)
            {
                topCenterIdx = nextV++;
                verts[topCenterIdx] = new Vector3(0f, rings[rowCount - 1].y, rings[rowCount - 1].zOff);
                uvs[topCenterIdx] = new Vector2(0.5f, 1f);
            }

            int triCount = (rowCount - 1) * segs * 6 + (capBottom ? segs * 3 : 0) + (capTop ? segs * 3 : 0);
            int[] tris = new int[triCount];
            int ti = 0;

            for (int r = 0; r < rowCount - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + (segs + 1);
                    int d = c + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                }
            }

            if (capBottom)
            {
                for (int s = 0; s < segs; s++)
                {
                    tris[ti++] = botCenterIdx; tris[ti++] = s + 1; tris[ti++] = s;
                }
            }
            if (capTop)
            {
                int topRow = (rowCount - 1) * (segs + 1);
                for (int s = 0; s < segs; s++)
                {
                    tris[ti++] = topCenterIdx; tris[ti++] = topRow + s; tris[ti++] = topRow + s + 1;
                }
            }

            Mesh m = new Mesh { name = meshName };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // =========================================================================
        // 512x512 PROCEDURAL EDITORIAL FACE & HAIR TEXTURES (supervisor.png!)
        // =========================================================================

        private static Texture2D CreateFerrettiFaceTexture(bool eyesClosed, bool mouthOpen)
        {
            const int W = 512;
            const int H = 512;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;

            Color skinBase   = new Color(0.845f, 0.695f, 0.585f, 1f);
            Color skinWarm   = new Color(0.790f, 0.615f, 0.510f, 1f);
            Color skinLight  = new Color(0.890f, 0.755f, 0.645f, 1f);
            Color cheekBlush = new Color(0.835f, 0.595f, 0.525f, 1f);
            Color browCol    = new Color(0.18f,  0.12f,  0.09f,  1f);
            Color lashCol    = new Color(0.12f,  0.09f,  0.08f,  1f);
            Color scleraCol  = new Color(0.95f,  0.93f,  0.90f,  1f);
            Color irisOuter  = new Color(0.24f,  0.19f,  0.11f,  1f);
            Color irisInner  = new Color(0.42f,  0.34f,  0.18f,  1f);
            Color pupilCol   = new Color(0.06f,  0.05f,  0.05f,  1f);
            Color lipCol     = new Color(0.67f,  0.40f,  0.39f,  1f);
            Color lipDark    = new Color(0.46f,  0.24f,  0.25f,  1f);
            Color mouthInt   = new Color(0.24f,  0.11f,  0.12f,  1f);

            Color[] px = new Color[W * H];

            // Note on SculptedHeadMesh UVs:
            // u = 0.50 is dead-center (+Z); +/-0.075 is ~+/-27 deg (eye center); +/-0.14 is cheek/temple
            // v = InverseLerp(-0.096, 0.110, y) -> chin=0.05, mouth=0.22, noseTip=0.39, eyes=0.535, brows=0.64, forehead=0.75
            for (int y = 0; y < H; y++)
            {
                float v = (float)y / (H - 1);
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1);
                    float du = u - 0.5f;
                    float adu = Mathf.Abs(du);

                    // 1. Subtle editorial skin tone modeling (soft temple/jaw shading + warm cheek blush + gentle nose highlight)
                    Color c = skinBase;
                    float sideShade = Mathf.SmoothStep(0.11f, 0.24f, adu);
                    c = Color.Lerp(c, skinWarm, sideShade * 0.42f);

                    float chinShade = Mathf.SmoothStep(0.16f, 0.02f, v);
                    c = Color.Lerp(c, skinWarm, chinShade * 0.35f);

                    // Soft flush cheek blush (completely painted, ZERO bulging spheres!)
                    float cheekDist = Mathf.Sqrt(Mathf.Pow((adu - 0.088f) / 0.044f, 2f) + Mathf.Pow((v - 0.405f) / 0.065f, 2f));
                    if (cheekDist < 1f) c = Color.Lerp(c, cheekBlush, (1f - cheekDist * cheekDist) * 0.34f);

                    // Delicate nose bridge highlight & subtle underside shadow
                    float noseBridge = Mathf.Exp(-Mathf.Pow(adu / 0.014f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.47f) / 0.075f, 2f));
                    c = Color.Lerp(c, skinLight, noseBridge * 0.35f);
                    float noseUnder = Mathf.Exp(-Mathf.Pow(adu / 0.022f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.355f) / 0.018f, 2f));
                    c = Color.Lerp(c, skinWarm, noseUnder * 0.55f);

                    // Subtle nasolabial softness & under-eye warmth
                    float underEye = Mathf.Exp(-Mathf.Pow((adu - 0.064f) / 0.028f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.485f) / 0.016f, 2f));
                    c = Color.Lerp(c, skinWarm, underEye * 0.28f);

                    // 2. Neatly arched dark espresso eyebrows (exact supervisor.png arch!)
                    float browArchY = 0.635f + 0.018f * Mathf.Sin(Mathf.Clamp01((adu - 0.025f) / 0.078f) * Mathf.PI);
                    if (adu >= 0.024f && adu <= 0.106f)
                    {
                        float browThick = Mathf.Lerp(0.011f, 0.0055f, Mathf.InverseLerp(0.024f, 0.106f, adu));
                        float bd = Mathf.Abs(v - browArchY) / browThick;
                        if (bd < 1f)
                        {
                            float alpha = Mathf.SmoothStep(1f, 0.2f, bd) * 0.88f;
                            c = Color.Lerp(c, browCol, alpha);
                        }
                    }

                    // 3. Expressive almond hazel-brown eyes (centered at adu = 0.063, v = 0.538)
                    float ex = (adu - 0.063f) / 0.032f; // -1..+1 horizontally across eye
                    float ey = (v - 0.538f) / 0.022f;   // -1..+1 vertically across eye
                    if (Mathf.Abs(ex) < 1.15f && Mathf.Abs(ey) < 1.35f)
                    {
                        if (eyesClosed)
                        {
                            // Graceful curved closed lash line during blink
                            float lidCurve = -0.18f * (1f - ex * ex);
                            float ld = Mathf.Abs(ey - lidCurve);
                            if (Mathf.Abs(ex) <= 1.0f && ld < 0.24f)
                            {
                                c = Color.Lerp(c, lashCol, Mathf.SmoothStep(0.24f, 0.04f, ld) * 0.90f);
                            }
                        }
                        else
                        {
                            float almondH = Mathf.Sqrt(Mathf.Max(0f, 1f - ex * ex));
                            if (Mathf.Abs(ey) < almondH)
                            {
                                // Inside almond eye opening: warm sclera + hazel iris + pupil + glint
                                float irDist = Mathf.Sqrt(Mathf.Pow((adu - 0.062f) / 0.0145f, 2f) + Mathf.Pow((v - 0.538f) / 0.0205f, 2f));
                                Color eyeCol = scleraCol;
                                if (irDist < 1f)
                                {
                                    eyeCol = Color.Lerp(irisInner, irisOuter, Mathf.SmoothStep(0.35f, 1.0f, irDist));
                                    if (irDist < 0.46f) eyeCol = pupilCol;
                                    // Crisp upper-right catchlight glint
                                    float glintD = Mathf.Sqrt(Mathf.Pow((adu - 0.058f) / 0.0042f, 2f) + Mathf.Pow((v - 0.546f) / 0.0058f, 2f));
                                    if (glintD < 1f) eyeCol = Color.Lerp(eyeCol, Color.white, 1f - glintD);
                                }
                                // Soft upper eyelid shadow on sclera
                                float topShadow = Mathf.SmoothStep(0.45f, 1.0f, ey / Mathf.Max(0.1f, almondH));
                                eyeCol = Color.Lerp(eyeCol, skinWarm * 0.72f, topShadow * 0.35f);
                                c = eyeCol;
                            }
                            // Crisp upper dark lash line
                            float upperLashDist = Mathf.Abs(ey - almondH);
                            if (Mathf.Abs(ex) <= 1.04f && upperLashDist < 0.24f && ey >= -0.05f)
                            {
                                c = Color.Lerp(c, lashCol, Mathf.SmoothStep(0.24f, 0.03f, upperLashDist) * 0.92f);
                            }
                        }
                    }

                    // 4. Composed natural rose-berry smile (painted flush — ZERO sausage lips!)
                    if (adu < 0.068f && v > 0.17f && v < 0.29f)
                    {
                        float mx = adu / 0.056f;
                        float smileCurve = 0.228f + 0.007f * mx * mx; // gentle warm upturn at corners
                        if (mx <= 1.0f)
                        {
                            float lipWidthY = (1f - mx * mx);
                            float upperEdge = smileCurve + 0.014f * lipWidthY * (1f - 0.22f * Mathf.Exp(-Mathf.Pow(mx / 0.25f, 2f)));
                            float lowerEdge = smileCurve - (mouthOpen ? 0.024f : 0.016f) * lipWidthY;

                            if (v <= upperEdge && v >= lowerEdge)
                            {
                                float edgeSoft = Mathf.Min(upperEdge - v, v - lowerEdge) / 0.004f;
                                Color lCol = Color.Lerp(lipCol, lipDark, Mathf.Clamp01((v - smileCurve) * 40f + 0.5f) * 0.22f);
                                c = Color.Lerp(c, lCol, Mathf.Clamp01(edgeSoft));

                                // Mouth center line or subtle open-mouth talk oval
                                if (mouthOpen)
                                {
                                    float openDist = Mathf.Sqrt(Mathf.Pow(mx / 0.62f, 2f) + Mathf.Pow((v - (smileCurve - 0.004f)) / 0.0095f, 2f));
                                    if (openDist < 1f) c = Color.Lerp(c, mouthInt, Mathf.SmoothStep(1f, 0.35f, openDist));
                                }
                                else
                                {
                                    float lineD = Mathf.Abs(v - smileCurve);
                                    if (lineD < 0.0032f) c = Color.Lerp(c, lipDark, (1f - lineD / 0.0032f) * 0.65f);
                                }
                            }
                        }
                    }

                    px[y * W + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateChestnutHairTexture()
        {
            const int W = 256;
            const int H = 256;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Repeat;

            Color darkEsp = new Color(0.155f, 0.100f, 0.070f, 1f);
            Color midChes = new Color(0.235f, 0.155f, 0.105f, 1f);
            Color warmLit = new Color(0.310f, 0.205f, 0.140f, 1f);

            Color[] px = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = (float)y / (H - 1);
                // Soft natural sheen band across upper mid-lengths (like real brushed hair in supervisor.png!)
                float sheen = Mathf.Exp(-Mathf.Pow((v - 0.68f) / 0.15f, 2f));
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1);
                    float strand = Mathf.Sin(u * 110f + Mathf.Sin(v * 8f) * 1.4f) * 0.5f + 0.5f;
                    float fine   = Mathf.Sin(u * 290f + v * 12f) * 0.5f + 0.5f;
                    float blend  = strand * 0.65f + fine * 0.35f;

                    Color c = Color.Lerp(darkEsp, midChes, blend);
                    c = Color.Lerp(c, warmLit, sheen * blend * 0.55f);
                    // Slightly deeper richness near ends
                    c *= Mathf.Lerp(0.84f, 1.0f, Mathf.SmoothStep(0f, 0.35f, v));
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // =========================================================================
        // MATERIAL & PART HELPERS
        // =========================================================================

        private static GameObject CreateMeshPart(Transform parent, string name, Mesh mesh, Vector3 localPos, Quaternion localRot, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        private static GameObject CreatePart(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(Color color, float smoothness, float metallic)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            else if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        private static Material MakeTexturedMat(Texture2D tex, float smoothness)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            return m;
        }

        private static Material MakeGlassMat(Color tint)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.88f);
            return m;
        }
    }
}
