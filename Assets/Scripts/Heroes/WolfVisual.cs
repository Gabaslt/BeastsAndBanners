using UnityEngine;
using BeastsAndBanners.World;

namespace BeastsAndBanners.Heroes
{
    /// <summary>Original upright animal warrior, generated from reusable geometry and articulated pivots.
    /// Authored rank models are loaded first; this runtime scaffold is a fallback if an asset is missing.</summary>
    public static class WolfVisual
    {
        private static readonly Color Fur=new Color(.37f,.40f,.43f);
        private static readonly Color LightFur=new Color(.69f,.67f,.60f);
        private static readonly Color DarkFur=new Color(.22f,.25f,.28f);
        private static readonly Color Leather=new Color(.33f,.19f,.10f);
        private static readonly Color Steel=new Color(.51f,.58f,.62f);
        private static readonly Color Gold=new Color(.78f,.51f,.22f);
        private static readonly Color Cloth=new Color(.12f,.30f,.50f);
        private static Mesh wedge;
        public static GameObject Create(int stars, Transform parent, Vector3 position, float scale=1f, int element=0)
        {
            stars=Mathf.Clamp(stars,0,5);
            if(WolfMeshVisual.TryCreate(stars,element,parent,position,scale,out var authored))return authored;
            Color magic=element<0?new Color(.55f,.64f,.67f):element==1?new Color(1,.38f,.15f):element==2?new Color(.43f,.80f,.27f):element==3?new Color(.74f,.53f,1f):new Color(.12f,.83f,1f);
            var r=Group(parent,"Wolf_"+stars+"_Star",position);
            r.localScale=Vector3.one*scale; r.localRotation=Quaternion.Euler(0,165,0);
            var hips=Group(r,"Pelvis",new Vector3(0,1.02f,0));
            Part(hips,PrimitiveType.Capsule,"Waist",Vector3.zero,new Vector3(.41f,.25f,.33f),Leather);
            Part(hips,PrimitiveType.Cube,"Belt",new Vector3(0,.10f,0),new Vector3(.48f,.12f,.36f),Leather);
            Part(hips,PrimitiveType.Cube,"Buckle",new Vector3(0,.10f,.20f),new Vector3(.14f,.13f,.055f),stars>0?Gold:Steel);
            var chest=Group(r,"Chest",new Vector3(0,1.37f,0));
            Part(chest,PrimitiveType.Sphere,"Torso",Vector3.zero,new Vector3(.60f,.72f,.43f),Fur);
            Part(chest,PrimitiveType.Sphere,"Mane",new Vector3(0,.13f,.12f),new Vector3(.52f,.53f,.32f),LightFur);
            Part(chest,PrimitiveType.Capsule,"Cross harness",new Vector3(.04f,-.01f,.22f),new Vector3(.11f,.29f,.055f),Leather).transform.localRotation=Quaternion.Euler(0,0,-40);
            Part(chest,PrimitiveType.Capsule,"Cross harness back",new Vector3(-.04f,-.01f,.22f),new Vector3(.10f,.29f,.055f),Leather).transform.localRotation=Quaternion.Euler(0,0,40);
            var head=Group(chest,"Head",new Vector3(0,.49f,.045f));
            Part(head,PrimitiveType.Sphere,"Skull",Vector3.zero,new Vector3(.48f,.48f,.44f),Fur);
            Part(head,PrimitiveType.Sphere,"Cheeks",new Vector3(0,-.11f,.075f),new Vector3(.47f,.26f,.42f),LightFur);
            Part(head,PrimitiveType.Sphere,"Long muzzle",new Vector3(0,-.06f,.29f),new Vector3(.26f,.19f,.40f),LightFur);
            Part(head,PrimitiveType.Sphere,"Nose",new Vector3(0,-.025f,.48f),new Vector3(.17f,.12f,.095f),DarkFur);
            Part(head,PrimitiveType.Sphere,"Lower jaw",new Vector3(0,-.16f,.28f),new Vector3(.23f,.10f,.32f),DarkFur);
            for(int side=-1;side<=1;side+=2){
                var ear=Group(head,side<0?"Ear L":"Ear R",new Vector3(side*.17f,.17f,-.025f));
                ear.localRotation=Quaternion.Euler(0,0,-side*14);
                Wedge(ear,"Ear",new Vector3(0,0,0),new Vector3(.19f,.29f,.15f),Fur);
                Wedge(ear,"Inner ear",new Vector3(0,.025f,.075f),new Vector3(.11f,.19f,.025f),new Color(.64f,.49f,.44f));
                Part(head,PrimitiveType.Sphere,"Eye socket",new Vector3(side*.15f,.045f,.182f),new Vector3(.13f,.09f,.065f),DarkFur);
                Part(head,PrimitiveType.Sphere,"Amber eye",new Vector3(side*.15f,.05f,.218f),new Vector3(.065f,.05f,.026f),new Color(1,.72f,.26f));
                Part(head,PrimitiveType.Sphere,"Pupil",new Vector3(side*.145f,.05f,.232f),new Vector3(.024f,.044f,.014f),Color.black);
                var cheek=Wedge(head,"Cheek tuft",new Vector3(side*.17f,-.09f,-.025f),new Vector3(.18f,.23f,.20f),LightFur);
                cheek.transform.localRotation=Quaternion.Euler(0,0,side*135);
            }
            var arms=new Transform[2]; var legs=new Transform[2];
            for(int i=0;i<2;i++){
                int side=i==0?-1:1;
                var arm=Group(chest,side<0?"Left shoulder":"Right shoulder",new Vector3(side*.34f,.13f,0));arms[i]=arm;
                arm.localRotation=Quaternion.Euler(0,0,side*8);
                Part(arm,PrimitiveType.Capsule,"Upper arm",new Vector3(0,-.16f,0),new Vector3(.21f,.22f,.23f),Fur);
                var fore=Group(arm,"Elbow",new Vector3(0,-.35f,.018f));
                Part(fore,PrimitiveType.Capsule,"Forearm",new Vector3(0,-.10f,0),new Vector3(.19f,.17f,.20f),Fur);
                Part(fore,PrimitiveType.Capsule,"Bracer",new Vector3(0,-.15f,0),new Vector3(.21f,.11f,.23f),stars>=2?Steel:Leather);
                Part(fore,PrimitiveType.Sphere,"Hand",new Vector3(0,-.28f,.035f),new Vector3(.18f,.21f,.19f),DarkFur);
                if(stars>=1){
                    Part(arm,PrimitiveType.Sphere,"Shoulder armour",new Vector3(0,.015f,.01f),new Vector3(.36f,.27f,.37f),stars>=3?Steel:Gold);
                    Part(arm,PrimitiveType.Sphere,"Armour rim",new Vector3(side*.035f,-.08f,.045f),new Vector3(.33f,.09f,.34f),Gold);
                }
                if(i==1) Sword(fore,new Vector3(.01f,-.29f,.11f),stars,magic);
                var leg=Group(r,side<0?"Left hip":"Right hip",new Vector3(side*.16f,1.00f,0));legs[i]=leg;
                Part(leg,PrimitiveType.Capsule,"Thigh",new Vector3(0,-.21f,0),new Vector3(.24f,.24f,.25f),Fur);
                var knee=Group(leg,"Knee",new Vector3(0,-.44f,.018f));
                Part(knee,PrimitiveType.Capsule,"Shin",new Vector3(0,-.18f,-.025f),new Vector3(.20f,.21f,.20f),DarkFur);
                Part(knee,PrimitiveType.Capsule,"Greave",new Vector3(0,-.23f,0),new Vector3(.22f,.19f,.23f),stars>=2?Steel:Leather);
                Part(knee,PrimitiveType.Sphere,"Paw",new Vector3(0,-.46f,.10f),new Vector3(.27f,.16f,.40f),LightFur);
                for(int claw=0;claw<3;claw++) Part(knee,PrimitiveType.Sphere,"Claw",new Vector3((claw-1)*.07f,-.47f,.28f),new Vector3(.045f,.04f,.08f),DarkFur);
            }
            var tail=Group(hips,"Tail",new Vector3(0,-.07f,-.15f));
            Part(tail,PrimitiveType.Capsule,"Tail base",new Vector3(0,-.17f,-.23f),new Vector3(.17f,.28f,.17f),Fur).transform.localRotation=Quaternion.Euler(45,0,0);
            Part(tail,PrimitiveType.Sphere,"Tail tip",new Vector3(0,-.39f,-.42f),new Vector3(.15f,.31f,.14f),LightFur).transform.localRotation=Quaternion.Euler(40,0,0);
            if(stars>=2){
                Part(chest,PrimitiveType.Sphere,"Breastplate",new Vector3(0,-.06f,.20f),new Vector3(.51f,.37f,.18f),Steel);
                var crest=Part(chest,PrimitiveType.Cube,"Chest crystal",new Vector3(0,.085f,.31f),new Vector3(.12f,.12f,.055f),magic);
                crest.transform.localRotation=Quaternion.Euler(0,0,45);
            }
            if(stars>=3){
                var tabard=Part(hips,PrimitiveType.Cube,"Blue tabard",new Vector3(0,-.25f,.195f),new Vector3(.22f,.52f,.05f),Cloth);
                tabard.transform.localRotation=Quaternion.Euler(8,0,0);
                Part(hips,PrimitiveType.Cube,"Tabard border",new Vector3(0,-.51f,.16f),new Vector3(.23f,.06f,.06f),Gold);
            }
            Transform cape=null;
            if(stars>=3){
                cape=Group(chest,"Cape anchor",new Vector3(0,.23f,-.24f));
                Part(cape,PrimitiveType.Cube,"Cape cloth",new Vector3(0,-.46f,-.07f),new Vector3(.51f,.98f,.065f),Cloth).transform.localRotation=Quaternion.Euler(7,0,0);
                Part(cape,PrimitiveType.Cube,"Cape border",new Vector3(0,-.94f,-.13f),new Vector3(.53f,.07f,.07f),Gold);
            }
            if(stars>=4){
                for(int side=-1;side<=1;side+=2) {
                    var plate=Part(chest,PrimitiveType.Cube,"Gold crest",new Vector3(side*.225f,.23f,.18f),new Vector3(.14f,.25f,.085f),Gold);plate.transform.localRotation=Quaternion.Euler(0,0,side*28);
                }
            }
            if(stars>=5){
                for(int i=0;i<6;i++){
                    float a=i*Mathf.PI/3;
                    var spark=Part(chest,PrimitiveType.Cube,"Element jewel",new Vector3(Mathf.Cos(a)*.38f,.2f+Mathf.Sin(a)*.15f,-.13f),new Vector3(.085f,.085f,.085f),magic);
                    spark.transform.localRotation=Quaternion.Euler(45,45,0);
                }
            }
            var idle=r.gameObject.AddComponent<WolfIdleAnimation>();idle.Initialize(chest,head,tail,cape,arms);
            if(stars>0&&element>=0)r.gameObject.AddComponent<HeroElementEffects>().Initialize(stars,element,null);
            return r.gameObject;
        }
        private static void Sword(Transform owner,Vector3 pos,int stars,Color magic)
        {
            var g=Group(owner,"Sword grip",pos); g.localRotation=Quaternion.Euler(-25,0,-9);
            Part(g,PrimitiveType.Cylinder,"Handle",new Vector3(0,-.015f,0),new Vector3(.07f,.14f,.07f),Leather);
            Part(g,PrimitiveType.Cube,"Guard",new Vector3(0,-.13f,0),new Vector3(.29f,.07f,.11f),stars>=1?Gold:Steel);
            Part(g,PrimitiveType.Cube,"Blade",new Vector3(0,-.45f,0),new Vector3(.12f,.60f,.045f),Steel);
            var tip=Wedge(g,"Blade tip",new Vector3(0,-.73f,0),new Vector3(.12f,.16f,.046f),Steel); tip.transform.localRotation=Quaternion.Euler(0,0,180);
            if(stars>=2) Part(g,PrimitiveType.Cube,"Rune inlay",new Vector3(0,-.43f,.026f),new Vector3(.025f,.50f,.007f),magic);
            if(stars>=4) Part(g,PrimitiveType.Sphere,"Hilt jewel",new Vector3(0,-.13f,.064f),new Vector3(.08f,.08f,.04f),magic);
        }
        private static Transform Group(Transform parent,string name,Vector3 p){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=p;return g.transform;}
        private static GameObject Part(Transform parent,PrimitiveType primitive,string name,Vector3 p,Vector3 scale,Color c){
            var obj=GameObject.CreatePrimitive(primitive);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=p;obj.transform.localScale=scale;
            obj.GetComponent<Renderer>().sharedMaterial=WorldBuilder.MaterialFor(c);var col=obj.GetComponent<Collider>();if(col!=null)Object.Destroy(col);return obj;
        }
        private static GameObject Wedge(Transform parent,string name,Vector3 p,Vector3 size,Color col)
        {
            if(wedge==null){
                wedge=new Mesh();wedge.name="Wolf triangular detail";
                var source=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(0,1,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(0,1,.5f)};
                int[] idx={0,2,1,3,4,5,0,3,5,0,5,2,1,2,5,1,5,4,0,1,4,0,4,3};var v=new Vector3[idx.Length];var tri=new int[idx.Length];
                for(int i=0;i<idx.Length;i++){v[i]=source[idx[i]];tri[i]=i;}wedge.vertices=v;wedge.triangles=tri;wedge.RecalculateNormals();wedge.RecalculateBounds();
            }
            var obj=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(parent,false);obj.transform.localPosition=p;obj.transform.localScale=size;
            obj.GetComponent<MeshFilter>().sharedMesh=wedge;obj.GetComponent<MeshRenderer>().sharedMaterial=WorldBuilder.MaterialFor(col);return obj;
        }
    }
}
