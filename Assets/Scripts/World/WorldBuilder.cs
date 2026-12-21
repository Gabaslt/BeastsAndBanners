using System;
using System.Collections.Generic;
using UnityEngine;
using BeastsAndBanners.Heroes;
using Object = UnityEngine.Object;

namespace BeastsAndBanners.World
{
    /// <summary>Original, fully three-dimensional village geometry. No remote assets required.</summary>
    public static class WorldBuilder
    {
        private static readonly Dictionary<Color32, Material> Materials = new Dictionary<Color32, Material>();
        private static readonly Color Stone = new Color(.39f,.43f,.46f);
        private static readonly Color StoneLight = new Color(.60f,.62f,.56f);
        private static readonly Color Wood = new Color(.37f,.22f,.12f);
        private static readonly Color Timber = new Color(.67f,.43f,.24f);
        private static readonly Color Plaster = new Color(.84f,.76f,.58f);
        private static readonly Color Slate = new Color(.14f,.27f,.32f);
        private static readonly Color Bronze = new Color(.76f,.48f,.20f);
        private static readonly Color Grass = new Color(.31f,.46f,.28f);
        private static readonly Color Glass = new Color(.18f,.72f,.76f);
        private static Mesh roofMesh;
        private static Material template;

        public static void Build(Transform root)
        {
            var rand = new System.Random(4242);
            Make(PrimitiveType.Cube,"Kingdom ground",root,new Vector3(0,-.22f,0),new Vector3(16,.44f,15),Grass);
            // A readable central avenue and branching paths, using slightly irregular pavers.
            for(int i=-6;i<=6;i++) {
                Make(PrimitiveType.Cube,"Avenue",root,new Vector3(0,.018f,i),new Vector3(1.2f,.05f,.96f),new Color(.57f,.49f,.35f));
                for(int j=-1;j<=1;j++)
                    Make(PrimitiveType.Cube,"Paving stone",root,new Vector3(j*.35f,.055f,i+.11f),new Vector3(.30f,.04f,.44f),StoneLight);
            }
            for(int i=-6;i<=6;i++) {
                if(Mathf.Abs(i)<1) continue;
                Make(PrimitiveType.Cube,"Cross path",root,new Vector3(i,.02f,-1),new Vector3(.97f,.05f,1.08f),new Color(.56f,.48f,.34f));
            }
            BuildKeep(root,new Vector3(0,0,2.65f));
            BuildBarracks(root,new Vector3(-3.2f,0,-1.95f));
            BuildFarm(root,new Vector3(3.2f,0,-2.25f));
            BuildMill(root,new Vector3(3.5f,0,2.3f));
            BuildForge(root,new Vector3(-3.5f,0,2.5f));
            BuildAcademy(root,new Vector3(-4.4f,0,4.75f));
            BuildHospital(root,new Vector3(4.4f,0,4.75f));
            BuildQuarry(root,new Vector3(-3.9f,0,-4.75f));
            for(int i=0;i<10;i++) {
                float x=-6.8f+i*1.45f;
                Tree(root,new Vector3(x,0,6.35f),.8f+(float)rand.NextDouble()*.45f);
                if(i!=4&&i!=5) Tree(root,new Vector3(x,0,-6.35f),.65f+(float)rand.NextDouble()*.35f);
            }
            for(int i=0;i<6;i++){
                Tree(root,new Vector3(-7.0f,0,-4.4f+i*1.65f),.78f+(float)rand.NextDouble()*.36f);
                Tree(root,new Vector3(7.0f,0,-4.4f+i*1.65f),.78f+(float)rand.NextDouble()*.36f);
            }
            for(int i=0;i<34;i++){
                float x=(float)(rand.NextDouble()*13-6.5), z=(float)(rand.NextDouble()*11.8-5.9);
                if(Mathf.Abs(x)<1.5f || Mathf.Abs(z+1)<1.1f ||
                   (Mathf.Abs(x)<2f&&z>0f&&z<5f) ||
                   (Mathf.Abs(x)>1.3f&&Mathf.Abs(x)<5.5f&&z>-4.5f&&z<4.8f)) continue;
                var rocks=Group(root,"Mossy stones",new Vector3(x,0,z),.81f);
                if(!CityMeshVisual.TryAttach(rocks,"MossRock",.32f))Make(PrimitiveType.Sphere,"Mossy rock",rocks,new Vector3(0,.11f,0),new Vector3(.42f,.24f,.35f),Color.Lerp(Stone,Grass,.4f));
                for(int p=0;p<3;p++) Make(PrimitiveType.Capsule,"Grass tuft",root,new Vector3(x+.17f*p,.09f,z+.2f),new Vector3(.07f,.14f,.07f),new Color(.43f,.60f,.29f));
            }
            for(int z=-4;z<=4;z+=4){ Lantern(root,new Vector3(-.92f,0,z)); Lantern(root,new Vector3(.92f,0,z)); }
            var light=new GameObject("Kingdom Sun").AddComponent<Light>();
            light.transform.SetParent(root,false); light.type=LightType.Directional; light.intensity=1.35f;
            light.color=new Color(1,.91f,.76f); light.shadows=LightShadows.Soft; light.transform.rotation=Quaternion.Euler(48,-35,0);
            RenderSettings.ambientLight=new Color(.53f,.60f,.65f);
            var life=new GameObject("Village life");life.transform.SetParent(root,false);life.AddComponent<VillageLife>().Initialize();
        }

        private static Transform Group(Transform parent,string name,Vector3 pos,float scale=1f)
        {
            var go=new GameObject(name); go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=Vector3.one*scale; return go.transform;
        }
        private static void BuildKeep(Transform root,Vector3 p)
        {
            var g=Group(root,"Town Hall",p,1.13f);
            if(CityMeshVisual.TryAttach(g,"Town Hall",3.45f))return;
            Make(PrimitiveType.Cube,"Keep plinth",g,new Vector3(0,.16f,0),new Vector3(2.8f,.32f,2.25f),Stone);
            Make(PrimitiveType.Cube,"Keep",g,new Vector3(0,1.05f,0),new Vector3(2.25f,1.8f,1.8f),StoneLight);
            Make(PrimitiveType.Cube,"Cornice",g,new Vector3(0,1.94f,0),new Vector3(2.48f,.19f,2.03f),Stone);
            Roof(g,new Vector3(0,2.02f,0),new Vector3(2.65f,.88f,2.20f),Slate);
            for(int side=-1;side<=1;side+=2){
                var tower=Group(g,"Watch turret",new Vector3(side*1.14f,0,.34f),.69f);
                Make(PrimitiveType.Cylinder,"Turret base",tower,new Vector3(0,.2f,0),new Vector3(.94f,.2f,.94f),Stone);
                Make(PrimitiveType.Cylinder,"Turret shaft",tower,new Vector3(0,1.21f,0),new Vector3(.78f,1.08f,.78f),StoneLight);
                Make(PrimitiveType.Cylinder,"Turret collar",tower,new Vector3(0,2.26f,0),new Vector3(.96f,.08f,.96f),Stone);
                Roof(tower,new Vector3(0,2.35f,0),new Vector3(1.12f,.88f,1.15f),Slate);
                Window(tower,new Vector3(0,1.55f,-.40f),.8f);
            }
            Door(g,new Vector3(0,.69f,-.92f),1.28f);
            for(int x=-1;x<=1;x+=2) Window(g,new Vector3(x*.68f,1.4f,-.93f),1);
            Make(PrimitiveType.Cube,"Steps",g,new Vector3(0,.10f,-1.35f),new Vector3(.92f,.2f,.44f),StoneLight);
            Banner(g,new Vector3(-.9f,1.35f,-.96f)); Banner(g,new Vector3(.9f,1.35f,-.96f));
            Make(PrimitiveType.Cylinder,"Crest stem",g,new Vector3(0,3.05f,0),new Vector3(.06f,.22f,.06f),Bronze);
            var gem=Make(PrimitiveType.Cube,"Banner crystal",g,new Vector3(0,3.32f,0),new Vector3(.23f,.23f,.23f),Glass);
            gem.transform.localRotation=Quaternion.Euler(45,0,45);
        }
        private static Transform House(Transform root,string name,Vector3 p,float scale,Color roofColor)
        {
            var g=Group(root,name,p,scale);
            if(CityMeshVisual.TryAttach(g,name,2.42f))return g;
            Make(PrimitiveType.Cube,"Stone sill",g,new Vector3(0,.18f,0),new Vector3(1.82f,.36f,1.52f),Stone);
            Make(PrimitiveType.Cube,"Plaster walls",g,new Vector3(0,.86f,0),new Vector3(1.66f,1.12f,1.38f),Plaster);
            foreach(float x in new[]{-.81f,.81f}) foreach(float z in new[]{-.68f,.68f})
                Make(PrimitiveType.Cube,"Corner oak",g,new Vector3(x,.86f,z),new Vector3(.13f,1.15f,.13f),Wood);
            Make(PrimitiveType.Cube,"Lintel",g,new Vector3(0,1.36f,-.72f),new Vector3(1.76f,.15f,.13f),Wood);
            Make(PrimitiveType.Cube,"Lintel back",g,new Vector3(0,1.36f,.72f),new Vector3(1.76f,.15f,.13f),Wood);
            Roof(g,new Vector3(0,1.42f,0),new Vector3(2.00f,.66f,1.8f),roofColor);
            Door(g,new Vector3(0,.63f,-.72f),.87f);
            Window(g,new Vector3(-.53f,1.01f,-.73f),.76f);
            Window(g,new Vector3(.53f,1.01f,-.73f),.76f);
            Make(PrimitiveType.Cube,"Chimney",g,new Vector3(.56f,1.94f,.34f),new Vector3(.25f,.70f,.25f),Stone);
            Make(PrimitiveType.Cube,"Chimney cap",g,new Vector3(.56f,2.32f,.34f),new Vector3(.34f,.11f,.34f),StoneLight);
            return g;
        }
        private static void BuildBarracks(Transform root,Vector3 p)
        {
            var g=House(root,"Barracks",p,1.12f,new Color(.41f,.24f,.16f));
            Banner(g,new Vector3(.80f,1.0f,-.77f));
            for(int i=0;i<3;i++){
                float x=-.67f+i*.67f;
                Make(PrimitiveType.Cylinder,"Training dummy post",g,new Vector3(x,.37f,-1.35f),new Vector3(.07f,.37f,.07f),Wood);
                Make(PrimitiveType.Capsule,"Straw target",g,new Vector3(x,.75f,-1.35f),new Vector3(.24f,.25f,.24f),new Color(.79f,.61f,.29f));
                Make(PrimitiveType.Cube,"Target arm",g,new Vector3(x,.68f,-1.35f),new Vector3(.45f,.10f,.10f),Wood);
            }
        }
        private static void BuildFarm(Transform root,Vector3 p)
        {
            var g=House(root,"Farm",p+new Vector3(0,0,.7f),.82f,new Color(.66f,.38f,.17f));
            var field=Group(root,"Harvest fields",p+new Vector3(.10f,0,-.8f));
            Make(PrimitiveType.Cube,"Soil",field,new Vector3(0,.035f,0),new Vector3(2.0f,.07f,1.25f),new Color(.37f,.24f,.12f));
            for(int x=0;x<6;x++) for(int z=0;z<4;z++){
                Vector3 cp=new Vector3(-.81f+x*.32f,.18f,-.46f+z*.30f);
                Make(PrimitiveType.Capsule,"Wheat stalk",field,cp,new Vector3(.07f,.15f,.07f),new Color(.82f,.69f,.26f));
                Make(PrimitiveType.Sphere,"Wheat head",field,cp+new Vector3(0,.15f,0),new Vector3(.13f,.17f,.13f),new Color(.94f,.77f,.34f));
            }
            for(int i=0;i<5;i++) Make(PrimitiveType.Cube,"Fence post",field,new Vector3(-1+i*.5f,.22f,-.72f),new Vector3(.08f,.44f,.08f),Wood);
            Make(PrimitiveType.Cube,"Fence rail",field,new Vector3(0,.28f,-.72f),new Vector3(2.1f,.07f,.07f),Timber);
        }
        private static void BuildMill(Transform root,Vector3 p)
        {
            var g=House(root,"Lumber Mill",p,.99f,Slate);
            for(int i=0;i<5;i++) {
                var log=Make(PrimitiveType.Cylinder,"Sawed log",g,new Vector3(-.75f+i*.30f,.19f,-1.15f),new Vector3(.24f,.49f,.24f),Wood);
                log.transform.localRotation=Quaternion.Euler(90,0,0);
            }
            var wheel=Group(g,"Mill wheel",new Vector3(1.11f,.64f,.11f));
            var axle=Make(PrimitiveType.Cylinder,"Axle",wheel,Vector3.zero,new Vector3(.16f,.22f,.16f),Wood);
            axle.transform.localRotation=Quaternion.Euler(0,0,90);
            for(int i=0;i<10;i++){
                float a=i*Mathf.PI*2/10;
                var board=Make(PrimitiveType.Cube,"Wheel spoke",wheel,new Vector3(0,Mathf.Cos(a)*.37f,Mathf.Sin(a)*.37f),new Vector3(.15f,.60f,.10f),Timber);
                board.transform.localRotation=Quaternion.Euler(i*36,0,0);
            }
            wheel.gameObject.AddComponent<MillWheel>();
        }
        private static void BuildForge(Transform root,Vector3 p)
        {
            var g=House(root,"Forge",p,.83f,new Color(.32f,.25f,.22f));
            Make(PrimitiveType.Cube,"Anvil base",g,new Vector3(.62f,.18f,-1.22f),new Vector3(.32f,.36f,.32f),Wood);
            Make(PrimitiveType.Cube,"Anvil",g,new Vector3(.62f,.43f,-1.22f),new Vector3(.54f,.16f,.25f),Stone);
            Make(PrimitiveType.Cube,"Hearth",g,new Vector3(-.55f,.22f,-1.25f),new Vector3(.52f,.44f,.50f),Stone);
            Make(PrimitiveType.Sphere,"Glowing embers",g,new Vector3(-.55f,.47f,-1.25f),new Vector3(.32f,.14f,.32f),new Color(1,.53f,.14f));
        }
        private static void BuildAcademy(Transform root,Vector3 p)
        {
            var g=House(root,"Academy",p,.84f,new Color(.23f,.31f,.45f));
            var mark=Make(PrimitiveType.Cube,"Academy sign",g,new Vector3(0,1.49f,-.97f),new Vector3(.21f,.21f,.09f),Glass);
            mark.transform.localRotation=Quaternion.Euler(0,0,45);
            for(int i=0;i<3;i++) Make(PrimitiveType.Cube,"Book",g,new Vector3(-.52f+.14f*i,.39f,-1.06f),new Vector3(.10f,.23f,.12f),Color.Lerp(Slate,Bronze,i*.5f));
        }
        private static void BuildHospital(Transform root,Vector3 p)
        {
            var g=House(root,"Hospital",p,.86f,new Color(.31f,.50f,.35f));
            Make(PrimitiveType.Cube,"Herbalist emblem",g,new Vector3(0,1.40f,-.9f),new Vector3(.37f,.30f,.06f),Wood);
            Make(PrimitiveType.Cube,"Emblem vertical",g,new Vector3(0,1.40f,-.94f),new Vector3(.07f,.22f,.04f),LightHerb());
            Make(PrimitiveType.Cube,"Emblem horizontal",g,new Vector3(0,1.40f,-.94f),new Vector3(.24f,.07f,.04f),LightHerb());
            for(int i=0;i<3;i++) Make(PrimitiveType.Cylinder,"Herbal planter",g,new Vector3(-.67f+.67f*i,.17f,-1.1f),new Vector3(.25f,.17f,.25f),Timber);
        }
        static Color LightHerb()=>new Color(.74f,.91f,.57f);
        private static void BuildQuarry(Transform root,Vector3 p)
        {
            var g=Group(root,"Quarry",p);
            if(CityMeshVisual.TryAttach(g,"Quarry",1.63f))return;
            Make(PrimitiveType.Cube,"Stone yard",g,new Vector3(0,.08f,0),new Vector3(2.1f,.16f,1.55f),Stone);
            for(int i=0;i<3;i++){
                var block=Make(PrimitiveType.Cube,"Stone block",g,new Vector3(-.66f+.65f*i,.30f,.10f),new Vector3(.51f,.44f,.68f),StoneLight);
                block.transform.localRotation=Quaternion.Euler(0,i*9-8,0);
            }
            Make(PrimitiveType.Cube,"Quarry hoist post",g,new Vector3(.72f,.68f,.52f),new Vector3(.12f,1.35f,.12f),Wood);
            Make(PrimitiveType.Cube,"Quarry hoist beam",g,new Vector3(.30f,1.35f,.52f),new Vector3(.95f,.12f,.12f),Wood);
            Make(PrimitiveType.Cylinder,"Hoist rope",g,new Vector3(-.12f,.96f,.52f),new Vector3(.035f,.37f,.035f),Timber);
        }
        private static void Door(Transform g,Vector3 p,float scale)
        {
            var d=Group(g,"Oak door",p,scale);
            Make(PrimitiveType.Cube,"Frame",d,Vector3.zero,new Vector3(.57f,.87f,.09f),Stone);
            Make(PrimitiveType.Cube,"Door panel",d,new Vector3(0,-.01f,-.055f),new Vector3(.43f,.75f,.085f),Wood);
            for(int i=0;i<3;i++) Make(PrimitiveType.Cube,"Plank",d,new Vector3(-.145f+i*.145f,0,-.101f),new Vector3(.13f,.70f,.025f),Timber);
            Make(PrimitiveType.Sphere,"Bronze knob",d,new Vector3(.13f,-.06f,-.13f),new Vector3(.065f,.065f,.05f),Bronze);
        }
        private static void Window(Transform g,Vector3 p,float scale)
        {
            var w=Group(g,"Window",p,scale);
            Make(PrimitiveType.Cube,"Sill",w,Vector3.zero,new Vector3(.38f,.43f,.07f),Wood);
            Make(PrimitiveType.Cube,"Glass",w,new Vector3(0,0,-.043f),new Vector3(.29f,.34f,.025f),Glass);
            Make(PrimitiveType.Cube,"Mullion",w,new Vector3(0,0,-.062f),new Vector3(.045f,.34f,.025f),Wood);
            Make(PrimitiveType.Cube,"Transom",w,new Vector3(0,0,-.062f),new Vector3(.29f,.045f,.025f),Wood);
        }
        private static void Banner(Transform g,Vector3 p)
        {
            Make(PrimitiveType.Cube,"Banner cloth",g,p,new Vector3(.25f,.58f,.035f),new Color(.09f,.34f,.40f));
            Make(PrimitiveType.Cube,"Bronze trim",g,p+new Vector3(0,-.25f,-.025f),new Vector3(.25f,.055f,.035f),Bronze);
            var crest=Make(PrimitiveType.Cube,"Banner diamond",g,p+new Vector3(0,.06f,-.025f),new Vector3(.115f,.115f,.035f),Bronze);
            crest.transform.localRotation=Quaternion.Euler(0,0,45);
        }
        private static void Lantern(Transform root,Vector3 p)
        {
            var g=Group(root,"Trail lantern",p);
            Make(PrimitiveType.Cylinder,"Stone base",g,new Vector3(0,.09f,0),new Vector3(.25f,.09f,.25f),Stone);
            Make(PrimitiveType.Cylinder,"Post",g,new Vector3(0,.39f,0),new Vector3(.055f,.36f,.055f),Wood);
            Make(PrimitiveType.Cube,"Lantern",g,new Vector3(0,.78f,0),new Vector3(.21f,.23f,.21f),new Color(1,.73f,.26f));
            Roof(g,new Vector3(0,.91f,0),new Vector3(.29f,.15f,.29f),Slate);
        }
        private static void Tree(Transform root,Vector3 p,float scale)
        {
            var g=Group(root,"Alpine cedar",p,scale);
            if(CityMeshVisual.TryAttach(g,Mathf.FloorToInt(Mathf.Abs(p.x*13+p.z*7))%2==0?"PineA":"PineB",2.32f))return;
            Make(PrimitiveType.Cylinder,"Trunk",g,new Vector3(0,.5f,0),new Vector3(.18f,.50f,.18f),Wood);
            for(int i=0;i<3;i++){
                float s=1-i*.21f;
                var crown=Make(PrimitiveType.Sphere,"Crown",g,new Vector3(0,.85f+i*.38f,0),new Vector3(1.08f*s,.70f,1.05f*s),Color.Lerp(new Color(.16f,.33f,.25f),new Color(.36f,.53f,.29f),i*.32f));
            }
        }
        private static GameObject Roof(Transform t,Vector3 pos,Vector3 scale,Color c)
        {
            var o=new GameObject("Gabled roof",typeof(MeshFilter),typeof(MeshRenderer)); o.transform.SetParent(t,false);
            o.transform.localPosition=pos; o.transform.localScale=scale;
            if(roofMesh==null){
                var verts=new Vector3[]{new Vector3(-.5f,0,-.5f), new Vector3(.5f,0,-.5f),new Vector3(0,1,-.5f),new Vector3(-.5f,0,.5f),new Vector3(.5f,0,.5f),new Vector3(0,1,.5f)};
                // Duplicate vertices per triangle to give clear architectural edges and flat face normals.
                var indices=new[]{0,2,1,3,4,5,0,3,5,0,5,2,1,2,5,1,5,4,0,1,4,0,4,3};
                var flat=new Vector3[indices.Length];var tris=new int[indices.Length];
                for(int i=0;i<indices.Length;i++){flat[i]=verts[indices[i]];tris[i]=i;}
                roofMesh=new Mesh(); roofMesh.name="Original gabled roof";roofMesh.vertices=flat;roofMesh.triangles=tris;roofMesh.RecalculateNormals();roofMesh.RecalculateBounds();
            }
            o.GetComponent<MeshFilter>().sharedMesh=roofMesh; o.GetComponent<Renderer>().sharedMaterial=MaterialFor(c); return o;
        }
        internal static Material MaterialFor(Color c)
        {
            var k=(Color32)c;
            if(!Materials.TryGetValue(k,out var m)||m==null){
                if(template==null)template=Resources.Load<Material>("RuntimeVillageMaterial");
                if(template!=null)m=new Material(template);
                else{var shader=Shader.Find("Standard")??Shader.Find("Diffuse");m=new Material(shader);}
                m.color=c;
                if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.15f);
                if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.15f);
                Materials[k]=m;
            }return m;
        }
        private static GameObject Make(PrimitiveType type,string name,Transform parent,Vector3 pos,Vector3 scale,Color color)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=MaterialFor(color);
            var collider=go.GetComponent<Collider>();if(collider!=null) Object.Destroy(collider);return go;
        }
    }
}
