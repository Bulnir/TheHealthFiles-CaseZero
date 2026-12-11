using System;
using System.Collections;
using UnityEngine;

namespace HealthFiles.WP4
{
    /// <summary>
    /// WP4, Day 2 (Screenplay 2.3 and 2.7): Sofia Romano comes to Room 504 in person.
    /// A 3D Sofia (denim shirt, gym bag) walks down the corridor, the glass door swings open, she crosses the room
    /// and stops across the desk, facing the player. Only then does her dialogue panel open (onAtDesk).
    /// Leave() walks her back out through the door.
    ///
    /// Built by code with the same OfficeHumanModelBuilder as Ferretti and the office walkers (no scene edits).
    /// Without the 3D office (the WP4 test scene) Arrive simply runs its callback at once.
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
            GameObject go = new GameObject("WP4_SofiaVisitor3D");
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
            // She keeps looking at you, with small impatient head moves (ten minutes before spin class).
            rig.Head.localRotation = Quaternion.Euler(-3f + Mathf.Sin(idleTime * 1.7f) * 2f, Mathf.Sin(idleTime * 0.6f) * 8f, 0f);
        }

        // ------------------------------------------------------------------ the model

        private void BuildIfNeeded()
        {
            if (rig != null) return;
            body = new GameObject("SofiaRomano3D").transform;
            body.SetParent(transform, false);
            rig = OfficeHumanModelBuilder.Build(body, true, 1.67f, 1);

            // Her portrait: blue denim shirt, dark jeans, dark brown hair.
            Tint(1, new Color(0.34f, 0.47f, 0.62f));  // denim shirt (the blazer mesh)
            Tint(3, new Color(0.62f, 0.71f, 0.82f));  // lighter inner shirt
            Tint(2, new Color(0.14f, 0.17f, 0.24f));  // dark jeans
            Tint(5, new Color(0.20f, 0.13f, 0.09f));  // hair

            // Gym bag on her right side (she is on her way to spin class).
            Transform bag = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            bag.name = "GymBag";
            Destroy(bag.GetComponent<Collider>());
            bag.SetParent(rig.Hips, false);
            bag.localPosition = new Vector3(0.24f, 0.02f, -0.02f);
            bag.localScale = new Vector3(0.16f, 0.24f, 0.42f);
            Material bagMat = NewMat(new Color(0.15f, 0.15f, 0.17f));
            bag.GetComponent<MeshRenderer>().sharedMaterial = bagMat;
            rig.Assets.Add(bagMat);

            Transform strap = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            strap.name = "GymBagStrap";
            Destroy(strap.GetComponent<Collider>());
            strap.SetParent(rig.Hips, false);
            strap.localPosition = new Vector3(0.05f, 0.33f, 0.0f);
            strap.localRotation = Quaternion.Euler(0f, 0f, -38f);
            strap.localScale = new Vector3(0.035f, 0.62f, 0.02f);
            Material strapMat = NewMat(new Color(0.75f, 0.30f, 0.38f)); // pink strap
            strap.GetComponent<MeshRenderer>().sharedMaterial = strapMat;
            rig.Assets.Add(strapMat);

            rig.Visual.gameObject.SetActive(false);
        }

        /// <summary>0 skin, 1 jacket, 2 trousers, 3 shirt, 4 shoes, 5 hair (OfficeHumanModelBuilder order).</summary>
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
