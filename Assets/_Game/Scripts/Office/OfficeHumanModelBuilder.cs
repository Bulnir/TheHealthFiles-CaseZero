using System.Collections.Generic;
using UnityEngine;

namespace HealthFiles
{
    public static class OfficeHumanModelBuilder
    {
        public sealed class Rig
        {
            public Transform Visual, Hips, Head, Torso;
            private Vector3 hipsBase;
            public void PoseSeated(float amount, float seatHeight, bool speaking, float time)
            {
                amount = Mathf.Clamp01(amount);
                float scale = Height / 1.76f;
                float hipTarget = seatHeight / scale + 0.085f;
                float bend = Mathf.Acos(Mathf.Clamp01((hipTarget - 0.48f) / 0.45f)) * Mathf.Rad2Deg * amount;
                Hips.localPosition = new Vector3(0f,0.45f * Mathf.Cos(bend * Mathf.Deg2Rad) + 0.48f,0f);
                Visual.localPosition = Vector3.zero;
                Torso.localRotation = Quaternion.Euler(-8f * Mathf.Sin(amount*Mathf.PI),0f,0f);
                for(int i=0;i<2;i++)
                {
                    Thighs[i].localRotation = Quaternion.Euler(-bend, i==0?3f:-3f, 0f);
                    Knees[i].localRotation = Quaternion.Euler(bend,0f,0f);
                    Feet[i].localRotation = Quaternion.identity;
                    Arms[i].localRotation = Quaternion.Euler(-12f*amount,0f,i==0?-5f:5f);
                    Elbows[i].localRotation = Quaternion.Euler(-75f*amount,0f,0f);
                }
                float gesture = speaking ? Mathf.Sin(time*2.4f)*4f*amount : 0f;
                Arms[1].localRotation *= Quaternion.Euler(gesture,0f,0f);
                Head.localRotation = Quaternion.Euler(Mathf.Sin(time*1.2f)*(speaking?2f:.7f),Mathf.Sin(time*.4f)*3f,0f);
            }

            public void PoseVending(float time)
            {
                float reach = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(time/1.1f));
                float pickup = Mathf.Sin(Mathf.Clamp01((time-2.6f)/2.6f)*Mathf.PI);
                Hips.localPosition = new Vector3(0f,0.93f-pickup*.34f,0f);
                Visual.localPosition = Vector3.zero;
                Torso.localRotation = Quaternion.Euler(pickup*55f,0f,0f);
                for(int i=0;i<2;i++)
                {
                    Thighs[i].localRotation=Quaternion.Euler(-pickup*58f,0f,0f);
                    Knees[i].localRotation=Quaternion.Euler(pickup*102f,0f,0f);
                    Arms[i].localRotation=Quaternion.Euler(i==0?-reach*70f:-pickup*42f,0f,i==0?-5f:5f);
                    Elbows[i].localRotation=Quaternion.Euler(-12f,0f,0f);
                    Feet[i].localRotation=Quaternion.identity;
                }
                Head.localRotation=Quaternion.Euler(pickup*14f,0f,0f);
                float bottom=float.PositiveInfinity;
                for(int i=0;i<2;i++)for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                    bottom=Mathf.Min(bottom,Feet[i].TransformPoint(new Vector3(x*.045f,-.035f,.065f+z*.12f)).y);
                Visual.localPosition=new Vector3(0f,Visual.parent.position.y-bottom,0f);
            }

            public readonly Transform[] Thighs= new Transform[2], Knees = new Transform[2], Feet = new Transform[2], Arms = new Transform[2], Elbows = new Transform[2];
            public readonly List<Object> Assets = new List<Object>();
            public float Height, Phase;
            public bool Female;
            private float blend;

            public void Pose(float distance, float speed, float dt)
            {
                Hips.localPosition = new Vector3(0f,0.93f,0f);
                Torso.localRotation = Quaternion.identity;
                Phase += distance / 1.25f * Mathf.PI * 2f;
                blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 1.15f), dt * 4f);
                float wave = Mathf.Sin(Phase);
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? wave : -wave;
                    Thighs[i].localRotation = Quaternion.Euler(s * 22f * blend, 0f, 0f);
                    Knees[i].localRotation = Quaternion.Euler(Mathf.Max(0f, -s) * 34f * blend, 0f, 0f);
                    Feet[i].localRotation = Quaternion.Euler(-s * 9f * blend, 0f, 0f);
                    bool carrying = Female || i == 1;
                    Arms[i].localRotation = Quaternion.Euler(-s * (carrying ? 3f : 14f) * blend, 0f, i == 0 ? -5f : 5f);
                    Elbows[i].localRotation = Quaternion.Euler(carrying ? (Female ? -52f : -12f) : -10f, 0f, 0f);
                }
                Visual.localPosition = Vector3.zero;
                float bottom = float.PositiveInfinity;
                for (int i = 0; i < 2; i++)
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                            bottom = Mathf.Min(bottom, Feet[i].TransformPoint(new Vector3(x * 0.045f, -0.035f, 0.065f + z * 0.12f)).y);
                Visual.localPosition = new Vector3(0f, Visual.parent.position.y - bottom, 0f);
                Head.localRotation = Quaternion.Euler(Mathf.Sin(Phase * 0.5f) * blend, Mathf.Sin(Phase * 0.25f) * 2f, 0f);
            }

            public void AimArm(int arm, Vector3 target)
            {
                Transform shoulder=Arms[arm],elbow=Elbows[arm];
                float scale=Height/1.76f,upper=.285f*scale,lower=.297f*scale;
                Vector3 delta=target-shoulder.position;
                float distance=Mathf.Clamp(delta.magnitude,.04f,upper+lower-.002f);
                Vector3 direction=delta.normalized;
                Vector3 pole=Visual.parent.right*(arm==0?-1f:1f)-Visual.parent.forward*.25f;
                Vector3 bend=Vector3.ProjectOnPlane(pole,direction).normalized;
                float along=(upper*upper+distance*distance-lower*lower)/(2f*distance);
                Vector3 elbowTarget=shoulder.position+direction*along+bend*Mathf.Sqrt(Mathf.Max(0f,upper*upper-along*along));
                shoulder.rotation=Quaternion.FromToRotation(shoulder.TransformDirection(Vector3.down),(elbowTarget-shoulder.position).normalized)*shoulder.rotation;
                elbow.rotation=Quaternion.FromToRotation(elbow.TransformDirection(Vector3.down),(target-elbow.position).normalized)*elbow.rotation;
            }

            private readonly List<Transform> props= new List<Transform>();
            private readonly List<Transform> propParents = new List<Transform>();
            private readonly List<Vector3> propPositions = new List<Vector3>();
            private readonly List<Quaternion> propRotations = new List<Quaternion>();
            private Transform snack;
            private Transform parkedPropsRoot;
            public void ParkMeetingProps(bool parked, Vector3 tablePoint)
            {
                if(props.Count==0)
                {
                    foreach(var t in Visual.GetComponentsInChildren<Transform>(true))
                    {
                        if(t.name!="LeatherBriefcase" && t.name!="CaseFolder" && t.name!="CoffeeCup")continue;
                        props.Add(t);propParents.Add(t.parent);propPositions.Add(t.localPosition);propRotations.Add(t.localRotation);
                    }
                }
                if(parked && parkedPropsRoot==null)
                {
                    var container=new GameObject("OfficeMeetingProps");
                    container.transform.SetParent(Visual.parent.parent,false);
                    if(container.transform.parent==null)UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(container,Visual.gameObject.scene);
                    parkedPropsRoot=container.transform;
                }
                for(int i=0;i<props.Count;i++)
                {
                    Transform t=props[i];
                    if(parked)
                    {
                        t.SetParent(parkedPropsRoot,true);
                        float scale=Height/1.76f;
                        t.position=t.name=="LeatherBriefcase" ? Visual.parent.position+Visual.parent.right*.50f+Vector3.up*(.11f*scale) : tablePoint+(t.name=="CoffeeCup"?Vector3.right*.10f+Vector3.up*(.028f*scale):Vector3.zero);
                        t.rotation=t.name=="CaseFolder"?Quaternion.Euler(90f,0f,0f):Quaternion.identity;
                    }
                    else
                    {
                        t.SetParent(propParents[i],false);t.localPosition=propPositions[i];t.localRotation=propRotations[i];
                    }
                }
                if(!parked && parkedPropsRoot!=null){DestroyOwned(parkedPropsRoot.gameObject);parkedPropsRoot=null;}
            }
            public void StabilizeHeldProps()
            {
                Transform body=Visual.parent;
                Vector3 forward=Vector3.ProjectOnPlane(body.forward,Vector3.up).normalized;
                if(forward.sqrMagnitude<.01f)return;
                Vector3 right=Vector3.Cross(Vector3.up,forward);
                float scale=Height/1.76f;
                foreach(var prop in props)
                {
                    if(prop==null||!prop.gameObject.activeInHierarchy||prop.parent==null||prop.parent.name!="Elbow")continue;
                    Transform hand=prop.parent.Find("Hand");
                    Vector3 grip=hand!=null?hand.position:prop.parent.position;
                    float side=Vector3.Dot(grip-body.position,right)>=0f?1f:-1f;
                    if(prop.name=="CoffeeCup")
                    {
                        prop.rotation=Quaternion.LookRotation(forward,Vector3.up);
                        prop.position=grip+forward*(.035f*scale)+Vector3.up*(.01f*scale);
                    }
                    else if(prop.name=="CaseFolder")
                    {
                        prop.rotation=Quaternion.LookRotation(right,Vector3.up);
                        prop.position=grip+right*(side*.035f*scale)+Vector3.down*(.06f*scale);
                    }
                    else if(prop.name=="LeatherBriefcase")
                    {
                        prop.rotation=Quaternion.LookRotation(right,Vector3.up);
                        prop.position=grip+right*(side*.05f*scale)+Vector3.down*(.13f*scale);
                    }
                }
                if(snack!=null&&snack.gameObject.activeInHierarchy)
                {
                    Transform hand=snack.parent.Find("Hand");
                    snack.rotation=Quaternion.LookRotation(forward,Vector3.up);
                    if(hand!=null)snack.position=hand.position+forward*(.03f*scale);
                }
            }

            public void ShowSnack(bool show)
            {
                if(show && snack==null)
                {
                    Add(this,Elbows[0],"VendingSnack",Box(new Vector3(.055f,.075f,.025f)),new Vector3(0f,-.29f,.045f),Material(this,new Color(.58f,.36f,.12f)));
                    snack=Elbows[0].Find("VendingSnack");
                }
                if(snack!=null)snack.gameObject.SetActive(show);
                foreach(var prop in props)if(prop.name=="CoffeeCup")prop.gameObject.SetActive(!show);
            }

            public void Release()
            {
                foreach (Object asset in Assets) DestroyOwned(asset);
                Assets.Clear();
                if(parkedPropsRoot!=null)DestroyOwned(parkedPropsRoot.gameObject);
                if (Visual != null) DestroyOwned(Visual.gameObject);
            }
        }

        public static void DestroyOwned(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj); else Object.DestroyImmediate(obj);
        }

        public static Rig Build(Transform parent, bool female, float height, int variant = 0)
        {
            var rig = new Rig { Female = female, Height = height };
            rig.Visual = Joint(parent, "OfficeHumanVisual_v1", Vector3.zero);
            rig.Visual.localScale = Vector3.one * (height / 1.76f);
            Color skinColor = variant == 2 ? new Color(.58f,.43f,.33f) : variant == 3 ? new Color(.85f,.72f,.63f) : female ? new Color(.79f,.65f,.56f) : new Color(.73f,.58f,.47f);
            Color jacketColor = variant == 2 ? new Color(.19f,.24f,.20f) : variant == 3 ? new Color(.16f,.19f,.25f) : female ? new Color(.29f,.12f,.16f) : new Color(.12f,.19f,.28f);
            Material skin = Material(rig, skinColor), jacket = Material(rig,jacketColor);
            Material pants = Material(rig,new Color(.13f,.14f,.16f)), shirt = Material(rig,new Color(.83f,.81f,.76f));
            Material leather = Material(rig,new Color(.09f,.075f,.065f)), hair = Material(rig,female ? new Color(.18f,.12f,.09f) : new Color(.10f,.085f,.075f));
            rig.Hips = Joint(rig.Visual,"Hips",new Vector3(0f,.93f,0f));
            Add(rig,rig.Hips,"TailoredBlazer",Loft(new[]{new Vector4(-.04f,.15f,.095f,0),new Vector4(.10f,.125f,.085f,0),new Vector4(.26f,.155f,.105f,.005f),new Vector4(.43f,.20f,.10f,0),new Vector4(.51f,.065f,.06f,0)},24),Vector3.zero,jacket);
            Add(rig,rig.Hips,"IvoryShirt",ShirtFront(),Vector3.zero,shirt);
            float hipWidth=female?1.09f:1f;
            Add(rig,rig.Hips,"JacketSkirt",Loft(new[]{new Vector4(-.175f,.168f*hipWidth,.114f,-.006f),new Vector4(-.10f,.172f*hipWidth,.116f,-.012f),new Vector4(-.045f,.156f*Mathf.Lerp(1f,hipWidth,.5f),.104f,-.006f),new Vector4(-.015f,.142f,.091f,0f)},28),Vector3.zero,jacket);
            for (int i=0;i<2;i++)
            {
                float side=i==0?-1f:1f;
                Add(rig,rig.Hips,"NotchedLapel",Panel(new[]{new Vector3(side*.05f,.51f,.075f),new Vector3(side*.10f,.46f,.10f),new Vector3(side*.08f,.42f,.119f),new Vector3(side*.095f,.39f,.125f),new Vector3(side*.04f,.21f,.125f)}),Vector3.zero,jacket);
                Add(rig,rig.Hips,"ShirtCollar",Panel(new[]{new Vector3(side*.014f,.555f,.06f),new Vector3(side*.05f,.555f,.046f),new Vector3(side*.065f,.51f,.08f),new Vector3(side*.03f,.46f,.116f)}),Vector3.zero,shirt);
                rig.Thighs[i]=Joint(rig.Hips,"Thigh",new Vector3(side*.09f,0,0));
                Add(rig,rig.Thighs[i],"TrouserThigh",Loft(new[]{new Vector4(-.45f,.050f,.050f,0f),new Vector4(-.27f,.061f,.061f,0f),new Vector4(-.10f,.070f,.072f,-.004f),new Vector4(-.055f,.062f,.066f,-.003f),new Vector4(-.035f,.045f,.050f,0f)},20),Vector3.zero,pants);
                rig.Knees[i]=Joint(rig.Thighs[i],"Knee",new Vector3(0,-.45f,0));
                Add(rig,rig.Knees[i],"TrouserCalf",Tube(.445f,.05f,.034f),Vector3.zero,pants);
                rig.Feet[i]=Joint(rig.Knees[i],"Ankle",new Vector3(0,-.445f,0));
                Add(rig,rig.Feet[i],"DressShoe",Loft(new[]{new Vector4(-.035f,.044f,.118f,.065f),new Vector4(.012f,.045f,.12f,.065f),new Vector4(.035f,.034f,.075f,.04f)},16),Vector3.zero,leather);
                rig.Arms[i]=Joint(rig.Hips,"Shoulder",new Vector3(side*.186f,.415f,0));
                Add(rig,rig.Arms[i],"ShoulderSeam",Loft(new[]{new Vector4(-.022f,.047f,.047f,0),new Vector4(.012f,.041f,.041f,0),new Vector4(.030f,.012f,.016f,0)},20),Vector3.zero,jacket);
                Add(rig,rig.Arms[i],"SleeveUpper",Tube(.285f,.047f,.036f),Vector3.zero,jacket);
                rig.Elbows[i]=Joint(rig.Arms[i],"Elbow",new Vector3(0,-.285f,0));
                Add(rig,rig.Elbows[i],"SleeveLower",Tube(.25f,.035f,.027f),Vector3.zero,jacket);
                Add(rig,rig.Elbows[i],"ShirtCuff",Tube(.017f,.028f,.028f),new Vector3(0,-.244f,0),shirt);
                Add(rig,rig.Elbows[i],"Hand",Loft(new[]{new Vector4(-.081f,.021f,.017f,0),new Vector4(-.055f,.027f,.02f,0),new Vector4(0,.024f,.018f,0)},16),new Vector3(0,-.257f,0),skin);
            }
            Add(rig,rig.Hips,"Neck",Tube(.105f,.043f,.048f),new Vector3(0,.625f,0),skin);
            rig.Head=Joint(rig.Hips,"HeadPivot",new Vector3(0,.68f,.008f));
            var faceTex=Face(skinColor,female); rig.Assets.Add(faceTex);
            var face=Material(rig,Color.white); face.SetTexture("_BaseMap",faceTex);
            Add(rig,rig.Head,"SculptedFace",Loft(new[]{new Vector4(-.115f,.026f,.03f,.01f),new Vector4(-.09f,.048f,.05f,.01f),new Vector4(-.05f,.069f,.075f,.003f),new Vector4(.015f,.082f,.087f,0),new Vector4(.065f,.079f,.085f,-.003f),new Vector4(.105f,.06f,.067f,-.006f),new Vector4(.135f,.015f,.02f,-.006f)},32),Vector3.zero,face);
            Add(rig,rig.Head,"Nose",Loft(new[]{new Vector4(-.026f,.009f,.006f,0),new Vector4(-.012f,.011f,.012f,.008f),new Vector4(.012f,.006f,.006f,.001f)},20),new Vector3(0,-.005f,.081f),skin);
            foreach(float side in new[]{-1f,1f})
            {
                var ear=Joint(rig.Head,"Ear",new Vector3(side*.079f,-.005f,-.004f));
                ear.localRotation=Quaternion.Euler(0f,side*-12f,0f);
                Add(rig,ear,"EarShell",Loft(new[]{new Vector4(-.026f,.006f,.012f,0f),new Vector4(-.005f,.010f,.019f,-.002f),new Vector4(.022f,.008f,.016f,-.004f),new Vector4(.031f,.003f,.006f,-.004f)},14),Vector3.zero,skin);
            }
            Color hairTone=variant==0?new Color(.12f,.095f,.075f):variant==1?new Color(.24f,.15f,.10f):variant==2?new Color(.06f,.05f,.045f):new Color(.36f,.24f,.15f);
            var hairTex=HairTexture(hairTone,variant==2);rig.Assets.Add(hairTex);
            Material hairMat=Material(rig,Color.white);hairMat.SetTexture("_BaseMap",hairTex);hairMat.SetFloat("_Smoothness",.14f);hairMat.SetFloat("_EnvironmentReflections",0f);hairMat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            switch(variant)
            {
                case 0: // short side-parted cut: lifted front, slightly receding temples
                    Add(rig,rig.Head,"HairShell",HairShell(.086f,.038f,-.058f,.152f,1.05f,0f,4f,-.010f,.07f,.010f),Vector3.zero,hairMat);
                    break;
                case 1: // pulled-back hair with a low bun, soft rounded hairline
                    Add(rig,rig.Head,"HairShell",HairShell(.080f,.018f,-.045f,.150f,1.045f,0f,6f,.006f,.02f,-.006f),Vector3.zero,hairMat);
                    Add(rig,rig.Head,"LowBun",Loft(new[]{new Vector4(-.035f,.010f,.012f,0f),new Vector4(-.018f,.036f,.034f,0f),new Vector4(.018f,.038f,.036f,0f),new Vector4(.036f,.012f,.014f,0f)},24),new Vector3(0f,-.035f,-.112f),hairMat);
                    break;
                case 2: // close crop with a soft fade
                    Add(rig,rig.Head,"HairShell",HairShell(.090f,.048f,-.062f,.146f,1.022f,0f,10f,0f,.02f,.008f),Vector3.zero,hairMat);
                    break;
                default: // shoulder-length bob, curled-in ends, deep side part sweeping across the forehead
                    Add(rig,rig.Head,"HairShell",HairShell(.074f,-.095f,-.115f,.153f,1.07f,.12f,5f,-.022f,.05f,-.010f),Vector3.zero,hairMat);
                    break;
            }
if(variant==2) rig.Head.localScale=new Vector3(1.10f,1f,1f);
            var propMaterial=Material(rig,female?new Color(.65f,.53f,.34f):new Color(.22f,.13f,.09f));
            Transform carrying=rig.Elbows[1];
            Add(rig,carrying,female?"CaseFolder":"LeatherBriefcase",Box(female?new Vector3(.24f,.18f,.025f):new Vector3(.29f,.22f,.075f)),female?new Vector3(0,-.31f,.05f):new Vector3(0,-.43f,.018f),propMaterial);
            if(female) Add(rig,rig.Elbows[0],"CoffeeCup",Loft(new[]{new Vector4(-.045f,.031f,.031f,0),new Vector4(.045f,.036f,.036f,0)},16),new Vector3(0,-.29f,.045f),shirt);
            rig.Torso = Joint(rig.Hips,"TorsoPivot",Vector3.zero);
            var upperBody = new List<Transform>();
            for(int i=0;i<rig.Hips.childCount;i++)
            {
                Transform child=rig.Hips.GetChild(i);
                if(child!=rig.Torso && child.name!="Thigh") upperBody.Add(child);
            }
            foreach(var child in upperBody) child.SetParent(rig.Torso,true);
            Add(rig,rig.Hips,"PelvisSeat",Loft(new[]{new Vector4(-.165f,.134f*hipWidth,.088f,-.010f),new Vector4(-.10f,.150f*hipWidth,.096f,-.012f),new Vector4(-.05f,.144f*hipWidth,.092f,-.006f)},28),Vector3.zero,pants);
rig.Pose(0,0,1);
            rig.ParkMeetingProps(false,Vector3.zero);
            return rig;
        }

        private static Transform Joint(Transform parent,string name,Vector3 position)
        { var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition=position; return go.transform; }
        private static Material Material(Rig rig,Color color)
        { var m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor",color); m.SetFloat("_Smoothness",.12f); m.SetFloat("_Cull",0); rig.Assets.Add(m); return m; }
        private static void Add(Rig rig,Transform parent,string name,Mesh mesh,Vector3 position,Material material)
        { var t=Joint(parent,name,position); t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh; t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material; rig.Assets.Add(mesh); }
        private static Mesh Tube(float length,float upper,float lower)
        { return Loft(new[]{new Vector4(-length,lower,lower,0),new Vector4(-length*.6f,Mathf.Lerp(lower,upper,.45f),Mathf.Lerp(lower,upper,.45f),0),new Vector4(0,upper,upper,0)},20); }
        private static Mesh ShirtFront()
        {
            Vector4[] rows = { new Vector4(.17f,.025f,.114f,0), new Vector4(.31f,.048f,.121f,0), new Vector4(.40f,.052f,.112f,0), new Vector4(.52f,.044f,.073f,0) };
            var vertices = new Vector3[rows.Length * 3];
            var triangles = new int[(rows.Length-1)*12];
            for(int r=0;r<rows.Length;r++) for(int c=0;c<3;c++)
                vertices[r*3+c]=new Vector3((c-1)*rows[r].y,rows[r].x,rows[r].z-(c==1?0f:.004f));
            int k=0;
            for(int r=0;r<rows.Length-1;r++) for(int c=0;c<2;c++)
            {
                int a=r*3+c,b=a+1,up=a+3;
                triangles[k++]=a;triangles[k++]=b;triangles[k++]=up;
                triangles[k++]=b;triangles[k++]=up+1;triangles[k++]=up;
            }
            var mesh=new Mesh();mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        private static Mesh Panel(Vector3[] points)
        {
            int[] tris=new int[(points.Length-2)*3];for(int i=0;i<points.Length-2;i++){int k=i*3; tris[k]=0; tris[k+1]=i+1; tris[k+2]=i+2; if(Vector3.Cross(points[i+1]-points[0],points[i+2]-points[0]).z<0){tris[k+1]=i+2;tris[k+2]=i+1;} }
            var m=new Mesh(); m.vertices=points;m.triangles=tris;m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static Mesh Box(Vector3 size)
        {
            var v=new Vector3[8]; for(int i=0;i<8;i++)v[i]=new Vector3((i&1)==0?-size.x:size.x,(i&2)==0?-size.y:size.y,(i&4)==0?-size.z:size.z)*.5f;
            var m=new Mesh();m.vertices=v;m.triangles=new[]{0,2,1,1,2,3,4,5,6,5,7,6,0,1,4,1,5,4,2,6,3,3,6,7,0,4,2,2,4,6,1,3,5,3,7,5};m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static Mesh Loft(Vector4[] rings,int segments)
        {
            int stride=segments+1; var v=new Vector3[rings.Length*stride+2];var uv=new Vector2[v.Length];var tris=new List<int>();
            for(int r=0;r<rings.Length;r++)for(int s=0;s<=segments;s++){float u=(float)s/segments,a=(u-.5f)*Mathf.PI*2;int i=r*stride+s;v[i]=new Vector3(Mathf.Sin(a)*rings[r].y,rings[r].x,Mathf.Cos(a)*rings[r].z+rings[r].w);uv[i]=new Vector2(u,Mathf.InverseLerp(rings[0].x,rings[rings.Length-1].x,rings[r].x));}
            for(int r=0;r<rings.Length-1;r++)for(int s=0;s<segments;s++){int a=r*stride+s,b=a+1,c=a+stride,d=c+1;tris.AddRange(new[]{a,b,c,b,d,c});}
            int bottom=v.Length-2,top=v.Length-1;v[bottom]=new Vector3(0,rings[0].x,rings[0].w);v[top]=new Vector3(0,rings[rings.Length-1].x,rings[rings.Length-1].w);
            for(int s=0;s<segments;s++){tris.AddRange(new[]{bottom,s+1,s,top,(rings.Length-1)*stride+s,(rings.Length-1)*stride+s+1});}
            var m=new Mesh();m.vertices=v;m.uv=uv;m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static Mesh HairCap()
        {
            const int segments=40,rows=12;var v=new Vector3[(segments+1)*rows];var tris=new List<int>();
            for(int r=0;r<rows;r++)for(int s=0;s<=segments;s++){float a=(float)s/segments*Mathf.PI*2;float low=Mathf.Lerp(-.06f,.075f,(Mathf.Cos(a)+1)*.5f);float y=Mathf.Lerp(low,.15f,(float)r/(rows-1));float radius=Mathf.Sqrt(Mathf.Max(.001f,1-Mathf.Pow((y-.015f)/.138f,2)));v[r*(segments+1)+s]=new Vector3(Mathf.Sin(a)*.088f*radius,y,Mathf.Cos(a)*.095f*radius-.009f);}
            for(int r=0;r<rows-1;r++)for(int s=0;s<segments;s++){int a=r*(segments+1)+s,b=a+1,c=a+segments+1,d=c+1;tris.AddRange(new[]{a,b,c,b,d,c});}
            var m=new Mesh();m.vertices=v;m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static Mesh HairShell(float frontEdge,float sideEdge,float backEdge,float top,float scale,float flare,float strandTiles,float partTilt=0f,float frontVolume=0f,float templeDip=0f)
        {
            const int segments=56,rows=18;int stride=segments+1;
            var v=new Vector3[stride*rows];var uv=new Vector2[v.Length];var tris=new List<int>();
            float lowest=Mathf.Min(frontEdge,Mathf.Min(sideEdge,backEdge));
            for(int r=0;r<rows;r++)for(int s=0;s<=segments;s++)
            {
                float a=(float)s/segments*Mathf.PI*2f,cs=Mathf.Cos(a),sn=Mathf.Sin(a);
                float wf=Mathf.Pow(Mathf.Max(0f,cs),2f),wb=Mathf.Pow(Mathf.Max(0f,-cs),2f),ws=sn*sn;
                float low=(frontEdge*wf+sideEdge*ws+backEdge*wb)/(wf+wb+ws);
                low+=templeDip*4f*wf*ws;                       // temples recede (+) or round down (-)
                low+=partTilt*sn*wf;                            // asymmetric side part / sweep
                low+=.0025f*Mathf.Sin(a*23f)+.0015f*Mathf.Sin(a*41f); // irregular, non-bowl hairline
                float t=(float)r/(rows-1);
                float y=Mathf.Lerp(low,top,Mathf.Pow(t,.85f));
                float skull=y>.015f?Mathf.Sqrt(Mathf.Max(.002f,1f-Mathf.Pow((y-.015f)/(top-.008f),2f))):1f;
                float hang=y<.015f?Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.015f,lowest,y)):0f;
                float volume=1f+frontVolume*Mathf.Max(0f,cs)*Mathf.SmoothStep(.06f,.13f,y)*(1f-Mathf.SmoothStep(.13f,top,y)*.5f);
                float radius=skull*(1f+flare*hang)*volume;
                if(r==0)radius*=low<-.03f?.93f:.982f;           // thin edge / curled-in ends
                v[r*stride+s]=new Vector3(sn*.088f*scale*radius,y,cs*.096f*scale*radius-.010f);
                uv[r*stride+s]=new Vector2((float)s/segments*strandTiles,t);
            }
            for(int r=0;r<rows-1;r++)for(int s=0;s<segments;s++){int a=r*stride+s,b=a+1,c=a+stride,d=c+1;tris.AddRange(new[]{a,c,b,b,c,d});}
            int cap=v.Length;var all=new List<Vector3>(v){new Vector3(0f,top,-.010f)};var allUv=new List<Vector2>(uv){new Vector2(.5f,1f)};
            for(int s=0;s<segments;s++)tris.AddRange(new[]{(rows-1)*stride+s,cap,(rows-1)*stride+s+1});
            var m=new Mesh();m.SetVertices(all);m.SetUVs(0,allUv);m.SetTriangles(tris,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static Texture2D HairTexture(Color tone,bool fade)
        {
            const int w=128,h=128;var px=new Color[w*h];var rnd=new System.Random(tone.GetHashCode());
            float[] strand=new float[w];for(int x=0;x<w;x++)strand[x]=(float)rnd.NextDouble();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float v=y/(h-1f);
                float s=Mathf.Lerp(strand[x],strand[(x+1)%w],.5f);
                float shade=.78f+.34f*s+.06f*Mathf.Sin((x+y*.15f)*.9f);
                float rootDark=Mathf.Lerp(.86f,1.05f,v);
                Color c=tone*shade*rootDark;
                if(fade)c=Color.Lerp(c*.72f+new Color(.10f,.08f,.07f)*.28f,c,Mathf.SmoothStep(.15f,.5f,v));
                c.a=1f;px[y*w+x]=c;
            }
            var t=new Texture2D(w,h,TextureFormat.RGBA32,true);t.wrapMode=TextureWrapMode.Repeat;t.SetPixels(px);t.Apply();return t;
        }
        private static Texture2D Face(Color skin,bool female)
        {
            const int n=256;var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=x/(n-1f)-.5f,v=y/(n-1f),a=Mathf.Abs(u);Color c=Color.Lerp(skin,skin*.82f,Mathf.Clamp01(a*3)*.3f);
                float ex=(a-.059f)/.031f,ey=(v-.535f)/.02f;
                if(ex*ex+ey*ey<1){float iris=Mathf.Sqrt(Mathf.Pow((a-.059f)/.014f,2)+Mathf.Pow((v-.535f)/.027f,2));c=iris<.45f?new Color(.08f,.065f,.05f):iris<1?new Color(.24f,.22f,.17f):new Color(.85f,.82f,.77f);}
                if(a>.025f&&a<.095f&&Mathf.Abs(v-(.595f+.01f*Mathf.Sin((a-.025f)/.07f*Mathf.PI)))<.007f)c=new Color(.19f,.14f,.10f);
                if(a<.07f&&Mathf.Abs(v-(.27f+.006f*Mathf.Pow(a/.07f,2)))<.009f*(1-a/.07f))c=female?new Color(.52f,.31f,.29f):new Color(.44f,.28f,.24f);
                pixels[y*n+x]=c;
            }
            var t=new Texture2D(n,n,TextureFormat.RGBA32,false);t.wrapMode=TextureWrapMode.Clamp;t.SetPixels(pixels);t.Apply();return t;
        }
    }
}
