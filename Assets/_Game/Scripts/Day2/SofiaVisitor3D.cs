using System;
using System.Collections;
using UnityEngine;

namespace HealthFiles.Day2
{
    /// <summary>
    /// Day 2, Day 2 (Screenplay 2.3 and 2.7): Sofia Romano comes to Room 504 in person.
    /// A 3D Sofia (denim jacket, phone, gym bag) walks down the corridor, the glass door swings open, she crosses the room
    /// and stops across the desk, facing the player. Only then does her dialogue panel open (onAtDesk).
    /// Leave() walks her back out through the door.
    ///
    /// Built by code with the same OfficeHumanModelBuilder as Ferretti and the office walkers (no scene edits).
    /// Without the 3D office (the Day 2 test scene) Arrive simply runs its callback at once.
    /// </summary>
    public class SofiaVisitor3D : MonoBehaviour
    {
        public static SofiaVisitor3D Instance { get; private set; }

        /// <summary>True while Sofia stands in Room 504 (or is walking in or out).</summary>
        public static bool IsPresent => Instance != null && Instance.present;

        // Room 504 layout (same numbers as OfficeWorldEnricher and DayTransitionController).
        private static readonly Vector3 CorridorStart = new Vector3(-4.2f, 0f, 4.95f); // down the corridor
        private static readonly Vector3 OutsideDoor   = new Vector3(-1.75f, 0f, 4.85f); // waits here while the door opens
        private static readonly Vector3 InsideDoor    = new Vector3(-1.75f, 0f, 2.95f);
        private static readonly Vector3 AtDesk        = new Vector3(0.55f, 0f, 2.05f);  // across the desk, right of the monitor
        private static readonly Vector3 DeskCamera    = new Vector3(0f, 1.44f, 0.36f);

        private const float WalkSpeed = 1.15f;
        private const float DoorOpenAngle = -80f;
        private const string PauseReason = "sofia_walking";

        private OfficeHumanModelBuilder.Rig rig;
        private Transform body;
        private bool present;
        private bool walking;
        private float idleTime;
        private Coroutine routine;

        // ------------------------------------------------------------------ public entry points

        /// <summary>Sofia walks in and stops at the desk; then onAtDesk runs (open her dialogue panel).</summary>
        public static void Arrive(Action onAtDesk)
        {
            if (!HasOffice())
            {
                onAtDesk?.Invoke();
                return;
            }
            SofiaVisitor3D v = Ensure();
            if (v.present && !v.walking)
            {
                onAtDesk?.Invoke(); // she is already in the room
                return;
            }
            v.Run(v.ArriveRoutine(onAtDesk));
        }

        /// <summary>Sofia walks out of Room 504 (no-op if she is not there).</summary>
        public static void Leave(Action onGone = null)
        {
            if (Instance == null || !Instance.present)
            {
                onGone?.Invoke();
                return;
            }
            Instance.Run(Instance.LeaveRoutine(onGone));
        }

        private static bool HasOffice()
        {
            return CameraViewpointController.Instance != null && OfficeWorldEnricher.Instance != null;
        }

        private static SofiaVisitor3D Ensure()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("Day2_SofiaVisitor3D");
            Instance = go.AddComponent<SofiaVisitor3D>();
            return Instance;
        }

        private void Run(IEnumerator next)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(next);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            rig?.Release();
        }

        // ------------------------------------------------------------------ walking in / out

        private IEnumerator ArriveRoutine(Action onAtDesk)
        {
            BuildIfNeeded();
            present = true;
            walking = true;
            CampaignStateManager.Instance?.PushClockPause(PauseReason);
            CameraViewpointController.Instance?.MoveToViewpoint("Desk"); // look up from wherever the player was

            body.position = CorridorStart;
            body.rotation = Quaternion.LookRotation(Vector3.right);
            rig.Visual.gameObject.SetActive(true);

            yield return WalkTo(OutsideDoor);
            SoundManager.Instance?.Play("drawer_slide", 0.45f);
            yield return SwingDoor(0f, DoorOpenAngle, 0.6f);
            yield return WalkTo(InsideDoor);
            StartCoroutine(SwingDoor(DoorOpenAngle, 0f, 0.8f));
            yield return WalkTo(AtDesk);
            yield return TurnTowards(DeskCamera, 0.35f);

            walking = false;
            CampaignStateManager.Instance?.PopClockPause(PauseReason);
            routine = null;
            onAtDesk?.Invoke();
        }

        private IEnumerator LeaveRoutine(Action onGone)
        {
            walking = true;
            yield return WalkTo(InsideDoor);
            SoundManager.Instance?.Play("drawer_slide", 0.45f);
            yield return SwingDoor(0f, DoorOpenAngle, 0.5f);
            yield return WalkTo(OutsideDoor);
            StartCoroutine(SwingDoor(DoorOpenAngle, 0f, 0.8f));
            yield return WalkTo(CorridorStart);

            rig.Visual.gameObject.SetActive(false);
            walking = false;
            present = false;
            routine = null;
            onGone?.Invoke();
        }

        private IEnumerator WalkTo(Vector3 target)
        {
            target.y = 0f;
            while (true)
            {
                Vector3 to = target - body.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance < 0.03f) break;
                float step = Mathf.Min(distance, WalkSpeed * Time.deltaTime);
                Vector3 dir = to / distance;
                body.position += dir * step;
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                rig.Pose(step, WalkSpeed, Time.deltaTime);
                yield return null;
            }
            body.position = target;
        }

        private IEnumerator TurnTowards(Vector3 point, float seconds)
        {
            Vector3 flat = point - body.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.0001f) yield break;
            Quaternion from = body.rotation, to = Quaternion.LookRotation(flat.normalized);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                body.rotation = Quaternion.Slerp(from, to, t / seconds);
                rig.Pose(0f, 0f, Time.deltaTime);
                yield return null;
            }
            body.rotation = to;
        }

        private static IEnumerator SwingDoor(float fromAngle, float toAngle, float seconds)
        {
            Transform pivot = OfficeWorldEnricher.Instance != null ? OfficeWorldEnricher.Instance.DoorSwingPivot : null;
            if (pivot == null) yield break;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                pivot.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(fromAngle, toAngle, t / seconds), 0f);
                yield return null;
            }
            pivot.localRotation = Quaternion.Euler(0f, toAngle, 0f);
        }

        // ------------------------------------------------------------------ idle at the desk

        private void Update()
        {
            if (!present || walking || rig == null) return;
            idleTime += Time.deltaTime;
            rig.Pose(0f, 0f, Time.deltaTime);
            if (holdingPhone)
            {
                // she holds her phone out across the desk so you can fix the settings with her.
                rig.AimArm(0, body.position + body.forward * 0.62f + Vector3.up * 1.12f - body.right * 0.05f);
                rig.Head.localRotation = Quaternion.Euler(14f, 0f, 0f);
                return;
            }
            // She keeps looking at you, with small impatient head moves (ten minutes before spin class).
            rig.Head.localRotation = Quaternion.Euler(-3f + Mathf.Sin(idleTime * 1.7f) * 2f, Mathf.Sin(idleTime * 0.6f) * 8f, 0f);
        }

        // ------------------------------------------------------------------ in the room all afternoon

        private bool holdingPhone;
        private InteractableObject phoneClick;
        private InteractableObject bodyClick;

        /// <summary>Sofia holds out her phone (clickable "sofia_phone") or puts it away.</summary>
        public static void HoldOutPhone(bool on)
        {
            if (Instance == null || !Instance.present) return;
            Instance.holdingPhone = on;
            if (Instance.phoneClick != null) Instance.phoneClick.SetInteractionEnabled(on);
        }

        /// <summary>Clicking Sofia herself ("sofia_visitor") talks to her. Off while she walks.</summary>
        public static void SetTalkable(bool on)
        {
            if (Instance == null || Instance.bodyClick == null) return;
            Instance.bodyClick.SetInteractionEnabled(on);
        }

        /// <summary>She steps to the window (still in the room) and comes back when you click her.</summary>
        public static void StepToWindow(Action done = null)
        {
            if (Instance == null || !Instance.present) { done?.Invoke(); return; }
            Instance.Run(Instance.WalkAndTurn(WindowSpot, new Vector3(3.4f, 1.4f, 1.6f), done));
        }

        public static void BackToDesk(Action done = null)
        {
            if (Instance == null || !Instance.present) { done?.Invoke(); return; }
            Instance.Run(Instance.WalkAndTurn(AtDesk, DeskCamera, done));
        }

        private static readonly Vector3 WindowSpot = new Vector3(2.35f, 0f, 2.25f);

        private IEnumerator WalkAndTurn(Vector3 to, Vector3 lookAt, Action done)
        {
            walking = true;
            yield return WalkTo(to);
            yield return TurnTowards(lookAt, 0.35f);
            walking = false;
            routine = null;
            done?.Invoke();
        }

        private void AddClickTargets(Transform phone)
        {
            BoxCollider pc = phone.gameObject.AddComponent<BoxCollider>();
            pc.size = new Vector3(2.2f, 1.6f, 6f); // generous: the phone is small at this distance
            phoneClick = phone.gameObject.AddComponent<InteractableObject>();
            phoneClick.interactableId = "sofia_phone";
            phoneClick.displayLabel = "Sofia's phone";
            phoneClick.SetInteractionEnabled(false);

            CapsuleCollider cc = body.gameObject.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.height = 1.7f;
            cc.radius = 0.28f;
            bodyClick = body.gameObject.AddComponent<InteractableObject>();
            bodyClick.interactableId = "sofia_visitor";
            bodyClick.displayLabel = "Sofia Romano";
            bodyClick.SetInteractionEnabled(false);
        }

        // ------------------------------------------------------------------ the model

        private void BuildIfNeeded()
        {
            if (rig != null) return;
            body = new GameObject("SofiaRomano3D").transform;
            body.SetParent(transform, false);
            // Variant 3 = shoulder-length bob with a side part (the builder's softest hairstyle).
            rig = OfficeHumanModelBuilder.Build(body, true, 1.66f, 3);

            // Sofia is 29, a yoga teacher on her way to spin class: no office blazer.
            // Rig materials: 0 skin, 1 jacket, 2 trousers, 3 shirt, 4 shoes, 5 (unused), 6 face, 7 hair, 8 prop.
            Tint(1, new Color(0.36f, 0.50f, 0.68f));  // light denim jacket (her portrait)
            Tint(3, new Color(0.97f, 0.96f, 0.94f));  // white T-shirt under it
            Tint(2, new Color(0.11f, 0.11f, 0.13f));  // black leggings
            Tint(4, new Color(0.94f, 0.94f, 0.96f));  // white sneakers
            Tint(7, new Color(0.72f, 0.58f, 0.52f));  // warmer, darker brown hair

            // The office props (folder, coffee cup) are not hers: a phone in her hand instead.
            HideChild(rig.Visual, "CaseFolder");
            HideChild(rig.Visual, "CoffeeCup");

            Material dark = NewMat(new Color(0.08f, 0.08f, 0.10f));
            Material pink = NewMat(new Color(0.86f, 0.42f, 0.55f));
            rig.Assets.Add(dark);
            rig.Assets.Add(pink);

            Transform phone = Part(PrimitiveType.Cube, "Phone", rig.Elbows[0], new Vector3(0f, -0.30f, 0.045f),
                                   Quaternion.identity, new Vector3(0.07f, 0.135f, 0.012f), pink); // pink phone case
            Part(PrimitiveType.Cube, "PhoneScreen", phone, new Vector3(0f, 0f, 0.6f),
                 Quaternion.identity, new Vector3(0.85f, 0.9f, 0.4f), dark);
            AddClickTargets(phone);

            // Gym backpack worn on her back (attached to Torso so it stays on her shoulders while walking).
            Part(PrimitiveType.Cube, "GymBackpack", rig.Torso, new Vector3(0f, 0.25f, -0.165f),
                 Quaternion.identity, new Vector3(0.24f, 0.34f, 0.13f), dark);
            Part(PrimitiveType.Cube, "GymBackpackPocket", rig.Torso, new Vector3(0f, 0.18f, -0.235f),
                 Quaternion.identity, new Vector3(0.19f, 0.15f, 0.03f), pink);
            Part(PrimitiveType.Cube, "GymStrapTopL", rig.Torso, new Vector3(-0.115f, 0.435f, -0.02f),
                 Quaternion.identity, new Vector3(0.034f, 0.025f, 0.22f), pink);
            Part(PrimitiveType.Cube, "GymStrapTopR", rig.Torso, new Vector3(0.115f, 0.435f, -0.02f),
                 Quaternion.identity, new Vector3(0.034f, 0.025f, 0.22f), pink);
            Part(PrimitiveType.Cube, "GymStrapFrontL", rig.Torso, new Vector3(-0.115f, 0.27f, 0.088f),
                 Quaternion.identity, new Vector3(0.034f, 0.32f, 0.018f), dark);
            Part(PrimitiveType.Cube, "GymStrapFrontR", rig.Torso, new Vector3(0.115f, 0.27f, 0.088f),
                 Quaternion.identity, new Vector3(0.034f, 0.32f, 0.018f), dark);

            rig.Visual.gameObject.SetActive(false);
        }

        private static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPos,
                                      Quaternion localRot, Vector3 scale, Material material)
        {
            Transform t = GameObject.CreatePrimitive(type).transform;
            t.name = name;
            Destroy(t.GetComponent<Collider>());
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = localRot;
            t.localScale = scale;
            t.GetComponent<MeshRenderer>().sharedMaterial = material;
            return t;
        }

        private static void HideChild(Transform root, string childName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == childName) t.gameObject.SetActive(false);
        }

        /// <summary>Recolours one rig material (index in creation order, see BuildIfNeeded).</summary>
        private void Tint(int materialIndex, Color color)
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

        private static Material NewMat(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material m = new Material(shader);
            m.SetColor("_BaseColor", color);
            m.color = color;
            m.SetFloat("_Smoothness", 0.15f);
            return m;
        }
    }
}
