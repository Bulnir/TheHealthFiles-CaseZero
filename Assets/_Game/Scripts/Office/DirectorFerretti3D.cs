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

        private const float FaceBottom = -0.096f;
        private const float FaceTop = 0.110f;
        private const float EyeTextureU = 0.061f;
        private const float EyeTextureV = 0.555f;
        private const float EyeLevel = FaceBottom + (FaceTop - FaceBottom) * EyeTextureV;
        private static readonly Color PortraitSkin = new Color(0.79f, 0.65f, 0.55f, 1f);

        private const float ThighLength = 0.465f;
        private const float CalfLength = 0.4275f;
        private const float StandingHipHeight = ThighLength + CalfLength + 0.050f + 0.005f;
        private OfficeNpcLocomotion locomotion;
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
            PolishMeetingRoom505Visuals();
            BuildDirectorFerrettiModel();
            if (HasLeftMeetingRoom && characterRoot != null) characterRoot.gameObject.SetActive(false);
        }

/// <summary>
                /// Safely builds Room 505 (3D Ferretti, world map, olive tree), Room 504 December pine tree,
        /// and walnut-brass door plaques in Edit Mode so Scene View always shows the latest office.
        /// </summary>
        public static void BuildEditorPreviewInScene()
        {
            CleanupEditorPreviewInScene();

            GameObject tempHost = new GameObject("__TempDirectorPreview");
            tempHost.hideFlags = HideFlags.HideAndDontSave;
            DirectorFerretti3D preview = tempHost.AddComponent<DirectorFerretti3D>();
            preview.SetupAcrossMeetingDoor();
            preview.MeasureConferenceTableAndArrangeChairs();
            PolishMeetingRoom505Visuals();
            preview.BuildDirectorFerrettiModel();
            DestroyImmediate(tempHost);
        }

        /// <summary>Removes Edit-Mode preview objects before Play Mode so runtime DirectorFerretti3D spawns cleanly with zero duplicates.</summary>
        public static void CleanupEditorPreviewInScene()
        {
            string[] previewNames =
            {
                "DirectorElenaFerretti_3D",
                "DirectorExecutiveChair_505",
                "PlayerMeetingChair_505",
                "MeetingRoom505_BriefingProps"
            };
            foreach (string objName in previewNames)
            {
                GameObject existing = GameObject.Find(objName);
                if (existing != null)
                {
                    if (Application.isPlaying) Destroy(existing);
                    else DestroyImmediate(existing);
                }
            }
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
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

        /// <summary>Hides Ferretti immediately when Day 0 is skipped (e.g. Replay or Day 2 Sofia shortcut).</summary>
        public void HideImmediately()
        {
            if (walkOutRoutine != null)
            {
                StopCoroutine(walkOutRoutine);
                walkOutRoutine = null;
            }
            isWalkingOut = false;
            HasLeftMeetingRoom = true;
            if (locomotion != null)
            {
                locomotion.ReleaseDoor();
                locomotion.Travelling = false;
            }
            SetMeetingDoorAngle(0f);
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
                return headPivot.TransformPoint(new Vector3(0f, EyeLevel - 0.025f, 0.075f));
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

        private IEnumerator FadePortraitLightsRoutine(float duration)
        {
            if (characterRoot == null) yield break;
            Light[] lights = characterRoot.GetComponentsInChildren<Light>(true);
            float[] start = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) start[i] = lights[i].intensity;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / duration);
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = start[i] * k;
                yield return null;
            }
            foreach (Light l in lights) if (l != null) l.enabled = false;
        }

        private IEnumerator WalkOutToOwnOfficeRoutine(float initialDelay)
        {
            isWalkingOut = true;
            isTalking = false;
            isPlayerInMeeting = false;
            if (initialDelay > 0f) yield return new WaitForSecondsRealtime(initialDelay);
            if (locomotion == null) yield break;
            StartCoroutine(FadePortraitLightsRoutine(0.6f));
            if (headFaceMaterial != null) headFaceMaterial.mainTexture = faceTexOpen;
            Vector3 seated = characterRoot.position;
            Vector3 standing = new Vector3(tableCenterX, 0f, tableBackZ + 0.44f);
            Vector3 seatedHip = bodyRig.localPosition;
            Quaternion lThigh = leftThighPivot.localRotation, rThigh = rightThighPivot.localRotation;
            Quaternion lKnee = leftKneePivot.localRotation, rKnee = rightKneePivot.localRotation;
            Quaternion lArm = leftArmPivot.localRotation, rArm = rightArmPivot.localRotation;
            Quaternion lElbow = leftForearmPivot.localRotation, rElbow = rightForearmPivot.localRotation;
            float clock = 0f;
            while (clock < 1.3f)
            {
                clock += Time.deltaTime;
                float u = Mathf.Clamp01(clock / 1.3f);
                float rise = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.18f,1f,u));
                characterRoot.position = Vector3.Lerp(seated,standing,rise);
                bodyRig.localPosition = Vector3.Lerp(seatedHip,new Vector3(0f,StandingHipHeight,0f),rise);
                torsoPivot.localRotation = Quaternion.Euler(Mathf.Lerp(3.5f,0f,rise) - Mathf.Sin(u*Mathf.PI)*13f,0f,0f);
                headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation,Quaternion.identity,u);
                leftThighPivot.localRotation = Quaternion.Slerp(lThigh,Quaternion.identity,rise);
                rightThighPivot.localRotation = Quaternion.Slerp(rThigh,Quaternion.identity,rise);
                leftKneePivot.localRotation = Quaternion.Slerp(lKnee,Quaternion.identity,rise);
                rightKneePivot.localRotation = Quaternion.Slerp(rKnee,Quaternion.identity,rise);
                leftArmPivot.localRotation = Quaternion.Slerp(lArm,Quaternion.Euler(0f,0f,-5f),rise);
                rightArmPivot.localRotation = Quaternion.Slerp(rArm,Quaternion.Euler(0f,0f,5f),rise);
                leftForearmPivot.localRotation = Quaternion.Slerp(lElbow,Quaternion.Euler(-10f,0f,0f),rise);
                rightForearmPivot.localRotation = Quaternion.Slerp(rElbow,Quaternion.Euler(-10f,0f,0f),rise);
                yield return null;
            }
            if (tableFolderRoot != null) tableFolderRoot.gameObject.SetActive(false);
            yield return WalkDirectorSegment(new Vector3(-1.45f,0f,tableBackZ+.44f));
            yield return WalkDirectorSegment(new Vector3(-1.65f,0f,7.25f));
            var doorways = OfficeNpcLocomotion.GetDoors();
            var meeting = doorways[2]; meeting.Pivot = MeetingDoorSwingPivot;
            while (!locomotion.ClaimDoor(meeting) || !meeting.IsOpen)
            { OfficeNpcLocomotion.TickDoors(Time.deltaTime); yield return null; }
            yield return WalkDirectorSegment(meeting.Threshold);
            yield return WalkDirectorSegment(meeting.Hall);
            locomotion.ReleaseDoor();
            yield return WalkDirectorSegment(new Vector3(1.2f,0f,4.75f));
            var office = doorways[1];
            yield return WalkDirectorSegment(office.WaitingPoint);
            while (!locomotion.ClaimDoor(office) || !office.IsOpen)
            { OfficeNpcLocomotion.TickDoors(Time.deltaTime); yield return null; }
            yield return WalkDirectorSegment(office.Hall);
            yield return WalkDirectorSegment(office.Threshold);
            yield return WalkDirectorSegment(office.Inside);
            locomotion.ReleaseDoor(); locomotion.Travelling = false;
            HasLeftMeetingRoom = true;
            isWalkingOut = false;
            characterRoot.gameObject.SetActive(false);
            walkOutRoutine = null;
        }

        private float directorStride;
        private float directorWalkBlend;
        private IEnumerator WalkDirectorSegment(Vector3 target)
        {
            locomotion.Travelling = true;
            bool arrived = false;
            while (!arrived)
            {
                float dt = Time.deltaTime;
                OfficeNpcLocomotion.TickDoors(dt);
                arrived = locomotion.MoveTo(target,1.15f,dt);
                directorStride += locomotion.LastDistance / 1.25f * Mathf.PI * 2f;
                directorWalkBlend = Mathf.MoveTowards(directorWalkBlend,Mathf.Clamp01(locomotion.Speed/1.15f),dt*4f);
                float swing = Mathf.Sin(directorStride) * directorWalkBlend;
                leftThighPivot.localRotation = Quaternion.Euler(swing*22f,0f,0f);
                rightThighPivot.localRotation = Quaternion.Euler(-swing*22f,0f,0f);
                leftKneePivot.localRotation = Quaternion.Euler(Mathf.Max(0f,-swing)*30f,0f,0f);
                rightKneePivot.localRotation = Quaternion.Euler(Mathf.Max(0f,swing)*30f,0f,0f);
                leftArmPivot.localRotation = Quaternion.Euler(-swing*13f,0f,-5f);
                rightArmPivot.localRotation = Quaternion.Euler(swing*13f,0f,5f);
                bodyRig.localPosition = new Vector3(0f,StandingHipHeight,0f);
                float bottom = float.PositiveInfinity;
                for (int leg = 0; leg < 2; leg++)
                {
                    Transform knee = leg == 0 ? leftKneePivot : rightKneePivot;
                    bottom = Mathf.Min(bottom,knee.TransformPoint(new Vector3(0f,-CalfLength-.05f,-.0425f)).y);
                    bottom = Mathf.Min(bottom,knee.TransformPoint(new Vector3(0f,-CalfLength-.05f,.1325f)).y);
                }
                bodyRig.localPosition += new Vector3(0f,characterRoot.position.y-bottom,0f);
                yield return null;
            }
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
            Transform existingPivot = null;
            for (Transform ancestor = extParent; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.name == "AcrossDoorSwingPivot") existingPivot = ancestor;
            }
            if (existingPivot == null && extParent != null) existingPivot = extParent.Find("AcrossDoorSwingPivot");
            if (existingPivot != null)
            {
                MeetingDoorSwingPivot = existingPivot;
                var descendants = existingPivot.GetComponentsInChildren<Transform>(true);
                for (int i = descendants.Length - 1; i >= 0; i--)
                {
                    Transform duplicate = descendants[i];
                    if (duplicate == null || duplicate == existingPivot || duplicate.name != "AcrossDoorSwingPivot") continue;
                    if (duplicate.GetComponents<Component>().Length != 1) continue;
                    while (duplicate.childCount > 0) duplicate.GetChild(0).SetParent(existingPivot,true);
                    SafeDestroy(duplicate.gameObject);
                }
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
                if (dc != null) SafeDestroy(dc);
                if (glassMat != null) doorGlass.GetComponent<Renderer>().sharedMaterial = glassMat;

                GameObject transomGlass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                transomGlass.name = "AcrossDoor_TransomGlass";
                transomGlass.transform.SetParent(extParent, false);
                transomGlass.transform.position = new Vector3(-1.65f, 2.50f, 6.48f);
                transomGlass.transform.localScale = new Vector3(1.12f, 0.46f, 0.024f);
                Collider tc = transomGlass.GetComponent<Collider>();
                if (tc != null) SafeDestroy(tc);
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

            // Same table-facing layout used by the background meetings, applied from the very first frame.
            OfficeNpcActivityCoordinator.ApplyMeetingChairLayout();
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
            if (GameObject.Find("PlayerMeetingChair_505") == null)
                BuildExecutiveChair(extParent, new Vector3(tableCenterX,0f,tableFrontZ-0.52f), seatY, matLeather, matWalnut, matChrome, "PlayerMeetingChair_505", 0f);

            GameObject root = new GameObject("DirectorElenaFerretti_3D");
            if (extParent != null) root.transform.SetParent(extParent, false);
            root.transform.position = new Vector3(tableCenterX, 0f, tableBackZ + 0.34f);
            root.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // Local +Z faces player across table
            characterRoot = root.transform;
            if (Application.isPlaying)
            {
                locomotion = root.AddComponent<OfficeNpcLocomotion>();
                locomotion.Priority = 0;
            }

            // Matte editorial PBR materials(original tailored charcoal blazer + warm ivory blouse)
            Material matBlazer     = MakeMat(new Color(0.145f, 0.152f, 0.174f), 0.08f, 0.00f);
            Material matLapel      = MakeMat(new Color(0.125f, 0.132f, 0.153f), 0.09f, 0.00f);
            Material matBlouse     = MakeMat(new Color(0.83f, 0.81f, 0.76f), 0.06f, 0.00f);
            if (matBlouse.HasProperty("_Cull")) matBlouse.SetFloat("_Cull", 0f);
            Material matTrousers   = MakeMat(new Color(0.14f, 0.15f, 0.17f), 0.08f, 0.00f);
            Material matSkin       = MakeMat(PortraitSkin, 0.09f, 0.00f);
            Material matTitanium   = MakeMat(new Color(0.53f, 0.52f, 0.48f), 0.36f, 0.65f);
            Material matLens       = MakeGlassMat(new Color(0.90f, 0.95f, 0.99f, 0.10f));
            Material matGold       = MakeMat(new Color(0.78f, 0.62f, 0.26f), 0.65f, 0.75f);
            Material matBurgundy   = MakeMat(new Color(0.49f, 0.15f, 0.16f), 0.16f, 0.02f);

            // Procedural painted 512x512 face textures (open, blink, subtle talk) + brushed chestnut hair texture
            faceTexOpen  = CreateFerrettiFaceTexture(eyesClosed: false, mouthOpen: false);
            faceTexBlink = CreateFerrettiFaceTexture(eyesClosed: true,  mouthOpen: false);
            faceTexTalk  = CreateFerrettiFaceTexture(eyesClosed: false, mouthOpen: true);
            headFaceMaterial = MakeTexturedMat(faceTexOpen, smoothness: 0.09f);

            Texture2D hairTex = CreateChestnutHairTexture();
            Material matHair = MakeTexturedMat(hairTex, smoothness: 0.10f);
            if (matHair.HasProperty("_Cull")) matHair.SetFloat("_Cull", 0f);

            // Body Rig root (moves smoothly up from seated hip height to standing hip height when leaving!)
            GameObject rigGo = new GameObject("BodyRig");
            rigGo.transform.SetParent(characterRoot, false);
            rigGo.transform.localPosition = new Vector3(0f, seatY + 0.08f, 0.02f);
            bodyRig = rigGo.transform;

            // === 1. ARTICULATED LEGS (SEATED -> STANDING/WALKING) ===
            Mesh thighMesh = BuildLoftedTubeMesh(ThighLength, 0.068f, 0.052f, 16);
            Mesh calfMesh  = BuildLoftedTubeMesh(CalfLength, 0.050f, 0.036f, 16);

            leftThighPivot= CreateLegLimb(bodyRig, "LeftLeg",  -0.085f, thighMesh, calfMesh, matTrousers, matLeather, out leftKneePivot);
            rightThighPivot = CreateLegLimb(bodyRig, "RightLeg",  0.085f, thighMesh, calfMesh, matTrousers, matLeather, out rightKneePivot);

            // Derive the thigh bend from seat height while keeping the lower legs vertical.
            float seatedBend = Mathf.Acos(Mathf.Clamp01((bodyRig.localPosition.y - CalfLength - 0.05f) / ThighLength)) * Mathf.Rad2Deg;
            leftThighPivot.localRotation  = Quaternion.Euler(-seatedBend,  4f, 0f);
            rightThighPivot.localRotation = Quaternion.Euler(-seatedBend, -4f, 0f);
            leftKneePivot.localRotation   = Quaternion.Euler(seatedBend, 0f, 0f);
            rightKneePivot.localRotation  = Quaternion.Euler(seatedBend, 0f, 0f);

            // === 2. TAILORED LOFTED BLAZER TORSO (ZERO BALLOON SPHERES!) ===
            GameObject torsoGo = new GameObject("TorsoPivot");
            torsoGo.transform.SetParent(bodyRig, false);
            torsoBaseLocalPos = new Vector3(0f, 0.02f, 0f);
            torsoGo.transform.localPosition = torsoBaseLocalPos;
            torsoGo.transform.localRotation = Quaternion.Euler(3.5f, 0f, 0f);
            torsoPivot = torsoGo.transform;

            // Tailored charcoal blazer with a matte ivory shirt and open pointed collar.
            Mesh blazerMesh = BuildTailoredBlazerTorsoMesh();
            CreateMeshPart(torsoPivot, "TailoredBlazer", blazerMesh, Vector3.zero, Quaternion.identity, matBlazer);

            Mesh blouseMesh = BuildOriginalCleanBlouseVMesh();
            CreateMeshPart(torsoPivot, "IvoryBlouseFront", blouseMesh, Vector3.zero, Quaternion.identity, matBlouse);

            // Notched charcoal lapels and the open ivory shirt collar from supervisor.png.
            CreateMeshPart(torsoPivot, "LapelL", BuildPortraitBlazerLapelMesh(-1f), Vector3.zero, Quaternion.identity, matLapel);
            CreateMeshPart(torsoPivot, "LapelR", BuildPortraitBlazerLapelMesh(1f), Vector3.zero, Quaternion.identity, matLapel);
            Mesh collarBand = BuildLoftedEllipticalMesh("ShirtCollarBand", new[]
            {
                (0.447f, 0.050f, 0.047f, 0.006f),
                (0.478f, 0.046f, 0.043f, 0.006f)
            }, 24, capBottom: false, capTop: false);
            CreateMeshPart(torsoPivot, "ShirtCollarBand", collarBand, Vector3.zero, Quaternion.identity, matBlouse);
            CreateMeshPart(torsoPivot, "ShirtCollarL", BuildPortraitShirtCollarMesh(-1f), Vector3.zero, Quaternion.identity, matBlouse);
            CreateMeshPart(torsoPivot, "ShirtCollarR", BuildPortraitShirtCollarMesh(1f), Vector3.zero, Quaternion.identity, matBlouse);
            Material matButton = MakeMat(new Color(0.63f, 0.60f, 0.53f), 0.18f, 0f);
            CreatePart(torsoPivot, PrimitiveType.Sphere, "ShirtButtonLower", new Vector3(0f, 0.292f, 0.134f), new Vector3(0.006f, 0.006f, 0.002f), Quaternion.identity, matButton);
            CreatePart(torsoPivot, PrimitiveType.Sphere, "ShirtButtonMiddle", new Vector3(0f, 0.361f, 0.124f), new Vector3(0.006f, 0.006f, 0.002f), Quaternion.identity, matButton);
            CreatePart(torsoPivot, PrimitiveType.Sphere, "ShirtButtonUpper", new Vector3(0f, 0.428f, 0.095f), new Vector3(0.006f, 0.006f, 0.002f), Quaternion.identity, matButton);

            CreatePart(torsoPivot, PrimitiveType.Cylinder, "MdhaPinRim",  new Vector3(0.068f, 0.368f, 0.128f), new Vector3(0.014f, 0.003f, 0.014f), Quaternion.Euler(78f, 0f, 0f), matGold);
            CreatePart(torsoPivot, PrimitiveType.Cylinder, "MdhaPinCore", new Vector3(0.068f, 0.368f, 0.130f), new Vector3(0.008f, 0.003f, 0.008f), Quaternion.Euler(78f, 0f, 0f), matBurgundy);

            // === 3. SLIM TAILORED ARMS & HANDS (ZERO BULKY BICEPS!) ===
            Mesh upperArmMesh = BuildLoftedTubeMesh(0.255f, 0.042f, 0.035f, 16);
            Mesh forearmMesh  = BuildLoftedTubeMesh(0.235f, 0.034f, 0.026f, 16);
            Mesh handMesh     = BuildStylizedHandMesh();

            leftArmPivot  = CreateTailoredArm(torsoPivot, "LeftArm",  -0.160f, upperArmMesh, forearmMesh, handMesh, matBlazer, matBlouse, matSkin, out leftForearmPivot);
            rightArmPivot = CreateTailoredArm(torsoPivot, "RightArm",  0.160f, upperArmMesh, forearmMesh, handMesh, matBlazer, matBlouse, matSkin, out rightForearmPivot);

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

            // Delicate sculpted 3D nose (gives real facial depth & natural lighting instead of a flat oval!)
            Mesh noseMesh = BuildSculptedNoseMesh();
            CreateMeshPart(headPivot, "SculptedNose", noseMesh, new Vector3(0f, -0.008f, 0.080f), Quaternion.identity, matSkin);

            // Subtle natural ears softly tucked behind the bob
            CreatePart(headPivot, PrimitiveType.Sphere, "EarL", new Vector3(-0.077f, 0.002f, -0.006f), new Vector3(0.018f, 0.042f, 0.024f), Quaternion.Euler(0f, -12f, 8f), matSkin);
            CreatePart(headPivot, PrimitiveType.Sphere, "EarR", new Vector3( 0.077f, 0.002f, -0.006f), new Vector3(0.018f, 0.042f, 0.024f), Quaternion.Euler(0f,  12f, -8f), matSkin);

            // Ultra-slim brushed titanium wire glasses (clean wire frame only, no cloudy lens glare)
            BuildSlimTitaniumGlasses(headPivot, matTitanium, matLens);

            // Single-piece smooth shoulder-length women's bob (covers crown cleanly above head y=0.110, natural hairline, smooth sides!)
            Mesh bobHairMesh = BuildSleekBobHairMesh();
            CreateMeshPart(headPivot, "SleekChestnutBob", bobHairMesh, Vector3.zero, Quaternion.identity, matHair);
            CreateMeshPart(headPivot, "PortraitSideSweep", BuildSweptSideFringeMesh(), Vector3.zero, Quaternion.identity, matHair);

            // === 5. CONFERENCE TABLE PROPS & SOFT BALANCED STUDIO LIGHTING ===
            BuildConferenceTableProps(extParent, matGold, matBurgundy);

            // Soft, balanced natural lighting (no blown-out white forehead hotspot!)
            AddStudioLight(characterRoot, "FerrettiKeyLight",  new Vector3(-0.55f, 1.56f, 1.45f), new Color(1.00f, 0.96f, 0.91f), 0.40f, 4.2f);
            AddStudioLight(characterRoot, "FerrettiFillLight", new Vector3( 0.65f, 1.38f, 1.38f), new Color(0.96f, 0.96f, 0.99f), 0.34f, 4.0f);
            AddStudioLight(characterRoot, "FerrettiRimLight",  new Vector3( 0.05f, 1.80f, -0.52f), new Color(1.00f, 0.94f, 0.84f), 0.32f, 3.2f);
        }

        private static void AddStudioLight(Transform parent, string name, Vector3 localPos, Color col, float intensity, float range)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = col;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
        }

        private static Transform CreateLegLimb(Transform parent, string name, float xOffset, Mesh thighMesh, Mesh calfMesh, Material matTrousers, Material matShoe, out Transform kneePivotOut)
        {
            GameObject hipGo = new GameObject($"{name}_HipPivot");
            hipGo.transform.SetParent(parent, false);
            hipGo.transform.localPosition = new Vector3(xOffset, 0f, 0f);
            CreateMeshPart(hipGo.transform, $"{name}_Thigh", thighMesh, Vector3.zero, Quaternion.identity, matTrousers);

            GameObject kneeGo = new GameObject($"{name}_KneePivot");
            kneeGo.transform.SetParent(hipGo.transform, false);
            kneeGo.transform.localPosition = new Vector3(0f, -ThighLength, 0f);
            CreateMeshPart(kneeGo.transform, $"{name}_Calf", calfMesh, Vector3.zero, Quaternion.identity, matTrousers);

            CreatePart(kneeGo.transform, PrimitiveType.Cube, $"{name}_Shoe", new Vector3(0f, -CalfLength - 0.0225f, 0.045f), new Vector3(0.075f, 0.055f, 0.175f), Quaternion.identity, matShoe);
            kneePivotOut = kneeGo.transform;
            return hipGo.transform;
        }

        private static Transform CreateTailoredArm(Transform torso, string name, float xOffset, Mesh upperMesh, Mesh foreMesh, Mesh handMesh, Material matBlazer, Material matBlouse, Material matSkin, out Transform forePivotOut)
        {
            GameObject shGo = new GameObject($"{name}_ShoulderPivot");
            shGo.transform.SetParent(torso, false);
            shGo.transform.localPosition = new Vector3(xOffset, 0.362f, 0.002f);

            // Natural sloped shoulder cap flush with tailored blazer (ZERO puffy shoulder-pad spheres!)
            CreatePart(shGo.transform, PrimitiveType.Sphere, $"{name}_Cap", new Vector3(0f, -0.004f, 0f), new Vector3(0.072f, 0.056f, 0.076f), Quaternion.identity, matBlazer);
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
            gRoot.localPosition = new Vector3(0f, EyeLevel, 0.090f);
            float eyeX = Mathf.Sin(EyeTextureU * Mathf.PI * 2f) * 0.074f;
            Mesh rim = BuildPortraitGlassesRimMesh();
            foreach (float sign in new[] { -1f, 1f })
            {
                CreateMeshPart(gRoot, $"RoundedRim_{sign}", rim, new Vector3(sign * eyeX, 0f, 0f), Quaternion.Euler(0f, sign * 7f, 0f), matMetal);
                CreatePart(gRoot, PrimitiveType.Cube, $"Temple_{sign}", new Vector3(sign * 0.059f, 0.003f, -0.047f), new Vector3(0.0012f, 0.0013f, 0.102f), Quaternion.Euler(0f, sign * 12f, 0f), matMetal);
            }
            CreatePart(gRoot, PrimitiveType.Cube, "NoseBridgeBar", new Vector3(0f, 0.005f, 0.003f), new Vector3(eyeX * 2f - 0.040f, 0.0011f, 0.0011f), Quaternion.identity, matMetal);
        }

        private static Mesh BuildPortraitGlassesRimMesh()
        {
            const int segments = 48;
            const int tubeSegments = 6;
            const float radius = 0.00065f;
            Vector3[] verts = new Vector3[segments * tubeSegments];
            Vector3[] normals = new Vector3[verts.Length];
            int[] tris = new int[segments * tubeSegments * 6];
            for (int s = 0; s < segments; s++)
            {
                float angle = s * Mathf.PI * 2f / segments;
                float cs = Mathf.Cos(angle);
                float sn = Mathf.Sin(angle);
                Vector3 center = new Vector3(Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.55f) * 0.0215f,
                    Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.65f) * 0.0135f, 0f);
                Vector3 radial = new Vector3(center.x / (0.0215f * 0.0215f), center.y / (0.0135f * 0.0135f), 0f).normalized;
                for (int t = 0; t < tubeSegments; t++)
                {
                    float a = t * Mathf.PI * 2f / tubeSegments;
                    Vector3 n = radial * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a);
                    int i = s * tubeSegments + t;
                    verts[i] = center + n * radius;
                    normals[i] = n;
                }
            }
            int ti = 0;
            for (int s = 0; s < segments; s++)
            {
                for (int t = 0; t < tubeSegments; t++)
                {
                    int a = s * tubeSegments + t;
                    int b = ((s + 1) % segments) * tubeSegments + t;
                    int c = s * tubeSegments + (t + 1) % tubeSegments;
                    int d = ((s + 1) % segments) * tubeSegments + (t + 1) % tubeSegments;
                    bool outward = Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), normals[a]) > 0f;
                    tris[ti++] = a; tris[ti++] = outward ? b : c; tris[ti++] = outward ? c : b;
                    tris[ti++] = b; tris[ti++] = outward ? d : c; tris[ti++] = outward ? c : d;
                }
            }
            Mesh mesh = new Mesh { name = "PortraitRoundedGlassesRim" };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildExecutiveChair(Transform parent, Vector3 worldPos, float seatY, Material matLeather, Material matWalnut, Material matChrome, string chairName = "DirectorExecutiveChair_505", float facingYaw = 180f)
        {
            GameObject chair = new GameObject(chairName);
            if (parent != null) chair.transform.SetParent(parent, false);
            chair.transform.position = worldPos;
            chair.transform.rotation = Quaternion.Euler(0f, facingYaw, 0f);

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

        private static Mesh BuildOriginalCleanBlouseVMesh()
        {
            // Smooth V-neck ivory blouse rising cleanly to collarbone/neck base (zero horizontal dark bar!)
            Mesh m = new Mesh { name = "BlouseVInsetMesh" };
            Vector3[] verts =
            {
                new Vector3( 0.000f, 0.210f, 0.122f),
                new Vector3(-0.040f, 0.305f, 0.129f),
                new Vector3( 0.000f, 0.305f, 0.132f),
                new Vector3( 0.040f, 0.305f, 0.129f),
                new Vector3(-0.050f, 0.385f, 0.111f),
                new Vector3( 0.000f, 0.385f, 0.115f),
                new Vector3( 0.050f, 0.385f, 0.111f),
                new Vector3(-0.046f, 0.456f, 0.068f),
                new Vector3( 0.000f, 0.476f, 0.057f),
                new Vector3( 0.046f, 0.456f, 0.068f)
            };
            int[] tris =
            {
                0, 2, 1,   0, 3, 2,
                1, 2, 5,   1, 5, 4,
                2, 3, 6,   2, 6, 5,
                4, 5, 8,   4, 8, 7,
                5, 6, 9,   5, 9, 8
            };
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildPortraitShirtCollarMesh(float sign)
        {
            Vector3[] verts =
            {
                new Vector3(sign * 0.014f, 0.478f, 0.062f),
                new Vector3(sign * 0.048f, 0.484f, 0.046f),
                new Vector3(sign * 0.067f, 0.444f, 0.087f),
                new Vector3(sign * 0.033f, 0.404f, 0.115f),
                new Vector3(sign * 0.026f, 0.453f, 0.081f)
            };
            int[] tris = { 0, 1, 4, 1, 2, 4, 2, 3, 4 };
            for (int i = 0; i < tris.Length; i += 3)
            {
                if (Vector3.Cross(verts[tris[i + 1]] - verts[tris[i]], verts[tris[i + 2]] - verts[tris[i]]).z < 0f)
                { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
            }
            Mesh mesh = new Mesh { name = "PortraitShirtCollar" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildPortraitBlazerLapelMesh(float sign)
        {
            Vector3[] verts =
            {
                new Vector3(sign * 0.053f, 0.457f, 0.077f),
                new Vector3(sign * 0.105f, 0.419f, 0.103f),
                new Vector3(sign * 0.083f, 0.401f, 0.113f),
                new Vector3(sign * 0.105f, 0.385f, 0.121f),
                new Vector3(sign * 0.049f, 0.243f, 0.122f),
                new Vector3(sign * 0.036f, 0.322f, 0.137f),
                new Vector3(sign * 0.055f, 0.386f, 0.125f)
            };
            int[] tris = { 0, 1, 2, 0, 2, 6, 6, 2, 3, 6, 3, 5, 5, 3, 4 };
            for (int i = 0; i < tris.Length; i += 3)
            {
                if (Vector3.Cross(verts[tris[i + 1]] - verts[tris[i]], verts[tris[i + 2]] - verts[tris[i]]).z < 0f)
                { int tmp = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = tmp; }
            }
            Mesh mesh = new Mesh { name = "PortraitNotchedBlazerLapel" };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh BuildOpenBlackJacketShellMesh()
        {
            // Clean open-front black tailored jacket shell wrapping +0.009m outside the white round-neck blouse,
            // leaving a crisp vertical open front (+/- 24 deg) so the white blouse shows cleanly from collarbone to waist!
            const int segs = 32;
            (float y, float rx, float rz, float zOff)[] rings =
            {
                (-0.04f, 0.159f, 0.113f,  0.000f),
                ( 0.04f, 0.145f, 0.104f,  0.000f),
                ( 0.13f, 0.137f, 0.099f,  0.002f),
                ( 0.23f, 0.157f, 0.115f,  0.008f),
                ( 0.31f, 0.171f, 0.121f,  0.010f),
                ( 0.38f, 0.188f, 0.107f,  0.004f),
                ( 0.422f,0.134f, 0.087f,  0.002f)
            };

            int rowCount = rings.Length;
            Vector3[] verts = new Vector3[rowCount * (segs + 1)];
            Vector2[] uvs   = new Vector2[rowCount * (segs + 1)];

            // Angle 0 = BACK (-Z), +/-PI = FRONT (+Z); leave +/-0.44 rad (~25 deg) open at the front center!
            float maxSpan = Mathf.PI - 0.44f;
            for (int r = 0; r < rowCount; r++)
            {
                float v = (float)r / (rowCount - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    float angFromBack = Mathf.Lerp(-maxSpan, maxSpan, u);
                    float px = Mathf.Sin(angFromBack) * rings[r].rx;
                    float pz = -Mathf.Cos(angFromBack) * rings[r].rz + rings[r].zOff;
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(px, rings[r].y, pz);
                    uvs[idx]   = new Vector2(u, v);
                }
            }

            int[] tris = new int[(rowCount - 1) * segs * 12];
            int ti = 0;
            for (int r = 0; r < rowCount - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + (segs + 1);
                    int d = c + 1;
                    // Outer + inner faces so open jacket edge looks clean and solid
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                    tris[ti++] = a; tris[ti++] = c; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = c; tris[ti++] = d;
                }
            }

            Mesh m = new Mesh { name = "OpenBlackJacketShell" };
            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildBlouseVInsetMesh()
        {
            // Clean modern round-neck (crew-neck) ivory knit front smoothly proud of the tailored blazer (zero pointy collar!)
            const int cols = 10;
            const int rows = 7;
            Vector3[] verts = new Vector3[(rows + 1) * (cols + 1)];
            Vector2[] uvs   = new Vector2[(rows + 1) * (cols + 1)];

            // Blazer front Z profile at each Y (plus +0.006m clearance so it never z-fights)
            for (int r = 0; r <= rows; r++)
            {
                float rv = (float)r / rows; // 0 = bottom (y=0.19), 1 = round crew neckline (y=0.415)
                float baseY = Mathf.Lerp(0.185f, 0.422f, rv);
                float halfW = Mathf.Lerp(0.040f, 0.064f, Mathf.Sin(rv * Mathf.PI * 0.65f));
                float frontZ;
                if (baseY <= 0.31f) frontZ = Mathf.Lerp(0.114f, 0.128f, Mathf.InverseLerp(0.185f, 0.31f, baseY));
                else                frontZ = Mathf.Lerp(0.128f, 0.088f, Mathf.InverseLerp(0.31f, 0.422f, baseY));

                for (int c = 0; c <= cols; c++)
                {
                    float cu = (float)c / cols; // 0..1 left to right
                    float nx = (cu - 0.5f) * 2f; // -1..+1
                    float px = nx * halfW;
                    // Smooth curved crew-neck scoop along the top edge (dip softly in center, rise slightly at sides)
                    float y = baseY - (rv > 0.7f ? (1f - nx * nx) * 0.022f * ((rv - 0.7f) / 0.3f) : 0f);
                    // Curve around chest contour cleanly
                    float pz = frontZ - (nx * nx) * 0.014f;

                    int idx = r * (cols + 1) + c;
                    verts[idx] = new Vector3(px, y, pz);
                    uvs[idx]   = new Vector2(cu, rv);
                }
            }

            int[] tris = new int[rows * cols * 6];
            int ti = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * (cols + 1) + c;
                    int b = a + 1;
                    int c2 = a + (cols + 1);
                    int d = c2 + 1;
                    // Front-facing (+Z) winding so the crew-neck ivory top renders crisply on the chest!
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c2;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c2;
                }
            }

            Mesh m = new Mesh { name = "CrewNeckBlouseMesh" };
            m.vertices = verts;
            m.uv = uvs;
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
                (-0.096f, 0.029f, 0.032f,  0.016f), // broader, softly rounded chin
                (-0.082f, 0.047f, 0.051f,  0.013f),
                (-0.062f, 0.060f, 0.065f,  0.010f),
                (-0.036f, 0.069f, 0.074f,  0.006f),
                (-0.008f, 0.073f, 0.079f,  0.004f),
                ( 0.020f, 0.074f, 0.080f,  0.003f),
                ( 0.048f, 0.073f, 0.080f,  0.000f),
                ( 0.076f, 0.067f, 0.074f, -0.004f),
                ( 0.098f, 0.049f, 0.055f, -0.006f),
                ( 0.110f, 0.016f, 0.020f, -0.006f)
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
                float v = Mathf.InverseLerp(FaceBottom, FaceTop, y);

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

        private static Mesh BuildSculptedNoseMesh()
        {
            // Delicate, natural 3D female nose: slender bridge tapering smoothly into a soft rounded tip & subtle nostrils
            (float y, float rx, float rz, float zOff)[] rings =
            {
                (-0.020f, 0.007f, 0.004f, 0.000f),
                (-0.015f, 0.011f, 0.007f, 0.004f),
                (-0.010f, 0.012f, 0.009f, 0.007f),
                (-0.005f, 0.010f, 0.011f, 0.008f),
                ( 0.002f, 0.007f, 0.008f, 0.005f),
                ( 0.012f, 0.0055f, 0.005f, 0.001f),
                ( 0.021f, 0.004f, 0.003f, -0.001f)
            };
            return BuildLoftedEllipticalMesh("SculptedNose", rings, 24, capBottom: true, capTop: true);
        }

        private static void BuildSmoothVolumetricBobHair(Transform head, Material matHair)
        {
            Transform hRoot = new GameObject("CleanStraightHair").transform;
            hRoot.SetParent(head, false);

            // 1. Flat, sleek, low-profile crown cap (no tall dome!)
            CreatePart(hRoot, PrimitiveType.Sphere, "HairCrown",
                new Vector3(0f, 0.022f, -0.012f), new Vector3(0.166f, 0.144f, 0.178f), Quaternion.Euler(-4f, 0f, 0f), matHair);

            // 2. Dead-straight vertical hair panels framing left & right cleanly down to collarbone
            Mesh straightSide = BuildLoftedEllipticalMesh("StraightSideHair", new[]
            {
                (-0.145f, 0.014f, 0.042f,  0.000f),
                (-0.080f, 0.015f, 0.050f,  0.000f),
                (-0.010f, 0.016f, 0.052f,  0.000f),
                ( 0.026f, 0.012f, 0.040f, -0.004f)
            }, 18, capBottom: true, capTop: true);

            CreateMeshPart(hRoot, "HairSideL", straightSide, new Vector3(-0.072f, 0.004f, -0.010f), Quaternion.identity, matHair);
            CreateMeshPart(hRoot, "HairSideR", straightSide, new Vector3( 0.072f, 0.004f, -0.010f), Quaternion.identity, matHair);

            // 3. Clean straight back hair curtain seamlessly connecting behind the head & neck
            Mesh straightBack = BuildLoftedEllipticalMesh("StraightBackHair", new[]
            {
                (-0.140f, 0.072f, 0.036f, -0.002f),
                (-0.070f, 0.078f, 0.044f, -0.004f),
                ( 0.005f, 0.080f, 0.046f, -0.002f),
                ( 0.048f, 0.072f, 0.040f,  0.000f)
            }, 18, capBottom: true, capTop: true);
            CreateMeshPart(hRoot, "HairBack", straightBack, new Vector3(0f, 0.006f, -0.044f), Quaternion.identity, matHair);
        }

        private static Mesh BuildSleekBobHairMesh()
        {
            const int segs = 64;
            float[] ys = { -0.146f, -0.128f, -0.102f, -0.070f, -0.036f, 0f, 0.030f, 0.056f, 0.078f, 0.096f, 0.110f, 0.120f, 0.126f, 0.130f };
            float[] rxs = { 0.077f, 0.088f, 0.096f, 0.099f, 0.098f, 0.096f, 0.093f, 0.090f, 0.085f, 0.074f, 0.056f, 0.036f, 0.016f, 0.001f };
            float[] rzs = { 0.079f, 0.089f, 0.097f, 0.099f, 0.099f, 0.098f, 0.097f, 0.094f, 0.087f, 0.077f, 0.059f, 0.039f, 0.019f, 0.001f };
            int rows = ys.Length;
            Vector3[] verts = new Vector3[rows * (segs + 1)];
            Vector2[] uvs = new Vector2[verts.Length];
            int[] tris = new int[(rows - 1) * segs * 6];
            for (int r = 0; r < rows; r++)
            {
                float y = ys[r];
                float gap = y >= 0.098f ? 0f : y >= 0.042f ?
                    Mathf.Lerp(1.03f, 0f, Mathf.SmoothStep(0f, 1f, (y - 0.042f) / 0.056f)) : 1.03f;
                if (y < -0.07f) gap = Mathf.Lerp(0.88f, 1.03f, Mathf.InverseLerp(-0.146f, -0.07f, y));
                float sweep = 0.17f * Mathf.Exp(-Mathf.Pow((y - 0.068f) / 0.036f, 2f));
                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    float a = Mathf.Lerp(-Mathf.PI + gap + sweep, Mathf.PI - gap + sweep, u);
                    float side = Mathf.Sin(a);
                    float front = -Mathf.Cos(a);
                    float tipCurl = y < -0.10f ? Mathf.InverseLerp(-0.10f, -0.146f, y) : 0f;
                    float strandRelief = 0.0007f * Mathf.Sin(a * 16f + y * 8f);
                    float px = side * (rxs[r] + strandRelief);
                    float pz = front * (rzs[r] + strandRelief) - 0.005f;
                    pz += tipCurl * 0.007f * Mathf.Abs(side);
                    float py = y + 0.003f * side * (1f - Mathf.Clamp01((y + 0.10f) / 0.20f));
                    int idx = r * (segs + 1) + s;
                    verts[idx] = new Vector3(px, py, pz);
                    uvs[idx] = new Vector2(u, (float)r / (rows - 1));
                }
            }
            int ti = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * (segs + 1) + s;
                    int b = a + 1;
                    int c = a + segs + 1;
                    int d = c + 1;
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

        private static Mesh BuildSweptSideFringeMesh()
        {
            // Smooth side-swept chestnut fringe curving softly across the upper-left forehead like supervisor.png
            const int cols = 14;
            const int rows = 5;
            Vector3[] verts = new Vector3[(rows + 1) * (cols + 1)];
            Vector2[] uvs   = new Vector2[(rows + 1) * (cols + 1)];

            for (int r = 0; r <= rows; r++)
            {
                float rv = (float)r / rows; // 0 = lower edge, 1 = crown blend
                for (int c = 0; c <= cols; c++)
                {
                    float cu = (float)c / cols; // 0 = left temple, 1 = right part
                    float ang = Mathf.Lerp(-1.12f, 0.32f, cu); // sweeps from left temple across forehead to right-of-center part
                    float yLow = Mathf.Lerp(0.036f, 0.088f, Mathf.SmoothStep(0f, 1f, cu));
                    float yHigh = 0.105f + 0.007f * cu;
                    float y = Mathf.Lerp(yLow, yHigh, rv);

                    float radX = y <= 0.096f ? Mathf.Lerp(0.094f, 0.075f, Mathf.InverseLerp(0.030f, 0.096f, y)) :
                        Mathf.Lerp(0.075f, 0.038f, Mathf.InverseLerp(0.096f, 0.120f, y));
                    float radZ = y <= 0.096f ? Mathf.Lerp(0.098f, 0.078f, Mathf.InverseLerp(0.030f, 0.096f, y)) :
                        Mathf.Lerp(0.078f, 0.041f, Mathf.InverseLerp(0.096f, 0.120f, y));

                    float px = Mathf.Sin(ang) * radX;
                    float pz = Mathf.Cos(ang) * radZ + 0.002f;

                    int idx = r * (cols + 1) + c;
                    verts[idx] = new Vector3(px, y, pz);
                    uvs[idx]   = new Vector2(cu * 1.4f, rv);
                }
            }

            int[] tris = new int[rows * cols * 6];
            int ti = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * (cols + 1) + c;
                    int b = a + 1;
                    int c2 = a + (cols + 1);
                    int d = c2 + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c2;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c2;
                }
            }

            Mesh m = new Mesh { name = "SweptSideFringe" };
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

            // Warm, natural Mediterranean editorial skin tones matching supervisor.png (zero muddy grey chin!)
            Color skinBase   = PortraitSkin;
            Color skinWarm   = new Color(0.70f, 0.54f, 0.45f, 1f);
            Color skinLight  = new Color(0.85f, 0.72f, 0.62f, 1f);
            Color cheekBlush = new Color(0.78f, 0.55f, 0.48f, 1f);
            Color hairlineCol= new Color(0.18f, 0.14f, 0.12f, 1f);
            Color browCol    = new Color(0.23f, 0.18f, 0.15f, 1f);
            Color lashCol    = new Color(0.16f, 0.12f, 0.10f, 1f);
            Color lidCrease  = new Color(0.59f, 0.43f, 0.35f, 1f);
            Color scleraCol  = new Color(0.87f, 0.84f, 0.79f, 1f);
            Color irisOuter  = new Color(0.20f, 0.20f, 0.15f, 1f);
            Color irisInner  = new Color(0.36f, 0.34f, 0.24f, 1f);
            Color pupilCol   = new Color(0.07f, 0.06f, 0.05f, 1f);
            Color lipCol     = new Color(0.57f, 0.36f, 0.33f, 1f);
            Color lipDark    = new Color(0.37f, 0.22f, 0.21f, 1f);
            Color lipGloss   = new Color(0.71f, 0.49f, 0.43f, 1f);
            Color mouthInt   = new Color(0.20f, 0.10f, 0.10f, 1f);

            Color[] px = new Color[W * H];

            for (int y = 0; y < H; y++)
            {
                float v = (float)y / (H - 1);
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1);
                    float du = u - 0.5f;
                    float adu = Mathf.Abs(du);

                    // 1. Soft studio portrait skin modeling (warm forehead/cheek highlight, subtle temple shade, clean warm chin!)
                    Color c = skinBase;
                    float sideShade = Mathf.SmoothStep(0.12f, 0.25f, adu);
                    c = Color.Lerp(c, skinWarm, sideShade * 0.34f);

                    // Soft bright highlight on center forehead, cheekbones & chin tip (gives lifelike dimensionality)
                    float foreheadLit = Mathf.Exp(-Mathf.Pow(adu / 0.068f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.72f) / 0.08f, 2f));
                    c = Color.Lerp(c, skinLight, foreheadLit * 0.32f);
                    float chinLit = Mathf.Exp(-Mathf.Pow(adu / 0.036f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.11f) / 0.05f, 2f));
                    c = Color.Lerp(c, skinLight, chinLit * 0.28f);

                    // Soft rose-peach cheek warmth
                    float cheekDist = Mathf.Sqrt(Mathf.Pow((adu - 0.086f) / 0.048f, 2f) + Mathf.Pow((v - 0.405f) / 0.068f, 2f));
                    if (cheekDist < 1f) c = Color.Lerp(c, cheekBlush, (1f - cheekDist * cheekDist) * 0.36f);

                    // Delicate nose bridge highlight & subtle tip warmth (clean, zero muddy grey blob!)
                    float noseBridge = Mathf.Exp(-Mathf.Pow(adu / 0.012f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.468f) / 0.075f, 2f));
                    c = Color.Lerp(c, skinLight, noseBridge * 0.36f);
                    float noseUnder = Mathf.Exp(-Mathf.Pow(adu / 0.018f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.372f) / 0.011f, 2f));
                    c = Color.Lerp(c, skinWarm, noseUnder * 0.28f);
                    float nostril = Mathf.Exp(-Mathf.Pow((adu - 0.014f) / 0.005f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.376f) / 0.007f, 2f));
                    c = Color.Lerp(c, lidCrease, nostril * 0.32f);

                    // Subtle natural under-eye softness
                    float underEye = Mathf.Exp(-Mathf.Pow((adu - 0.056f) / 0.026f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.490f) / 0.014f, 2f));
                    c = Color.Lerp(c, skinWarm, underEye * 0.16f);

                    // Mature, gently asymmetric brows rather than high cartoon arches.
                    float browArchY = 0.620f + 0.014f * Mathf.Sin(Mathf.Clamp01((adu - 0.023f) / 0.075f) * Mathf.PI);
                    browArchY += du < 0f ? 0.003f : 0f;
                    if (adu >= 0.023f && adu <= 0.098f)
                    {
                        float browThick = Mathf.Lerp(0.010f, 0.0035f, Mathf.InverseLerp(0.023f, 0.098f, adu));
                        float bd = Mathf.Abs(v - browArchY) / browThick;
                        if (bd < 1f)
                        {
                            float alpha = Mathf.SmoothStep(1f, 0.18f, bd) * 0.80f;
                            c = Color.Lerp(c, browCol, alpha);
                        }
                    }

                    // Eye coordinates also position the glasses on the actual head surface.
                    float ex = (adu - EyeTextureU) / 0.033f;
                    float ey = (v - EyeTextureV) / 0.021f;
                    if (Mathf.Abs(ex) < 1.25f && Mathf.Abs(ey) < 1.85f)
                    {
                        float creaseY = EyeTextureV + 0.028f + 0.005f * (1f - ex * ex);
                        float creaseD = Mathf.Abs(v - creaseY) / 0.006f;
                        if (Mathf.Abs(ex) < 1.05f && creaseD < 1f)
                        {
                            c = Color.Lerp(c, lidCrease, (1f - creaseD) * 0.40f);
                        }

                        if (eyesClosed)
                        {
                            float lidCurve = -0.18f * (1f - ex * ex);
                            float ld = Mathf.Abs(ey - lidCurve);
                            if (Mathf.Abs(ex) <= 1.0f && ld < 0.24f)
                            {
                                c = Color.Lerp(c, lashCol, Mathf.SmoothStep(0.24f, 0.04f, ld) * 0.92f);
                            }
                        }
                        else
                        {
                            float almondH = Mathf.Sqrt(Mathf.Max(0f, 1f - ex * ex));
                            if (Mathf.Abs(ey) < almondH)
                            {
                                float irDist = Mathf.Sqrt(Mathf.Pow((adu - EyeTextureU) / 0.017f, 2f) + Mathf.Pow((v - EyeTextureV) / 0.024f, 2f));
                                Color eyeCol = scleraCol;
                                if (irDist < 1f)
                                {
                                    eyeCol = Color.Lerp(irisInner, irisOuter, Mathf.SmoothStep(0.32f, 1.0f, irDist));
                                    if (irDist < 0.44f) eyeCol = pupilCol;
                                    float glint1 = Mathf.Sqrt(Mathf.Pow((adu - (EyeTextureU - 0.004f)) / 0.003f, 2f) + Mathf.Pow((v - (EyeTextureV + 0.007f)) / 0.004f, 2f));
                                    if (glint1 < 1f) eyeCol = Color.Lerp(eyeCol, Color.white, (1f - glint1) * 0.70f);
                                }
                                float topShadow = Mathf.SmoothStep(0.46f, 1.0f, ey / Mathf.Max(0.1f, almondH));
                                eyeCol = Color.Lerp(eyeCol, skinWarm * 0.72f, topShadow * 0.26f);
                                c = eyeCol;
                            }
                            float upperLashDist = Mathf.Abs(ey - almondH);
                            if (Mathf.Abs(ex) <= 1.08f && upperLashDist < 0.26f && ey >= -0.05f)
                            {
                                c = Color.Lerp(c, lashCol, Mathf.SmoothStep(0.26f, 0.03f, upperLashDist) * 0.95f);
                            }
                            float lowerLashDist = Mathf.Abs(ey + almondH);
                            if (Mathf.Abs(ex) <= 0.92f && lowerLashDist < 0.14f && ey <= 0.05f)
                            {
                                c = Color.Lerp(c, lidCrease, Mathf.SmoothStep(0.14f, 0.02f, lowerLashDist) * 0.34f);
                            }
                        }
                    }

                    // Subtle portrait age cues; identical in idle, blink and talk maps.
                    float eyeFold = Mathf.Exp(-Mathf.Pow((adu - EyeTextureU) / 0.032f, 2f)) *
                        Mathf.Exp(-Mathf.Pow((v - (EyeTextureV - 0.043f)) / 0.0045f, 2f));
                    float smileFoldU = 0.031f + (0.39f - v) * 0.18f;
                    float smileFold = Mathf.Exp(-Mathf.Pow((adu - smileFoldU) / 0.004f, 2f)) *
                        Mathf.Exp(-Mathf.Pow((v - 0.325f) / 0.049f, 2f));
                    c = Color.Lerp(c, skinWarm, eyeFold * 0.20f + smileFold * 0.17f);

                    // Restrained closed-mouth smile, not a painted cartoon grin.
                    if (adu < 0.085f && v > 0.165f && v < 0.305f)
                    {
                        float mx = adu / 0.077f;
                        float smileCurve = 0.246f + 0.008f * mx * mx;
                        if (mx <= 1.0f)
                        {
                            float lipWidthY = (1f - mx * mx);
                            float upperEdge = smileCurve + 0.012f * lipWidthY * (1f - 0.22f * Mathf.Exp(-Mathf.Pow(mx / 0.22f, 2f)));
                            float lowerEdge = smileCurve - (mouthOpen ? 0.023f : 0.015f) * lipWidthY;

                            if (v <= upperEdge && v >= lowerEdge)
                            {
                                float edgeSoft = Mathf.Min(upperEdge - v, v - lowerEdge) / 0.005f;
                                Color lCol = Color.Lerp(lipCol, lipDark, Mathf.Clamp01((v - smileCurve) * 32f + 0.42f) * 0.22f);
                                float gloss = Mathf.Exp(-Mathf.Pow(mx / 0.44f, 2f)) * Mathf.Exp(-Mathf.Pow((v - (smileCurve - 0.008f)) / 0.006f, 2f));
                                lCol = Color.Lerp(lCol, lipGloss, gloss * 0.50f);
                                c = Color.Lerp(c, lCol, Mathf.Clamp01(edgeSoft));

                                if (mouthOpen)
                                {
                                    float openDist = Mathf.Sqrt(Mathf.Pow(mx / 0.60f, 2f) + Mathf.Pow((v - (smileCurve - 0.004f)) / 0.010f, 2f));
                                    if (openDist < 1f) c = Color.Lerp(c, mouthInt, Mathf.SmoothStep(1f, 0.35f, openDist));
                                }
                                else
                                {
                                    float lineD = Mathf.Abs(v - smileCurve);
                                    if (lineD < 0.0032f) c = Color.Lerp(c, lipDark, (1f - lineD / 0.0032f) * 0.62f);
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
            const int W = 512;
            const int H = 512;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Repeat;

            // Soft silky chestnut-espresso palette matching supervisor.png (smooth, low-noise, zero blotchiness!)
            Color darkEsp = new Color(0.135f, 0.112f, 0.100f, 1f);
            Color midChes = new Color(0.205f, 0.172f, 0.150f, 1f);
            Color warmLit = new Color(0.275f, 0.230f, 0.192f, 1f);

            Color[] px = new Color[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = (float)y / (H - 1);
                float sheen1 = Mathf.Exp(-Mathf.Pow((v - 0.72f) / 0.16f, 2f));
                for (int x = 0; x < W; x++)
                {
                    float u = (float)x / (W - 1);
                    float strand = Mathf.Sin(u * 120f) * 0.5f + 0.5f;
                    float fine   = Mathf.Sin(u * 260f + v * 6f) * 0.5f + 0.5f;
                    float blend  = strand * 0.65f + fine * 0.35f;

                    Color c = Color.Lerp(darkEsp, midChes, blend * 0.65f + 0.2f);
                    c = Color.Lerp(c, warmLit, sheen1 * (0.35f + 0.35f * blend) * 0.45f);
                    c *= Mathf.Lerp(0.88f, 1.00f, Mathf.SmoothStep(0f, 0.35f, v));
                    c.a = 1f;
                    px[y * W + x] = c;
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // =========================================================================
        // MEETING ROOM 505 VISUAL POLISH (DARK-GLASS DASHBOARD + CALM EXECUTIVE ROOM)
        // =========================================================================

        private static void AssignPlantMaterials(Renderer renderer, Material pot, Material soil, Material leaves)
        {
            var filter = renderer.GetComponent<MeshFilter>();
            Material[] mats = renderer.sharedMaterials;
            if (filter == null || filter.sharedMesh == null || mats == null || mats.Length < 3) return;
            Mesh mesh = filter.sharedMesh;
            int leafSlot = 2, soilSlot = 1;
            if (renderer.isPartOfStaticBatch || mesh.subMeshCount != mats.Length)
            {
                // Verified OfficeEssentialsPack orders: plant2 = leaves, pot, soil; plant1/deskPlant = pot, soil, leaves.
                if (renderer.name.StartsWith("plant2", System.StringComparison.OrdinalIgnoreCase)) { leafSlot = 0; soilSlot = 2; }
                for (int i = 0; i < mats.Length; i++) mats[i] = i == leafSlot ? leaves : (i == soilSlot ? soil : pot);
                renderer.sharedMaterials = mats;
                return;
            }
            float highest = float.NegativeInfinity, thinnest = float.PositiveInfinity;
            for (int i = 0; i < mats.Length; i++)
            {
                Bounds b = mesh.GetSubMesh(i).bounds;
                if (b.center.y > highest) { highest = b.center.y; leafSlot = i; }
            }
            for (int i = 0; i < mats.Length; i++)
            {
                if (i == leafSlot) continue;
                float height = mesh.GetSubMesh(i).bounds.size.y;
                if (height < thinnest) { thinnest = height; soilSlot = i; }
            }
            for (int i = 0; i < mats.Length; i++) mats[i] = i == leafSlot ? leaves : (i == soilSlot ? soil : pot);
            renderer.sharedMaterials = mats;
        }

        private static void PolishMeetingRoom505Visuals()
        {
            // 1. Transform the back wall display into a panoramic architectural monochrome World Map wall mural!
            foreach (string hideName in new[] { "Across_Bar1", "Across_Bar2", "Across_Bar3", "Across_Bar4", "Across_ScreenAccent", "Across_ScreenTitle" })
            {
                GameObject h = GameObject.Find(hideName);
                if (h != null) h.SetActive(false);
            }

            GameObject frameObj = GameObject.Find("Across_ScreenFrame");
            if (frameObj != null)
            {
                frameObj.transform.localScale = new Vector3(3.22f, 1.82f, 0.045f);
                Renderer fr = frameObj.GetComponent<Renderer>();
                if (fr != null) fr.sharedMaterial = MakeMat(new Color(0.36f, 0.29f, 0.23f), 0.20f, 0.12f); // warm architectural walnut-bronze frame
            }

            GameObject faceObj = GameObject.Find("Across_ScreenFace");
            if (faceObj != null)
            {
                faceObj.transform.localScale = new Vector3(3.12f, 1.755f, 0.02f); // exact 16:9 matching 1344x756 relief map!
                Renderer sr = faceObj.GetComponent<Renderer>();
                if (sr != null)
                {
                    Texture2D mapTex = Resources.Load<Texture2D>("Textures/meeting_world_map");
                    bool usingAssetMap = mapTex != null;
                    if (mapTex == null) mapTex = CreateBriefingDashboardTexture();

                    Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Universal Render Pipeline/Lit");
                    Material screenMat = new Material(unlit);
                    screenMat.mainTexture = mapTex;
                    if (screenMat.HasProperty("_BaseMap")) screenMat.SetTexture("_BaseMap", mapTex);
                    if (screenMat.HasProperty("_BaseColor")) screenMat.SetColor("_BaseColor", Color.white);
                    // Unity's Cube -Z face flips U and V when viewed from -Z -> flip (-1, -1) for upright, un-mirrored PNG!
                    if (usingAssetMap)
                    {
                        if (screenMat.HasProperty("_BaseMap"))
                        {
                            screenMat.SetTextureScale("_BaseMap", new Vector2(-1f, -1f));
                            screenMat.SetTextureOffset("_BaseMap", new Vector2(1f, 1f));
                        }
                        screenMat.mainTextureScale = new Vector2(-1f, -1f);
                        screenMat.mainTextureOffset = new Vector2(1f, 1f);
                    }
                    sr.sharedMaterial = screenMat;
                }
            }

            // 2. Sleek warm charcoal-graphite fabric chairs (distinct from both the warm walnut dialogue bar AND the pale ivory world map!)
            Material calmChairMat = MakeMat(new Color(0.27f, 0.28f, 0.30f), 0.14f, 0.03f);
            Material darkLegMat   = MakeMat(new Color(0.18f, 0.18f, 0.19f), 0.30f, 0.35f);
            foreach (string chName in new[] { "Across_Chair1", "Across_Chair2", "Across_Chair3", "Across_Chair4" })
            {
                GameObject ch = GameObject.Find(chName);
                if (ch == null) continue;
                foreach (Renderer r in ch.GetComponentsInChildren<Renderer>(true))
                {
                    bool isMetalLeg = r.name.IndexOf("leg", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      r.name.IndexOf("base", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      r.name.IndexOf("wheel", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      r.name.IndexOf("metal", System.StringComparison.OrdinalIgnoreCase) >= 0;
                    Material[] mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = isMetalLeg ? darkLegMat : calmChairMat;
                    r.sharedMaterials = mats;
                }
            }

            // 3. Plants: classify submeshes by geometry (prefabs use different slot orders) and use one warm brown pot everywhere.
            Material matPot    = MakeMat(new Color(0.42f, 0.27f, 0.18f), 0.20f, 0.00f); // warm terracotta-brown pot
            Material matSoil   = MakeMat(new Color(0.20f, 0.15f, 0.11f), 0.06f, 0.00f); // dark soil
            Material matLeaves = MakeMat(new Color(0.19f, 0.36f, 0.21f), 0.18f, 0.00f); // ficus green
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                string n = r.gameObject.name;
                string pn = r.transform.parent != null ? r.transform.parent.name : "";
                if (n.IndexOf("Plant", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                    pn.IndexOf("Plant", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                AssignPlantMaterials(r, matPot, matSoil, matLeaves);
            }
            GameObject realPlant = GameObject.Find("Across_Plant");
            if (realPlant != null) realPlant.SetActive(true);

            // 4. Replace loud red body on the hallway vending machine (vendingMachine_body) with sleek matte warm charcoal-taupe
            GameObject vm = GameObject.Find("Corr_VendingMachine");
            if (vm != null)
            {
                Material matCabinet = MakeMat(new Color(0.24f, 0.22f, 0.23f), 0.22f, 0.10f); // sleek warm charcoal-taupe cabinet
                foreach (Renderer r in vm.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    string rn = r.gameObject.name.ToLowerInvariant();
                    if (!rn.Contains("body") && !rn.Contains("flap")) continue;
                    Material[] mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        Material m = mats[i];
                        if (m == null) continue;
                        string mn = m.name.ToLowerInvariant();
                        bool isGlass = mn.Contains("glass") || mn.Contains("transp") || m.renderQueue >= 2900;
                        if (!isGlass)
                        {
                            mats[i] = matCabinet;
                            changed = true;
                        }
                    }
                    if (changed) r.sharedMaterials = mats;
                }
            }

            // 5. Upgrade corridor door plaques (Room 505 & Room 504) from flat blue-gray to architectural Walnut Wood + Brass Strip (#3)
            PolishArchitecturalDoorPlaque("AcrossDoor_Plaque", "AcrossDoor_PlaqueText", "MEETING ROOM", "505");
            PolishArchitecturalDoorPlaque("DoorPlaque",        "DoorPlaqueText",        "INVESTIGATION OFFICE", "504");

            // 6. Replace CornerPlantRight next to the Bookshelf in Room 504 with a cozy sculpted December Pine Tree!
            BuildCozyDecemberTreeNextToBookshelf();
        }

        private static void BuildCozyDecemberTreeNextToBookshelf()
        {
            if (GameObject.Find("CozyDecemberTree_504") != null) return;

            GameObject oldPlant = GameObject.Find("CornerPlantRight");
            Vector3 treePos = new Vector3(2.68f, 0f, 2.95f);
            Transform parentTf = null;
            if (oldPlant != null)
            {
                treePos = oldPlant.transform.position;
                parentTf = oldPlant.transform.parent;
                oldPlant.SetActive(false);
            }

            GameObject root = new GameObject("CozyDecemberTree_504");
            if (parentTf != null) root.transform.SetParent(parentTf, false);
            root.transform.position = treePos;
            // Face the topper bow gently toward the room center / Desk & Bookshelf camera
            root.transform.rotation = Quaternion.Euler(0f, -135f, 0f);

            Material matPot      = MakeMat(new Color(0.26f, 0.19f, 0.15f), 0.20f, 0.04f); // sleek matte warm walnut-bronze planter
            Material matPotRim   = MakeMat(new Color(0.76f, 0.60f, 0.28f), 0.48f, 0.50f); // subtle brushed brass collar rim
            Material matTrunk    = MakeMat(new Color(0.24f, 0.16f, 0.10f), 0.08f, 0.00f);
            Material matPineDark = MakeMat(new Color(0.12f, 0.24f, 0.14f), 0.06f, 0.00f); // deep Nordic pine
            Material matPineMid  = MakeMat(new Color(0.16f, 0.30f, 0.18f), 0.08f, 0.00f); // lush winter spruce
            Material matPineTip  = MakeMat(new Color(0.19f, 0.34f, 0.21f), 0.08f, 0.00f);
            Material matWineBow  = MakeMat(new Color(0.45f, 0.09f, 0.14f), 0.16f, 0.04f); // velvety deep burgundy ribbon
            Material matBaubleW  = MakeMat(new Color(0.50f, 0.08f, 0.13f), 0.72f, 0.30f); // wine bauble
            Material matBaubleG  = MakeMat(new Color(0.86f, 0.72f, 0.40f), 0.78f, 0.55f); // champagne gold bauble
            Material matBaubleI  = MakeMat(new Color(0.95f, 0.91f, 0.84f), 0.65f, 0.12f); // warm pearl bauble

            // Warm cozy colored fairy light materials (gold, ruby, amber, emerald, soft ice-blue — balanced gentle glow!)
            Color[] bulbColors =
            {
                new Color(1.00f, 0.84f, 0.40f), // warm gold
                new Color(0.96f, 0.30f, 0.36f), // cozy ruby red
                new Color(1.00f, 0.62f, 0.26f), // warm amber
                new Color(0.32f, 0.86f, 0.56f), // soft emerald
                new Color(0.46f, 0.76f, 1.00f)  // soft winter blue
            };
            Material[] fairyMats = new Material[bulbColors.Length];
            for (int c = 0; c < bulbColors.Length; c++)
            {
                Material fm = MakeMat(bulbColors[c], 0.85f, 0.00f);
                fm.EnableKeyword("_EMISSION");
                if (fm.HasProperty("_EmissionColor")) fm.SetColor("_EmissionColor", bulbColors[c] * 1.35f);
                fairyMats[c] = fm;
            }

            // 1. Sleek Compact Matte Walnut-Bronze Planter Pot with Brushed Brass Rim (NO bulky white pot!)
            CreatePart(root.transform, PrimitiveType.Cylinder, "TreePot",    new Vector3(0f, 0.105f, 0f), new Vector3(0.185f, 0.105f, 0.185f), Quaternion.identity, matPot);
            CreatePart(root.transform, PrimitiveType.Cylinder, "TreePotRim", new Vector3(0f, 0.212f, 0f), new Vector3(0.196f, 0.011f, 0.196f), Quaternion.identity, matPotRim);
            CreatePart(root.transform, PrimitiveType.Cylinder, "TreeTrunk",  new Vector3(0f, 0.74f, 0f), new Vector3(0.052f, 0.54f, 0.052f), Quaternion.identity, matTrunk);

            // 2. 5 Airier, Slimmer Nordic Pine Tiers (spaced cleanly so the silhouette breathes — NOT overly dense!)
            (float yBase, float height, float radBot, float radTop, int branches, float rotY)[] tiers =
            {
                (0.36f, 0.24f, 0.36f, 0.10f, 10,  0f),
                (0.58f, 0.23f, 0.30f, 0.085f, 9, 20f),
                (0.79f, 0.22f, 0.24f, 0.07f,  9, 40f),
                (0.99f, 0.20f, 0.18f, 0.05f,  8, 15f),
                (1.17f, 0.19f, 0.12f, 0.01f,  7, 32f)
            };

            for (int t = 0; t < tiers.Length; t++)
            {
                var tr = tiers[t];
                Mesh boughMesh = BuildPineBoughTierMesh(tr.height, tr.radBot, tr.radTop, tr.branches, 100 + t * 17);
                Material tierMat = t < 2 ? matPineDark : (t < 4 ? matPineMid : matPineTip);
                CreateMeshPart(root.transform, $"PineTier_{t}", boughMesh, new Vector3(0f, tr.yBase, 0f), Quaternion.Euler(0f, tr.rotY, 0f), tierMat);
            }

            // 3. Tasteful Sparse Baubles (wine, champagne gold, pearl — airy and uncluttered)
            var rng = new System.Random(202612);
            Material[] baubleMats = { matBaubleW, matBaubleG, matBaubleI, matBaubleG, matBaubleW };
            int baubleIdx = 0;
            for (int t = 0; t < tiers.Length - 1; t++)
            {
                var tr = tiers[t];
                int count = Mathf.Max(2, 5 - t);
                for (int b = 0; b < count; b++)
                {
                    float ang = (b / (float)count) * Mathf.PI * 2f + t * 0.75f + (float)(rng.NextDouble() - 0.5) * 0.20f;
                    float y = tr.yBase + tr.height * (0.16f + (float)rng.NextDouble() * 0.36f);
                    float rLerp = Mathf.Lerp(tr.radBot, tr.radTop, (y - tr.yBase) / tr.height);
                    float r = rLerp * 0.94f;
                    float sz = 0.036f + (float)rng.NextDouble() * 0.012f;
                    CreatePart(root.transform, PrimitiveType.Sphere, $"Bauble_{t}_{b}",
                        new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r),
                        new Vector3(sz, sz, sz), Quaternion.identity, baubleMats[baubleIdx++ % baubleMats.Length]);
                }
            }

            // 4. Spiral Warm Colored Fairy Lights (30 balanced jewel-tone bulbs — zero blinding white hotspots!)
            const int lightCount = 30;
            for (int i = 0; i < lightCount; i++)
            {
                float u = i / (float)(lightCount - 1);
                float y = Mathf.Lerp(0.38f, 1.30f, u);
                float r = Mathf.Lerp(0.35f, 0.06f, u) * 0.96f;
                float ang = u * Mathf.PI * 2f * 4.4f;
                CreatePart(root.transform, PrimitiveType.Sphere, $"FairyBulb_{i}",
                    new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r),
                    new Vector3(0.017f, 0.017f, 0.017f), Quaternion.identity, fairyMats[i % fairyMats.Length]);
            }

            // 5. Refined Slim Velvet Burgundy Topper Bow
            GameObject bowRoot = new GameObject("VelvetTopperBow");
            bowRoot.transform.SetParent(root.transform, false);
            bowRoot.transform.localPosition = new Vector3(0f, 1.36f, 0f);
            CreatePart(bowRoot.transform, PrimitiveType.Sphere, "BowKnot",  Vector3.zero,                     new Vector3(0.034f, 0.032f, 0.030f), Quaternion.identity, matWineBow);
            CreatePart(bowRoot.transform, PrimitiveType.Cube,   "BowLoopL", new Vector3(-0.048f, 0.018f, 0f), new Vector3(0.078f, 0.044f, 0.016f), Quaternion.Euler(0f, 0f,  18f), matWineBow);
            CreatePart(bowRoot.transform, PrimitiveType.Cube,   "BowLoopR", new Vector3( 0.048f, 0.018f, 0f), new Vector3(0.078f, 0.044f, 0.016f), Quaternion.Euler(0f, 0f, -18f), matWineBow);
            CreatePart(bowRoot.transform, PrimitiveType.Cube,   "BowTailL", new Vector3(-0.022f,-0.058f, 0.010f), new Vector3(0.022f, 0.115f, 0.007f), Quaternion.Euler(6f, 0f, -14f), matWineBow);
            CreatePart(bowRoot.transform, PrimitiveType.Cube,   "BowTailR", new Vector3( 0.022f,-0.058f, 0.010f), new Vector3(0.022f, 0.115f, 0.007f), Quaternion.Euler(6f, 0f,  14f), matWineBow);

            // 6. Gentle Warm Ambient Light placed OUTSIDE the branches (ZERO green hotspots on the pine tiers!)
            AddStudioLight(root.transform, "DecemberTreeWarmGlow", new Vector3(0f, 0.90f, 0.55f), new Color(1.00f, 0.86f, 0.62f), 0.24f, 2.2f);
        }

        private static void BuildWrappedGiftBox(Transform parent, string name, Vector3 pos, Vector3 size, float yaw, Material boxMat, Material ribbonMat)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            CreatePart(g.transform, PrimitiveType.Cube, "Box",  Vector3.zero, size, Quaternion.identity, boxMat);
            CreatePart(g.transform, PrimitiveType.Cube, "RibX", Vector3.zero, new Vector3(size.x + 0.006f, size.y + 0.006f, 0.022f), Quaternion.identity, ribbonMat);
            CreatePart(g.transform, PrimitiveType.Cube, "RibZ", Vector3.zero, new Vector3(0.022f, size.y + 0.006f, size.z + 0.006f), Quaternion.identity, ribbonMat);
        }

        private static Mesh BuildPineBoughTierMesh(float height, float radBottom, float radTop, int branchCount, int seed)
        {
            // Organic fluted star-cone with drooping serrated pine bough tips (looks lush & natural!)
            int segs = branchCount * 2;
            var rng = new System.Random(seed);
            Vector3[] verts = new Vector3[(segs + 1) * 2 + 2];
            int bottomCenter = (segs + 1) * 2;
            int topCenter    = bottomCenter + 1;

            for (int i = 0; i <= segs; i++)
            {
                float ang = (i % segs) / (float)segs * Mathf.PI * 2f;
                bool isTip = (i % 2 == 0);
                float jitter = 0.92f + (float)rng.NextDouble() * 0.16f;
                float rB = radBottom * (isTip ? 1.08f * jitter : 0.72f);
                float droopY = isTip ? -0.028f : 0.012f;
                float rT = radTop * (isTip ? 1.05f : 0.85f);

                verts[i]            = new Vector3(Mathf.Cos(ang) * rB, droopY, Mathf.Sin(ang) * rB);
                verts[segs + 1 + i] = new Vector3(Mathf.Cos(ang) * rT, height, Mathf.Sin(ang) * rT);
            }
            verts[bottomCenter] = new Vector3(0f, 0.02f, 0f);
            verts[topCenter]    = new Vector3(0f, height + 0.015f, 0f);

            var tris = new System.Collections.Generic.List<int>();
            for (int i = 0; i < segs; i++)
            {
                int b0 = i, b1 = i + 1;
                int t0 = segs + 1 + i, t1 = segs + 1 + i + 1;
                // Outer pine bough slopes
                tris.Add(b0); tris.Add(t0); tris.Add(t1);
                tris.Add(b0); tris.Add(t1); tris.Add(b1);
                // Underside bough shadow cap
                tris.Add(bottomCenter); tris.Add(b0); tris.Add(b1);
                // Top cap
                tris.Add(topCenter); tris.Add(t1); tris.Add(t0);
            }

            Mesh m = new Mesh { name = "PineBoughTierMesh" };
            m.vertices = verts;
            m.triangles = tris.ToArray();
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static void PolishArchitecturalDoorPlaque(string plaqueName, string textName, string roomTitle, string roomNum)
        {
            GameObject plaque = GameObject.Find(plaqueName);
            if (plaque != null)
            {
                Renderer pr = plaque.GetComponent<Renderer>();
                if (pr != null)
                {
                    // Warm dark walnut architectural wood plaque (zero red overload, harmonizes with frames!)
                    pr.sharedMaterial = MakeMat(new Color(0.20f, 0.14f, 0.10f), 0.24f, 0.04f);
                }

                // Add thin brushed brass trim strip along the left edge of the walnut plaque (if not already added)
                if (plaque.transform.Find("BrassAccentBar") == null)
                {
                    GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bar.name = "BrassAccentBar";
                    bar.transform.SetParent(plaque.transform, false);
                    bar.transform.localPosition = new Vector3(-0.44f, 0f, -0.58f);
                    bar.transform.localScale = new Vector3(0.032f, 0.72f, 0.22f);
                    SafeDestroy(bar.GetComponent<Collider>());
                    Renderer br = bar.GetComponent<Renderer>();
                    if (br != null) br.sharedMaterial = MakeMat(new Color(0.76f, 0.60f, 0.28f), 0.50f, 0.55f);
                }
            }

            GameObject txtObj = GameObject.Find(textName);
            if (txtObj != null)
            {
                UnityEngine.UI.Text uiTxt = txtObj.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (uiTxt != null)
                {
                    Font serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Cambria", "Times New Roman" }, 24);
                    if (serif != null) uiTxt.font = serif;
                    uiTxt.supportRichText = true;
                    uiTxt.alignment = TextAnchor.MiddleLeft;
                    uiTxt.lineSpacing = 1.18f;
                    uiTxt.text = $"<color=#F5EFE2><b>{roomTitle}</b></color>   <color=#E8C985><b>{roomNum}</b></color>\n<size=14><color=#BFA995>MEDORA HEALTH AUTHORITY</color></size>";
                    RectTransform rt = uiTxt.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.offsetMin = new Vector2(26f, 4f);
                        rt.offsetMax = new Vector2(-12f, -4f);
                    }
                }
            }
        }

        private static void BuildDesignerOfficePlant(Transform parent, Vector3 worldPos)
        {
            GameObject root = new GameObject("DesignerOliveTree_505");
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.position = worldPos;

            Material matCeramic = MakeMat(new Color(0.84f, 0.79f, 0.72f), 0.24f, 0.02f); // warm matte ivory-stone ceramic pot
            Material matRim     = MakeMat(new Color(0.72f, 0.56f, 0.44f), 0.18f, 0.02f); // warm terracotta accent rim
            Material matSoil    = MakeMat(new Color(0.22f, 0.17f, 0.13f), 0.05f, 0.00f); // rich dark soil
            Material matBark    = MakeMat(new Color(0.36f, 0.27f, 0.20f), 0.12f, 0.00f); // warm olive-wood trunk
            Material matLeaf1   = MakeMat(new Color(0.28f, 0.42f, 0.29f), 0.18f, 0.00f); // deep olive sage leaf
            Material matLeaf2   = MakeMat(new Color(0.40f, 0.52f, 0.36f), 0.20f, 0.00f); // soft sunlit eucalyptus leaf

            // Open-topped modern ceramic pot + terracotta rim + cleanly recessed dark soil (ZERO top z-fighting!)
            Mesh potMesh = BuildLoftedEllipticalMesh("CeramicPot", new[]
            {
                (0.00f, 0.16f, 0.16f, 0f),
                (0.18f, 0.22f, 0.22f, 0f),
                (0.43f, 0.24f, 0.24f, 0f)
            }, 24, capBottom: true, capTop: false);
            CreateMeshPart(root.transform, "CeramicPot", potMesh, Vector3.zero, Quaternion.identity, matCeramic);
            CreatePart(root.transform, PrimitiveType.Cylinder, "PotTerracottaBand", new Vector3(0f, 0.42f, 0f), new Vector3(0.49f, 0.022f, 0.49f), Quaternion.identity, matRim);
            CreatePart(root.transform, PrimitiveType.Cylinder, "PotSoil", new Vector3(0f, 0.395f, 0f), new Vector3(0.43f, 0.025f, 0.43f), Quaternion.identity, matSoil);

            // Graceful natural wooden trunk + 3 organic branches
            CreatePart(root.transform, PrimitiveType.Cylinder, "MainTrunk", new Vector3(0f, 0.84f, 0f), new Vector3(0.044f, 0.46f, 0.044f), Quaternion.Euler(3f, 0f, -3f), matBark);
            CreatePart(root.transform, PrimitiveType.Cylinder, "BranchA",   new Vector3(-0.09f, 1.22f,  0.04f), new Vector3(0.022f, 0.22f, 0.022f), Quaternion.Euler(12f, 0f,  26f), matBark);
            CreatePart(root.transform, PrimitiveType.Cylinder, "BranchB",   new Vector3( 0.10f, 1.26f, -0.04f), new Vector3(0.022f, 0.24f, 0.022f), Quaternion.Euler(-10f, 0f, -24f), matBark);
            CreatePart(root.transform, PrimitiveType.Cylinder, "BranchC",   new Vector3( 0.01f, 1.34f,  0.05f), new Vector3(0.018f, 0.20f, 0.018f), Quaternion.Euler(14f, 0f,   6f), matBark);

            // Slender architectural botanical leaf blades (flattened olive/ficus fronds — ZERO balloon spheres!)
            Vector3[] branchTips =
            {
                new Vector3(-0.18f, 1.38f,  0.08f),
                new Vector3( 0.19f, 1.44f, -0.06f),
                new Vector3( 0.02f, 1.52f,  0.09f),
                new Vector3(-0.04f, 1.46f, -0.10f)
            };
            int leafIdx = 0;
            for (int b = 0; b < branchTips.Length; b++)
            {
                Vector3 tip = branchTips[b];
                for (int k = 0; k < 7; k++)
                {
                    float ang = (k / 7f) * Mathf.PI * 2f + b * 0.7f;
                    float pitch = 24f + (k % 3) * 16f;
                    float rad = 0.09f + (k % 2) * 0.05f;
                    Vector3 offset = new Vector3(Mathf.Cos(ang) * rad, 0.03f * (k % 3) - 0.03f, Mathf.Sin(ang) * rad);
                    Quaternion rot = Quaternion.Euler(pitch, -ang * Mathf.Rad2Deg + 90f, (k % 2 == 0 ? 12f : -12f));
                    Vector3 leafScale = new Vector3(0.075f, 0.012f, 0.19f + (k % 2) * 0.04f);
                    CreatePart(root.transform, PrimitiveType.Sphere, $"Leaf_{leafIdx++}", tip + offset, leafScale, rot, (leafIdx % 2 == 0) ? matLeaf2 : matLeaf1);
                }
            }
        }

        private static Texture2D CreateBriefingDashboardTexture()
        {
            const int W = 1024;
            const int H = 512;
            Texture2D tex = new Texture2D(W, H, TextureFormat.RGBA32, mipChain: false);
            tex.wrapMode = TextureWrapMode.Clamp;

            // Soft, warm editorial ivory-parchment board matching the cozy daylight office & parchment UI!
            Color bgTop      = new Color(0.945f, 0.925f, 0.885f, 1f); // warm soft cream
            Color bgBot      = new Color(0.905f, 0.880f, 0.835f, 1f); // gentle sand gradient
            Color cardBg     = new Color(0.972f, 0.960f, 0.935f, 1f); // crisp warm ivory card
            Color cardBorder = new Color(0.78f,  0.74f,  0.67f,  1f); // soft warm stone border
            Color gridCol    = new Color(0.86f,  0.83f,  0.77f,  1f);
            Color sageTeal   = new Color(0.28f,  0.52f,  0.52f,  1f); // calm muted sage-teal
            Color slateBlue  = new Color(0.32f,  0.48f,  0.62f,  1f); // soft dusty slate blue
            Color warmOchre  = new Color(0.76f,  0.58f,  0.32f,  1f); // warm honey ochre
            Color softTaupe  = new Color(0.46f,  0.43f,  0.39f,  1f);
            Color deepLine   = new Color(0.24f,  0.38f,  0.48f,  1f);

            Color[] px = new Color[W * H];

            // 1. Warm airy editorial background
            for (int y = 0; y < H; y++)
            {
                float ty = (float)y / (H - 1);
                Color rowCol = Color.Lerp(bgBot, bgTop, ty);
                for (int x = 0; x < W; x++) px[y * W + x] = rowCol;
            }

            // NOTE: Unity's Cube -Z face maps v=0 to TOP and v=1 to BOTTOM when viewed from -Z -> flip Y when writing!
            void SetPx(int x, int yUp, Color col, float alpha = 1f)
            {
                if (x < 0 || x >= W || yUp < 0 || yUp >= H) return;
                int yTex = (H - 1) - yUp; // upright on Cube -Z face!
                int idx = yTex * W + x;
                px[idx] = alpha >= 0.999f ? col : Color.Lerp(px[idx], col, alpha);
            }

            void FillRect(int x0, int y0, int x1, int y1, Color col, float alpha = 1f)
            {
                int ax0 = Mathf.Clamp(x0, 0, W - 1), ax1 = Mathf.Clamp(x1, 0, W - 1);
                int ay0 = Mathf.Clamp(y0, 0, H - 1), ay1 = Mathf.Clamp(y1, 0, H - 1);
                for (int y = ay0; y <= ay1; y++)
                    for (int x = ax0; x <= ax1; x++)
                        SetPx(x, y, col, alpha);
            }

            void DrawCard(int x0, int y0, int x1, int y1)
            {
                FillRect(x0, y0, x1, y1, cardBg, 0.96f);
                FillRect(x0, y1 - 1, x1, y1, cardBorder);
                FillRect(x0, y0, x1, y0 + 1, cardBorder);
                FillRect(x0, y0, x0 + 1, y1, cardBorder);
                FillRect(x1 - 1, y0, x1, y1, cardBorder);
            }

            void DrawCircle(float cx, float cy, float r, Color col, float alpha = 1f)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r - 2));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + r + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r - 2));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + r + 2));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        if (d < r + 1.2f)
                        {
                            float a = Mathf.Clamp01((r + 1.2f - d) / 1.4f) * alpha;
                            SetPx(x, y, col, a);
                        }
                    }
                }
            }

            void DrawRing(float cx, float cy, float rOut, float rIn, float startDeg, float sweepDeg, Color col)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - rOut - 2));
                int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + rOut + 2));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - rOut - 2));
                int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + rOut + 2));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = x - cx, dy = y - cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        if (d >= rIn - 1f && d <= rOut + 1f)
                        {
                            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                            float rel = (ang - startDeg + 720f) % 360f;
                            if (rel <= sweepDeg)
                            {
                                float edge = Mathf.Clamp01(Mathf.Min(d - (rIn - 1f), (rOut + 1f) - d));
                                SetPx(x, y, col, edge);
                            }
                        }
                    }
                }
            }

            void DrawLine(float x0, float y0, float x1, float y1, float thick, Color col, float alpha = 1f)
            {
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(x0, x1) - thick - 2));
                int maxX = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(x0, x1) + thick + 2));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - thick - 2));
                int maxY = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + thick + 2));
                float dx = x1 - x0, dy = y1 - y0;
                float lenSq = Mathf.Max(0.001f, dx * dx + dy * dy);
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float t = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / lenSq);
                        float px0 = x0 + t * dx, py0 = y0 + t * dy;
                        float d = Mathf.Sqrt((x - px0) * (x - px0) + (y - py0) * (y - py0));
                        if (d < thick + 1.2f)
                        {
                            float a = Mathf.Clamp01((thick + 1.2f - d) / 1.4f) * alpha;
                            SetPx(x, y, col, a);
                        }
                    }
                }
            }

            // 2. Quiet minimal top header bar (cleanly below top HUD)
            FillRect(46, 398, 978, 416, new Color(0.87f, 0.84f, 0.78f, 1f));
            FillRect(46, 398, 978, 400, warmOchre, 0.75f);
            DrawCircle(64f, 407f, 5f, sageTeal);
            FillRect(80, 404, 240, 410, softTaupe, 0.65f);
            FillRect(830, 404, 962, 410, slateBlue, 0.65f);

            // 3. Left Main Card: Upright Soft Editorial Bar + Trend Curve (bottom=92, grows UP!)
            DrawCard(46, 46, 622, 382);
            FillRect(68, 352, 245, 359, softTaupe, 0.70f);
            FillRect(68, 338, 155, 343, sageTeal, 0.60f);

            for (int g = 0; g < 5; g++)
            {
                int gy = 92 + g * 52;
                for (int x = 76; x < 592; x += 14)
                    FillRect(x, gy, x + 6, gy + 1, gridCol, 0.85f);
            }

            float[] barVals = { 0.24f, 0.34f, 0.30f, 0.46f, 0.60f, 0.74f, 0.88f };
            Vector2[] pts = new Vector2[barVals.Length];
            for (int i = 0; i < barVals.Length; i++)
            {
                int bx = 94 + i * 71;
                int bw = 36;
                int bh = Mathf.RoundToInt(barVals[i] * 204f);
                Color bCol = i == 6 ? warmOchre : Color.Lerp(sageTeal, slateBlue, i / 5f);
                for (int y = 92; y <= 92 + bh; y++)
                {
                    float frac = (float)(y - 92) / Mathf.Max(1, bh);
                    Color grad = Color.Lerp(Color.Lerp(bCol, cardBg, 0.38f), bCol, frac);
                    FillRect(bx, y, bx + bw, y, grad, 0.88f);
                }
                pts[i] = new Vector2(bx + bw * 0.5f, 92 + bh + 15f);
            }

            for (int i = 0; i < pts.Length - 1; i++)
            {
                DrawLine(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y, 2.2f, deepLine, 0.90f);
            }
            for (int i = 0; i < pts.Length; i++)
            {
                Color nodeCol = i == pts.Length - 1 ? warmOchre : deepLine;
                DrawCircle(pts[i].x, pts[i].y, 5.2f, nodeCol, 0.95f);
                DrawCircle(pts[i].x, pts[i].y, 2.5f, cardBg, 0.95f);
            }

            // 4. Right Column: 2 Soft Editorial Summary Cards
            DrawCard(646, 218, 978, 382);
            FillRect(668, 352, 820, 359, softTaupe, 0.70f);
            DrawRing(732f, 286f, 46f, 34f, 0f, 360f, gridCol);
            DrawRing(732f, 286f, 46f, 34f, -90f, 240f, sageTeal);
            DrawRing(732f, 286f, 46f, 34f, 150f, 75f, warmOchre);
            FillRect(802, 310, 952, 319, sageTeal, 0.82f);
            FillRect(802, 292, 916, 298, softTaupe, 0.45f);
            FillRect(802, 264, 940, 273, warmOchre, 0.82f);
            FillRect(802, 246, 892, 252, softTaupe, 0.45f);

            DrawCard(646, 46, 978, 200);
            FillRect(668, 170, 845, 177, softTaupe, 0.70f);
            float[] fills = { 0.84f, 0.62f, 0.90f, 0.48f };
            Color[] fCols = { sageTeal, slateBlue, warmOchre, new Color(0.52f, 0.58f, 0.52f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                int ry = 138 - i * 26;
                FillRect(668, ry, 954, ry + 10, gridCol, 0.90f);
                FillRect(668, ry, 668 + Mathf.RoundToInt(286f * fills[i]), ry + 10, fCols[i], 0.88f);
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
            if (col != null) SafeDestroy(col);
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
