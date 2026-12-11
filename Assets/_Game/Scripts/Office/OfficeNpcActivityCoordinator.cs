using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    public class OfficeNpcActivityCoordinator : MonoBehaviour
    {
        public sealed class Seat
        {
            public Vector3 Position, Facing, Approach;
            public float Height = 0.46f;
            public HallwayWalker Owner;
            public bool Arrived;
        }
        public static OfficeNpcActivityCoordinator Instance { get; private set; }
        private readonly List<HallwayWalker> workers = new List<HallwayWalker>();
        private readonly Seat[] seats = new Seat[4];
        private readonly Transform[] chairTransforms = new Transform[4];
        private readonly Vector3[] chairSeatCenters = new Vector3[4];
        private readonly Vector3[] chairFrontAxes = new Vector3[4];
        public static bool TryMeasureChair(Transform chair, out Vector3 localCenter, out Vector3 localFront)
        {
            localCenter=new Vector3(0f,.46f,0f);localFront=Vector3.right;
            var filter=chair.GetComponentInChildren<MeshFilter>(true);
            if(filter==null || filter.sharedMesh==null || !filter.sharedMesh.isReadable)return false;
            var mesh=filter.sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;
            var areas=new Dictionary<int,float>();var centers=new Dictionary<int,Vector3>();
            float minimum=mesh.bounds.min.y,height=mesh.bounds.size.y;
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector3 a=vertices[triangles[i]],b=vertices[triangles[i+1]],c=vertices[triangles[i+2]];
                Vector3 cross=Vector3.Cross(b-a,c-a);
                float y=(a.y+b.y+c.y)/3f;
                if(cross.sqrMagnitude<1e-10f || cross.normalized.y<.95f || y<minimum+height*.25f || y>minimum+height*.73f)continue;
                if(Mathf.Max(a.y,Mathf.Max(b.y,c.y))-Mathf.Min(a.y,Mathf.Min(b.y,c.y))>.004f)continue;
                int plane=Mathf.RoundToInt(y*1000f);float area=cross.magnitude*.5f;
                if(!areas.ContainsKey(plane)){areas[plane]=0f;centers[plane]=Vector3.zero;}
                areas[plane]+=area;centers[plane]+=(a+b+c)/3f*area;
            }
            int best=0;float largest=0f;
            foreach(var entry in areas)if(entry.Value>largest){best=entry.Key;largest=entry.Value;}
            if(largest<=0f)return false;
            Vector3 cushion=Vector3.zero;float cushionArea=0f;
            float planeHeight=best/1000f;
            for(int i=0;i<triangles.Length;i+=3)
            {
                Vector3 a=vertices[triangles[i]],b=vertices[triangles[i+1]],c=vertices[triangles[i+2]];
                Vector3 cross=Vector3.Cross(b-a,c-a),center=(a+b+c)/3f;
                if(cross.sqrMagnitude<1e-10f || cross.normalized.y<.5f || center.y<planeHeight-.01f || center.y>planeHeight+.055f)continue;
                float area=cross.y*.5f;cushion+=center*area;cushionArea+=area;
            }
            cushion=cushionArea>0f?cushion/cushionArea:centers[best]/largest;
            Vector3 back=Vector3.zero;int count=0;
            foreach(var vertex in vertices)if(vertex.y>minimum+height*.77f){back+=vertex;count++;}
            if(count==0)return false;back/=count;
            localCenter=chair.InverseTransformPoint(filter.transform.TransformPoint(cushion));
            Vector3 front=chair.InverseTransformVector(filter.transform.TransformVector(cushion-back));front.y=0f;
            if(front.sqrMagnitude<.0001f)return false;
            localFront=front.normalized;return true;
        }

        private bool layoutReady;
        private float meetingDeadline, meetingEnd, nextMeeting, nextVending;
        [SerializeField, Range(0f,1f)] private float meetingProbability=0.40f;
        [SerializeField, Range(0f,1f)] private float vendingProbability=0.20f;
        private HallwayWalker vendingOwner;
        private Transform vending;
        public Vector3 VendingPoint { get; private set; }
        public Vector3 VendingLook { get; private set; }
        public Vector3 VendingPickup { get; private set; }
        /// <summary>Day 4 uses Meeting Room 505 for the briefing, the report and Vito: no coworker meetings meanwhile.</summary>
        public static bool MeetingRoomReserved;
        public bool RoomAvailable=> !MeetingRoomReserved && DirectorFerretti3D.Instance != null && DirectorFerretti3D.Instance.HasLeftMeetingRoom;

        public static OfficeNpcActivityCoordinator Ensure()
        {
            if(Instance!=null) return Instance;
            var go=new GameObject("OfficeNpcActivities");
            return go.AddComponent<OfficeNpcActivityCoordinator>();
        }
        private void Awake()
        {
            if(Instance!=null && Instance!=this){Destroy(gameObject);return;}
            Instance=this;
            for(int i=0;i<4;i++)
            {
                var chair=GameObject.Find("Across_Chair"+(i+1));
                if(chair==null) continue;
                chairTransforms[i]=chair.transform;
                TryMeasureChair(chair.transform,out chairSeatCenters[i],out chairFrontAxes[i]);
                Vector3 position=chair.transform.position; position.y=0f;
                Vector3 facing=new Vector3(0.55f,0f,8.25f)-position; facing.y=0f; facing.Normalize();
                seats[i]=new Seat{Position=position,Facing=facing,Approach=position+Vector3.left*.57f};
            }
            var machine=GameObject.Find("Corr_VendingMachine");
            if(machine!=null)
            {
                vending=machine.transform;
                Bounds bounds=new Bounds(vending.position,Vector3.zero);
                foreach(var r in machine.GetComponentsInChildren<Renderer>(true)) bounds.Encapsulate(r.bounds);
                VendingPoint=new Vector3(bounds.center.x,0f,bounds.min.z-.45f);
                VendingLook=new Vector3(bounds.center.x+.22f,1.28f,bounds.min.z);
                VendingPickup=new Vector3(bounds.center.x-.14f,.26f,bounds.min.z);
                foreach(var renderer in machine.GetComponentsInChildren<Renderer>(true))
                    if(renderer.name.ToLowerInvariant().Contains("_flap"))VendingPickup=renderer.bounds.center+Vector3.up*.03f+Vector3.back*.025f;
            }
            nextMeeting=Time.time+35f;
        }
        private void Start()
        {
            foreach(string suffix in new[]{"C","D"})
            {
                string objectName="HallwayCoworker_"+suffix;
                if(GameObject.Find(objectName)!=null)continue;
                var go=new GameObject(objectName);
                var original=GameObject.Find("HallwayCoworker_A");
                if(original!=null)go.transform.SetParent(original.transform.parent,false);
                go.transform.position=new Vector3(-6.4f,0f,5f);
                var worker=go.AddComponent<HallwayWalker>();
                worker.ConfigureProfile(suffix=="C"?2:3);
                worker.Configure(null,null,null,null,suffix=="C"?58f:78f,5f);
            }
        }
        public void Register(HallwayWalker worker){if(!workers.Contains(worker))workers.Add(worker);}
        public void Unregister(HallwayWalker worker){workers.Remove(worker);ReleaseSeat(worker);ReleaseVending(worker);}

        private static readonly Vector3[] LayoutPositions = { new Vector3(-.75f,0f,8.25f), new Vector3(1.85f,0f,8.25f), new Vector3(-.05f,0f,9.04f), new Vector3(1.15f,0f,9.04f) };
        private static readonly Vector3[] LayoutFacing = { Vector3.right, Vector3.left, Vector3.back, Vector3.back };

        /// <summary>Places Across_Chair1..4 around the table, oriented by their measured cushion/front axis.</summary>
        public static void ApplyMeetingChairLayout()
        {
            for(int i=0;i<4;i++)
            {
                var chair=GameObject.Find("Across_Chair"+(i+1));
                if(chair==null)continue;
                Vector3 local,front;
                TryMeasureChair(chair.transform,out local,out front);
                chair.transform.position=LayoutPositions[i];
                chair.transform.rotation=Quaternion.LookRotation(LayoutFacing[i])*Quaternion.Inverse(Quaternion.LookRotation(front));
            }
        }

        private void PrepareMeetingLayout()
        {
            Vector3[] positions = LayoutPositions;
            Vector3[] facing = LayoutFacing;
            for(int i=0;i<4;i++)
            {
                if(seats[i]==null||chairTransforms[i]==null)continue;
                chairTransforms[i].position=positions[i];
                chairTransforms[i].rotation=Quaternion.LookRotation(facing[i])*Quaternion.Inverse(Quaternion.LookRotation(chairFrontAxes[i]));
                Vector3 cushion=chairTransforms[i].TransformPoint(chairSeatCenters[i]);
                seats[i].Height=cushion.y;
                cushion.y=positions[i].y;
                seats[i].Position=cushion;seats[i].Facing=facing[i];
                Vector3 side=i<2?Vector3.forward:(i==2?Vector3.left:Vector3.right);
                seats[i].Approach=cushion+side*.60f;
            }
            layoutReady=true;
        }

        private void Update()
        {
            if(!RoomAvailable)return;
            if(!layoutReady)PrepareMeetingLayout();
            int members=0,arrived=0;
            foreach(var seat in seats)if(seat!=null && seat.Owner!=null){members++;if(seat.Arrived)arrived++;}
            if(members>0)
            {
                if(meetingEnd==0f && arrived>=2)meetingEnd=Time.time+Random.Range(35f,75f);
                else if(meetingEnd==0f && Time.time>=meetingDeadline)meetingEnd=Time.time;
                return;
            }
            if(Time.time<nextMeeting)return;
            if(Random.value>meetingProbability){nextMeeting=Time.time+Random.Range(15f,25f);return;}
            var available=new List<HallwayWalker>();
            foreach(var w in workers)if(w!=null && !w.IsTravelling)available.Add(w);
            if(available.Count<2){nextMeeting=Time.time+8f;return;}
            int count=Random.Range(2,Mathf.Min(4,available.Count)+1);
            int assigned=0;
            foreach(var seat in seats)
            {
                if(seat==null || assigned>=count)continue;
                int pick=Random.Range(0,available.Count);
                seat.Owner=available[pick];seat.Arrived=false;available.RemoveAt(pick);assigned++;
            }
            if(assigned<2)
            {
                foreach(var seat in seats)if(seat!=null){seat.Owner=null;seat.Arrived=false;}
                nextMeeting=Time.time+15f;return;
            }
            meetingDeadline=Time.time+55f;meetingEnd=0f;nextMeeting=Time.time+Random.Range(90f,140f);
        }
        public Seat GetSeat(HallwayWalker worker)
        {foreach(var seat in seats)if(seat!=null && seat.Owner==worker)return seat;return null;}
        public bool MeetingFinished => meetingEnd>0f && Time.time>=meetingEnd;
        public bool IsSpeaker(HallwayWalker worker)
        {
            int count=0;foreach(var seat in seats)if(seat!=null && seat.Arrived && seat.Owner!=null)count++;
            if(count==0)return false;
            int chosen=(int)(Time.time/7f)%count;
            foreach(var seat in seats)if(seat!=null && seat.Arrived && seat.Owner!=null){if(chosen--==0)return seat.Owner==worker;}
            return false;
        }
        public void ReleaseSeat(HallwayWalker worker)
        {foreach(var seat in seats)if(seat!=null && seat.Owner==worker){seat.Owner=null;seat.Arrived=false;}}
        public bool TryReserveVending(HallwayWalker worker)
        {
            if(vending==null||Time.time<nextVending||vendingOwner!=null||Random.value>vendingProbability)return false;
            vendingOwner=worker;return true;
        }
        public void ReleaseVending(HallwayWalker worker)
        {if(vendingOwner==worker){vendingOwner=null;nextVending=Time.time+Random.Range(25f,55f);}}
private void OnDestroy(){if(Instance==this)Instance=null;}
    }
}
