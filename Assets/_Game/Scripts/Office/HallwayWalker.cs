using UnityEngine;

namespace HealthFiles
{
    public class HallwayWalker : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 1.25f;
        [SerializeField] private float minX = -5.2f;
        [SerializeField] private float maxX = 5.2f;
        [SerializeField] private float corridorZ = 4.95f;
        [SerializeField] private float initialDelay = 6f;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [Header("Background office traffic")]
        [SerializeField] private Vector2 roomWaitSeconds = new Vector2(35f,85f);
        [SerializeField] private Vector2 officeGapSeconds = new Vector2(12f,20f);

        [SerializeField] private int appearanceProfile=-1;
        private enum TripState { InRoom,OpeningSource,Leaving,Crossing,OpeningTarget,Entering,ToSeat,AlignSeat,Sitting,Seated,Standing,FromSeat,ToVending,UsingVending }
        private TripState state;
        private OfficeHumanModelBuilder.Rig rig;
        private OfficeNpcLocomotion movement;
        private OfficeNpcActivityCoordinator activities;
        private OfficeNpcLocomotion.Doorway[] doors;
        private OfficeNpcLocomotion.Doorway source,destination;
        private OfficeNpcActivityCoordinator.Seat seat;
        private readonly Vector3[] route=new Vector3[8];
        private int routeIndex,routeCount,room;
        private float waitTimer,tripSpeed,poseTime,snackTimer;
        private bool vendingTrip;
        public bool IsTravelling=>state!=TripState.InRoom;
        public float HumanHeight=>rig!=null?rig.Height:0f;
        public void Configure(Transform lLeg,Transform rLeg,Transform lArm,Transform rArm,float startDelay,float zPos)
        {leftLeg=lLeg;rightLeg=rLeg;leftArm=lArm;rightArm=rArm;initialDelay=startDelay;corridorZ=zPos;}
        public void ConfigureProfile(int profile){appearanceProfile=Mathf.Clamp(profile,0,3);}
        private void Awake()
        {
            movement=GetComponent<OfficeNpcLocomotion>();
            if(movement==null)movement=gameObject.AddComponent<OfficeNpcLocomotion>();
            for(int i=0;i<transform.childCount;i++)transform.GetChild(i).gameObject.SetActive(false);
        }
        private void Start()
        {
            if(appearanceProfile<0)appearanceProfile=name.EndsWith("_D")?3:name.EndsWith("_C")?2:name.EndsWith("_B")?1:0;
            bool female=appearanceProfile==1||appearanceProfile==3;
            float height=appearanceProfile==2?1.82f:appearanceProfile==3?1.64f:female?1.68f:1.78f;
            rig=OfficeHumanModelBuilder.Build(transform,female,height,appearanceProfile);
            movement.Priority=20+appearanceProfile*5;
            room=appearanceProfile%2;rig.Visual.gameObject.SetActive(false);
            doors=OfficeNpcLocomotion.GetDoors();
            activities=OfficeNpcActivityCoordinator.Ensure();activities.Register(this);
            waitTimer=Mathf.Max(initialDelay,12f);
        }
        private void OnDisable()
        {
            if(movement!=null){movement.Travelling=false;movement.ReleaseDoor();}
            if(activities!=null)activities.Unregister(this);
            if(rig!=null){rig.ParkMeetingProps(false,Vector3.zero);rig.ShowSnack(false);rig.Visual.gameObject.SetActive(false);}
            seat=null;vendingTrip=false;
            state=TripState.InRoom;waitTimer=roomWaitSeconds.x;
        }
        private void OnEnable(){if(activities!=null)activities.Register(this);}
        private void LateUpdate(){if(rig!=null&&rig.Visual.gameObject.activeInHierarchy)rig.StabilizeHeldProps();}
        private void OnDestroy(){rig?.Release();}
        private void Update()
        {
            if(rig==null||activities==null)return;
            float dt=Time.deltaTime;OfficeNpcLocomotion.TickDoors(dt);
            movement.StationaryObstacle=rig.Visual.gameObject.activeSelf && (state==TripState.OpeningTarget || state==TripState.OpeningSource || state==TripState.UsingVending);
            if(snackTimer>0f){snackTimer-=dt;if(snackTimer<=0f)rig.ShowSnack(false);}
            if(state==TripState.InRoom)
            {
                waitTimer-=dt;
                if((waitTimer<=0f||activities.GetSeat(this)!=null)&&OfficeNpcLocomotion.CanStartAmbient)TryStartTrip();
                return;
            }
            if(state==TripState.OpeningSource)
            {
                bool facing=movement.FaceTowards(source.Threshold,dt);
                if(!facing)return;
                if(!movement.ClaimDoor(source)||!source.IsOpen)return;
                rig.Visual.gameObject.SetActive(true);SetRoute(source.Threshold,source.Hall);state=TripState.Leaving;
            }
            if(state==TripState.OpeningTarget)
            {
                rig.Pose(0f,0f,dt);
                bool facing=movement.FaceTowards(destination.Threshold,dt);
                if(!facing)return;
                if(!movement.ClaimDoor(destination)||!destination.IsOpen)return;
                SetRoute(destination.Threshold,destination.Inside);state=TripState.Entering;
            }
            if(state==TripState.AlignSeat)
            {
                movement.Travelling=false;
                rig.Pose(0f,0f,dt);
                if(!movement.FaceTowards(transform.position+seat.Facing*2f,dt))return;
                transform.rotation=Quaternion.LookRotation(seat.Facing);
                poseTime=0f;state=TripState.Sitting;
                return;
            }
            if(state==TripState.Sitting||state==TripState.Standing)
            {
                transform.rotation=Quaternion.LookRotation(seat.Facing);
                poseTime+=dt;float u=Mathf.Clamp01(poseTime/1.15f);
                float seated=state==TripState.Sitting?u:1f-u;
                transform.position=Vector3.Lerp(seat.Approach,seat.Position,seated);
                rig.PoseSeated(seated,seat.Height,false,Time.time);
                if(u>=1f)
                {
                    if(state==TripState.Sitting)
                    {
                        seat.Arrived=true;state=TripState.Seated;
                        Vector3 tablePoint=seat.Position+seat.Facing*.42f+Vector3.up*.77f;tablePoint.x=Mathf.Clamp(tablePoint.x,-.26f,1.36f);
                        rig.ParkMeetingProps(true,tablePoint);
                    }
                    else{rig.ParkMeetingProps(false,Vector3.zero);BuildRoomRoute(false);state=TripState.FromSeat;}
                }
                return;
            }
            if(state==TripState.Seated)
            {
                transform.position=seat.Position;
                transform.rotation=Quaternion.LookRotation(seat.Facing);
                bool speaking=activities.IsSpeaker(this);
                rig.PoseSeated(1f,seat.Height,speaking,Time.time+appearanceProfile*.8f);
                Vector3 hands=seat.Position+seat.Facing*.42f+Vector3.up*.80f;
                hands.x=Mathf.Clamp(hands.x,-.26f,1.36f);
                rig.AimArm(0,hands-transform.right*.13f);
                rig.AimArm(1,hands+transform.right*.13f+Vector3.up*(speaking?Mathf.Abs(Mathf.Sin(Time.time*2f))*.04f:0f));
                if(activities.MeetingFinished||!activities.RoomAvailable)
                {
                    rig.ParkMeetingProps(false,Vector3.zero);
                    poseTime=0f;state=TripState.Standing;
                }
                return;
            }
            if(state==TripState.UsingVending)
            {
                if(!movement.FaceTowards(activities.VendingLook,dt))return;
                poseTime+=dt;rig.PoseVending(poseTime);
                if(poseTime<2.6f)rig.AimArm(1,activities.VendingLook);
                else if(poseTime<5.2f)rig.AimArm(0,activities.VendingPickup);
                if(poseTime>=4.8f)rig.ShowSnack(true);
                if(poseTime>=6f)
                {
                    activities.ReleaseVending(this);vendingTrip=false;snackTimer=12f;
                    SetRoute(new Vector3(activities.VendingPoint.x,0f,4.75f),destination.WaitingPoint);state=TripState.Crossing;
                }
                return;
            }
            movement.Travelling=true;
            bool arrived=movement.MoveTo(route[routeIndex],tripSpeed,dt);
            rig.Pose(movement.LastDistance,movement.Speed,dt);
            if(!arrived)return;
            if(++routeIndex<routeCount)return;
            if(state==TripState.Leaving)
            {
                movement.ReleaseDoor();
                if(vendingTrip){SetRoute(new Vector3(activities.VendingPoint.x,0f,4.75f),activities.VendingPoint);state=TripState.ToVending;}
                else{float lane=destination.Hall.x>source.Hall.x?4.75f:5.25f;SetRoute(new Vector3(source.Hall.x,0f,lane),new Vector3(destination.WaitingPoint.x,0f,lane),destination.WaitingPoint);state=TripState.Crossing;}
            }
            else if(state==TripState.Crossing){state=TripState.OpeningTarget;movement.Travelling=false;}
            else if(state==TripState.Entering)
            {
                movement.ReleaseDoor();
                if(destination==doors[2] && seat!=null){BuildRoomRoute(true);state=TripState.ToSeat;}
                else FinishHiddenTrip();
            }
            else if(state==TripState.ToSeat)
            {
                movement.Travelling=false;state=TripState.AlignSeat;
            }
            else if(state==TripState.FromSeat)
            {
                activities.ReleaseSeat(this);seat=null;source=doors[2];destination=doors[Random.Range(0,2)];room=destination==doors[0]?0:1;
                state=TripState.OpeningSource;movement.Travelling=false;
            }
            else if(state==TripState.ToVending){movement.Travelling=false;poseTime=0f;state=TripState.UsingVending;}
        }
        private void SetRoute(params Vector3[] points)
        {routeCount=points.Length;routeIndex=0;for(int i=0;i<points.Length;i++)route[i]=points[i];}
        private void BuildRoomRoute(bool entering)
        {
            float aisleZ=9.57f;
            Vector3 west=new Vector3(-1.80f,0f,aisleZ),side=new Vector3(seat.Approach.x,0f,aisleZ);
            if(entering)SetRoute(west,side,seat.Approach);else SetRoute(side,west,doors[2].Inside);
        }
        private void FinishHiddenTrip()
        {
            movement.Travelling=false;rig.Visual.gameObject.SetActive(false);rig.ShowSnack(false);
            state=TripState.InRoom;waitTimer=Random.Range(roomWaitSeconds.x,roomWaitSeconds.y);
        }
        private void TryStartTrip()
        {
            seat=activities.GetSeat(this);
            if(seat!=null&&!activities.RoomAvailable){activities.ReleaseSeat(this);seat=null;}
            if(room>=2)room=Random.Range(0,2);
            int target=seat!=null?2:1-room;source=doors[room];destination=doors[target];
            if(source.Pivot==null||destination.Pivot==null||destination.Owner!=null||!movement.ClaimDoor(source)){waitTimer=3f;return;}
            vendingTrip=seat==null && activities.TryReserveVending(this);
            room=target;transform.position=source.Inside;transform.rotation=Quaternion.LookRotation((source.Hall-source.Inside).normalized);
            tripSpeed=Random.Range(1f,Mathf.Min(1.35f,walkSpeed+.1f));state=TripState.OpeningSource;
            float gap=seat!=null?Random.Range(4f,7f):Random.Range(officeGapSeconds.x,officeGapSeconds.y);
            OfficeNpcLocomotion.ReserveAmbient(gap);
        }
    }
}
