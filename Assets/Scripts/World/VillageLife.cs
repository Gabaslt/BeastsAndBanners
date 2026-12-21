using System.Collections.Generic;
using UnityEngine;
namespace BeastsAndBanners.World
{
    /// <summary>Small, original city inhabitants. Paths are authored to avoid buildings.</summary>
    public sealed class VillageLife:MonoBehaviour
    {
        sealed class Villager
        {
            public Transform root,body,leftLeg,rightLeg,leftArm,rightArm;
            public Vector3[] path;
            public int next;
            public float speed,phase;
        }
        readonly List<Villager> villagers=new List<Villager>();
        readonly List<Transform> ripples=new List<Transform>();
        Transform water;
        static readonly Color Wood=new Color(.38f,.23f,.12f),Pale=new Color(.80f,.72f,.57f),Blue=new Color(.15f,.38f,.50f);
        public void Initialize(){
            var paths=new[]{
                new[]{new Vector3(-.42f,0,-5.75f),new Vector3(-.42f,0,-1.1f),new Vector3(-2.1f,0,-.75f),new Vector3(-.42f,0,-1.1f),new Vector3(-.42f,0,-5.75f)},
                new[]{new Vector3(.42f,0,-5.75f),new Vector3(.42f,0,-1.0f),new Vector3(2.04f,0,-.97f),new Vector3(.42f,0,-1.0f),new Vector3(.42f,0,-5.75f)},
                new[]{new Vector3(-.42f,0,-.85f),new Vector3(-.42f,0,.55f),new Vector3(-1.58f,0,.55f),new Vector3(-.42f,0,.55f),new Vector3(-.42f,0,-.85f)},
                new[]{new Vector3(.43f,0,.7f),new Vector3(.43f,0,-.8f),new Vector3(2.12f,0,-.8f),new Vector3(.43f,0,-.8f),new Vector3(.43f,0,.7f)},
                new[]{new Vector3(-5.4f,0,-.7f),new Vector3(-4.2f,0,-.7f),new Vector3(-2.1f,0,-.7f),new Vector3(-4.2f,0,-.7f),new Vector3(-5.4f,0,-.7f)}
            };
            for(int i=0;i<paths.Length;i++)MakeVillager(i,paths[i]);
            CreateStream();
        }
        void MakeVillager(int index,Vector3[] path){
            Color hide=index==1||index==3?new Color(.73f,.37f,.18f):index==4?new Color(.36f,.36f,.32f):new Color(.46f,.49f,.50f);
            Color cloth=index%2==0?Blue:new Color(.48f,.40f,.22f);
            var root=WorldMapView.Group(transform,"Settler "+index,path[0]);root.localScale=Vector3.one*.57f;
            var body=WorldMapView.Group(root,"Body",Vector3.zero);
            Part(body,PrimitiveType.Capsule,"Tunic",new Vector3(0,.55f,0),new Vector3(.31f,.27f,.27f),cloth);
            Part(body,PrimitiveType.Sphere,"Animal head",new Vector3(0,.92f,.02f),new Vector3(.29f,.30f,.27f),hide);
            Part(body,PrimitiveType.Sphere,"Muzzle",new Vector3(0,.87f,.17f),new Vector3(.19f,.14f,.19f),Pale);
            Part(body,PrimitiveType.Sphere,"Nose",new Vector3(0,.88f,.27f),new Vector3(.09f,.06f,.06f),Wood);
            for(int side=-1;side<=1;side+=2){
                Part(body,PrimitiveType.Cube,"Ear",new Vector3(side*.10f,1.09f,0),new Vector3(.085f,.19f,.085f),hide).transform.localRotation=Quaternion.Euler(0,0,-side*12);
                Part(body,PrimitiveType.Sphere,"Eye",new Vector3(side*.092f,.95f,.137f),new Vector3(.04f,.045f,.026f),Wood);
            }
            var l=WorldMapView.Group(root,"Left leg",new Vector3(-.10f,.37f,0));Part(l,PrimitiveType.Capsule,"Boot",new Vector3(0,-.17f,0),new Vector3(.12f,.18f,.12f),Wood);
            var r=WorldMapView.Group(root,"Right leg",new Vector3(.10f,.37f,0));Part(r,PrimitiveType.Capsule,"Boot",new Vector3(0,-.17f,0),new Vector3(.12f,.18f,.12f),Wood);
            var a=WorldMapView.Group(body,"Left arm",new Vector3(-.22f,.72f,0));Part(a,PrimitiveType.Capsule,"Sleeve",new Vector3(0,-.14f,0),new Vector3(.11f,.16f,.11f),cloth);
            var b=WorldMapView.Group(body,"Right arm",new Vector3(.22f,.72f,0));Part(b,PrimitiveType.Capsule,"Sleeve",new Vector3(0,-.14f,0),new Vector3(.11f,.16f,.11f),cloth);
            if(index%3==0)Part(body,PrimitiveType.Cube,"Supply satchel",new Vector3(0,.52f,-.18f),new Vector3(.27f,.32f,.19f),Wood);
            villagers.Add(new Villager{root=root,body=body,leftLeg=l,rightLeg=r,leftArm=a,rightArm=b,path=path,next=1,speed=.56f+.08f*index,phase=index*1.7f});
        }
        void CreateStream(){
            water=WorldMapView.Group(transform,"River and bridge",new Vector3(0,.03f,-7.1f));
            Part(water,PrimitiveType.Cube,"River",new Vector3(0,.02f,0),new Vector3(15.8f,.07f,.71f),new Color(.10f,.48f,.60f));
            for(int i=0;i<13;i++){
                float x=-7.5f+i*1.24f;
                var ripple=Part(water,PrimitiveType.Cube,"Water ripple",new Vector3(x,.061f,-.20f+.18f*(i%3)),new Vector3(.48f,.012f,.036f),new Color(.49f,.86f,.87f)).transform;ripples.Add(ripple);
            }
            for(int i=0;i<7;i++)Part(water,PrimitiveType.Cube,"Bridge plank",new Vector3(0,.13f,-.60f+i*.20f),new Vector3(1.53f,.16f,.19f),new Color(.62f,.43f,.24f));
            foreach(int side in new[]{-1,1}){
                for(int i=0;i<3;i++)Part(water,PrimitiveType.Cube,"Bridge post",new Vector3(side*.71f,.27f,-.60f+i*.60f),new Vector3(.13f,.46f,.13f),Wood);
                Part(water,PrimitiveType.Cube,"Bridge railing",new Vector3(side*.71f,.44f,0),new Vector3(.12f,.11f,1.32f),Wood);
            }
        }
        static GameObject Part(Transform g,PrimitiveType primitive,string name,Vector3 p,Vector3 scale,Color c)=>WorldMapView.Shape(g,primitive,name,p,scale,c);
        void Update(){
            foreach(var v in villagers){
                Vector3 target=v.path[v.next],dir=target-v.root.localPosition;dir.y=0;
                if(dir.sqrMagnitude<.025f){v.next=(v.next+1)%v.path.Length;continue;}
                v.root.localPosition=Vector3.MoveTowards(v.root.localPosition,target,v.speed*Time.deltaTime);
                v.root.localRotation=Quaternion.Slerp(v.root.localRotation,Quaternion.LookRotation(dir.normalized),Mathf.Clamp01(Time.deltaTime*8));
                float t=Time.time*7+v.phase,swing=Mathf.Sin(t)*24;
                v.body.localPosition=Vector3.up*(Mathf.Abs(Mathf.Sin(t))*.023f);
                v.leftLeg.localRotation=Quaternion.Euler(swing,0,0);v.rightLeg.localRotation=Quaternion.Euler(-swing,0,0);
                v.leftArm.localRotation=Quaternion.Euler(-swing*.5f,0,0);v.rightArm.localRotation=Quaternion.Euler(swing*.5f,0,0);
            }
            for(int i=0;i<ripples.Count;i++){
                var r=ripples[i];var p=r.localPosition;p.x=Mathf.Repeat(Time.time*.69f+i*1.24f,15.1f)-7.55f;r.localPosition=p;
                var scale=r.localScale;scale.x=.35f+.18f*Mathf.Sin(Time.time*2+i);r.localScale=scale;
            }
        }
    }
}
