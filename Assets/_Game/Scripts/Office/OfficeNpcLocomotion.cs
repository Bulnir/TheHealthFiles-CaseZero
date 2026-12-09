using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    public class OfficeNpcLocomotion : MonoBehaviour
    {
        public sealed class Doorway
        {
            public Transform Pivot;
            public Vector3 Inside, Threshold, Hall;
            public float OpenAngle;
            public OfficeNpcLocomotion Owner;
            public float AvailableAfter;
            public Vector3 WaitingPoint => Mathf.Abs(Threshold.x)>5f ? new Vector3(Mathf.Sign(Threshold.x)*4.4f,0f,4.45f) : Hall+Vector3.left*.5f;
            private float angle;
            public bool Used;
            public bool IsOpen => Mathf.Abs(Mathf.DeltaAngle(angle, OpenAngle)) < 4f;
            public void Tick(float dt)
            {
                if (Pivot == null || !Used) return;
                angle = Pivot.localEulerAngles.y;
                angle = Mathf.MoveTowardsAngle(angle, Owner != null ? OpenAngle : 0f, dt * 150f);
                Pivot.localRotation= Quaternion.Euler(0f, angle, 0f);
            }
        }

        private static readonly List<OfficeNpcLocomotion> units = new List<OfficeNpcLocomotion>();
        private static Doorway[] doors;
        private static int doorFrame = -1;
        private static float nextAmbient;
        public float Speed { get; private set; }
        public bool Travelling { get; set; }
        public bool StationaryObstacle { get; set; }
        public int Priority { get; set; } = 20;
        public Vector3 Heading { get; private set; }
        public float LastDistance { get; private set; }
        private Doorway reserved;
        private int EffectivePriority => reserved!=null && reserved.Owner==this ? -100 : Priority;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { units.Clear(); doors = null; nextAmbient = 0f; doorFrame = -1; }
        private void OnEnable() { if (!units.Contains(this)) units.Add(this); }
        private void OnDisable() { units.Remove(this); ReleaseDoor(); Travelling = false; Speed = 0f; }

        public static bool CanStartAmbient => Time.time >= nextAmbient;
        public static void ReserveAmbient(float delay) { nextAmbient = Time.time + delay; }

        public static Doorway[] GetDoors()
        {
            if (doors != null && doors[0].Pivot != null) return doors;
            doors = new Doorway[3];
            doors[0] = EndDoor("Corridor_EndDoorL", -1f);
            doors[1] = EndDoor("Corridor_EndDoorR", 1f);
            doors[2] = new Doorway { Inside = new Vector3(-1.65f,0f,7.25f), Threshold = new Vector3(-1.65f,0f,6.48f), Hall = new Vector3(-1.65f,0f,5f), OpenAngle = -85f };
            return doors;
        }

        private static Doorway EndDoor(string name, float side)
        {
            GameObject leaf = GameObject.Find(name);
            var door = new Doorway { Inside = new Vector3(side * 5.95f,0f,5f), Threshold = new Vector3(side * 5.5f,0f,5f), Hall = new Vector3(side * 4.85f,0f,5f), OpenAngle = side * 90f };
            if (leaf == null) return door;
            Transform pivot = leaf.transform.parent;
            if (pivot == null || pivot.name != name + "_Hinge")
            {
                var go = new GameObject(name + "_Hinge");
                go.transform.SetParent(leaf.transform.parent,false);
                go.transform.position = new Vector3(side * 5.5f,0f,4.45f);
                pivot = go.transform; leaf.transform.SetParent(pivot,true);
            }
            door.Pivot = pivot;
            return door;
        }

        public bool ClaimDoor(Doorway door)
        {
            if (door == null || door.Pivot == null) return false;
            if (door.Owner != null && door.Owner != this) return false;
            if (door.Owner == null && Time.time < door.AvailableAfter) return false;
            if (reserved != null && reserved != door) ReleaseDoor();
            reserved = door; door.Owner = this; door.Used = true; return true;
        }
        public void ReleaseDoor()
        {
            if (reserved != null && reserved.Owner == this)
            {
                reserved.Owner = null;
                reserved.AvailableAfter = Time.time + .75f;
            }
            reserved = null;
        }

        public static void TickDoors(float dt)
        {
            if (doorFrame == Time.frameCount) return;
            doorFrame = Time.frameCount;
            if (doors == null) return;
            var director = DirectorFerretti3D.Instance;
            doors[2].Pivot = director != null ? director.MeetingDoorSwingPivot : null;
            foreach (var door in doors) door?.Tick(dt);
        }

public bool FaceTowards(Vector3 target, float dt)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return true;
            Quaternion wanted = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, wanted, Mathf.Max(0f, dt) * 125f);
            return Quaternion.Angle(transform.rotation, wanted) < 3f;
        }

        public bool MoveTo(Vector3 target, float maximumSpeed, float dt, float stoppingDistance = 0.035f)
        {
            dt = Mathf.Min(dt, .05f);
            Vector3 delta = target - transform.position; delta.y = 0;
            float distance = delta.magnitude;
            Heading = distance > .001f ? delta / distance : transform.forward;
            LastDistance = 0f;
            if (distance <= stoppingDistance + .001f) { Speed = Mathf.MoveTowards(Speed,0f,dt * 2f); return Speed < .03f; }
            float turn = Vector3.Angle(transform.forward,Heading);
            transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(Heading),dt * 125f);
            float desired = Mathf.Min(maximumSpeed,Mathf.Sqrt(2f * 1.8f * Mathf.Max(0f,distance - stoppingDistance)));
            desired *= Mathf.Clamp01((95f-turn) / 70f);
            foreach (var other in units)
            {
                if (other == this || (!other.Travelling && !other.StationaryObstacle) || (!other.StationaryObstacle && other.EffectivePriority > EffectivePriority)) continue;
                Vector3 separation = other.transform.position - transform.position; separation.y = 0;
                if (Vector3.Dot(separation,Heading) < -.1f) continue;
                float clearance = separation.magnitude;
                if (clearance < 1.15f && (other.StationaryObstacle || other.EffectivePriority < EffectivePriority || other.GetInstanceID() < GetInstanceID()))
                    desired *= Mathf.Clamp01((clearance-.60f)/.55f);
            }
            Speed = Mathf.MoveTowards(Speed,desired,dt * (desired < Speed ? 2.5f : 1.7f));
            LastDistance = Mathf.Min(distance-stoppingDistance, Speed * dt);
            transform.position += Heading * Mathf.Max(0f,LastDistance);
            return false;
        }
    }
}
