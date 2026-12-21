using System.Collections.Generic;
using UnityEngine;
using BeastsAndBanners.Core;
using BeastsAndBanners.Combat;
namespace BeastsAndBanners.World
{
    public sealed class WorldMapView:MonoBehaviour
    {
        readonly List<WorldNode> nodes=new List<WorldNode>();
        Transform marchMarker,miniArmy;
        readonly Transform[] marchTroopRoots=new Transform[4];
        readonly TroopMeshVisual[] marchTroops=new TroopMeshVisual[4];
        readonly Transform[] routeDashes=new Transform[16];
        int troopMask=-1;
        string routeId="";
        bool routeActive;
        GameState state;
        System.Func<long> viewClock;
        static readonly Color Meadow=new Color(.32f,.48f,.30f),Forest=new Color(.18f,.35f,.25f),
        Earth=new Color(.57f,.46f,.30f),Stone=new Color(.53f,.59f,.56f),Wood=new Color(.43f,.26f,.14f),Blue=new Color(.07f,.36f,.50f),Gold=new Color(.87f,.59f,.25f);
        public void Initialize()
        {
            var ground=Shape(transform,PrimitiveType.Cube,"Valley terrain",new Vector3(0,-.29f,0),new Vector3(19,.58f,18),Meadow);
            for(int x=-8;x<=8;x+=2)for(int z=-8;z<=8;z+=2){
                float tint=Mathf.PerlinNoise((x+10)*.14f,(z+10)*.14f);
                Color c=Color.Lerp(Forest,Meadow,.25f+.75f*tint);
                Shape(transform,PrimitiveType.Cube,"Terrain patch",new Vector3(x,-.025f,z),new Vector3(1.97f,.055f,1.97f),c);
            }
            // Roads radiate from the home settlement toward the actual catalogued destinations.
            foreach(var site in WorldCatalog.Sites){
                Vector3 destination=new Vector3(site.X,.032f,site.Z);
                Road(Vector3.zero,destination,.25f);
            }
            var home=Group(transform,"Home",Vector3.zero);
            Shape(home,PrimitiveType.Cylinder,"Home platform",new Vector3(0,.04f,0),new Vector3(1.75f,.045f,1.75f),Blue);
            Keep(home,false);
            Label(home,"Homestead",new Vector3(0,1.8f,0),.16f);
            foreach(var site in WorldCatalog.Sites)CreateNode(site);
            var rand=new System.Random(10903);
            for(int i=0;i<100;i++){
                float x=(float)(rand.NextDouble()*17.6-8.8),z=(float)(rand.NextDouble()*16.6-8.3);
                bool blocked=x*x+z*z<4.1f;
                foreach(var site in WorldCatalog.Sites){float dx=site.X-x,dz=site.Z-z;if(dx*dx+dz*dz<2.0f){blocked=true;break;}}
                if(blocked)continue;
                if(i%4==0){Shape(transform,PrimitiveType.Sphere,"Rock",new Vector3(x,.07f,z),new Vector3(.58f,.33f,.50f),Stone);}
                else Tree(transform,new Vector3(x,0,z),.46f+(float)rand.NextDouble()*.30f);
            }
            // Mountain silhouettes along the far corners.
            for(int i=0;i<7;i++){
                float x=-8.9f+i*2.9f;
                Shape(transform,PrimitiveType.Sphere,"Highland ridge",new Vector3(x,-.1f,8.9f),new Vector3(2.9f,1.5f,1.3f),new Color(.37f,.45f,.45f));
            }
            marchMarker=Group(transform,"Expedition",new Vector3(0,.15f,0));
            Shape(marchMarker,PrimitiveType.Cylinder,"Expedition base",new Vector3(0,.05f,0),new Vector3(.45f,.055f,.45f),Gold);
            Shape(marchMarker,PrimitiveType.Cylinder,"Banner pole",new Vector3(0,.43f,0),new Vector3(.055f,.42f,.055f),Wood);
            Shape(marchMarker,PrimitiveType.Cube,"Expedition flag",new Vector3(.14f,.75f,0),new Vector3(.29f,.21f,.05f),Blue);
            miniArmy=Group(marchMarker,"Marching units",Vector3.zero);
            for(int i=0;i<4;i++){
                var mini=Group(miniArmy,"Formation troop "+i,new Vector3((i%2==0?-.20f:.20f),0,i<2?-.16f:.10f));
                mini.localScale=Vector3.one*.30f;marchTroopRoots[i]=mini;
                if(!TroopMeshVisual.TryAttach(mini,i,0,out marchTroops[i]))
                    Shape(mini,PrimitiveType.Capsule,"Unit marker",Vector3.up*.45f,Vector3.one*.32f,Blue);
                mini.gameObject.SetActive(false);
            }
            var route=Group(transform,"Selected expedition route",Vector3.zero);
            for(int i=0;i<routeDashes.Length;i++){
                routeDashes[i]=Shape(route,PrimitiveType.Cube,"Route dash",Vector3.zero,new Vector3(.055f,.018f,.25f),Gold).transform;
                routeDashes[i].gameObject.SetActive(false);
            }
            marchMarker.gameObject.SetActive(false);
            var sun=new GameObject("Valley sun").AddComponent<Light>();sun.transform.SetParent(transform,false);sun.type=LightType.Directional;sun.color=new Color(1,.92f,.78f);sun.intensity=1.2f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(43,-33,0);
        }
        public void Refresh(GameState s,string selected,System.Func<long> clock=null){
            state=s;viewClock=clock;foreach(var n in nodes){n.SetSelected(n.Site.Id==selected);n.Refresh(s);}
            UpdateRoute(s.march.Active?s.march.siteId:selected,s.march.Active);UpdateMarker();
        }
        void Update(){if(state!=null&&state.march.Active)UpdateMarker();}
        void UpdateMarker(){
            if(marchMarker==null||state==null)return;var m=state.march;var site=WorldCatalog.Find(m.siteId);
            marchMarker.gameObject.SetActive(m.Active&&site!=null);if(!m.Active||site==null)return;
            long now=viewClock!=null?viewClock():GameManager.Now;float fraction;
            if(m.phase==1){fraction=Mathf.Clamp01((float)((double)(now-m.departure)/System.Math.Max(1,m.arrival-m.departure)));}
            else{long begin=m.returnStart>0?m.returnStart:m.arrival;float portion=m.recalled?m.returnFraction:1;fraction=portion*(1-Mathf.Clamp01((float)((double)(now-begin)/System.Math.Max(1,m.returnAt-begin))));}
            marchMarker.localPosition=new Vector3(site.X*fraction,.10f,site.Z*fraction);
            Vector3 direction=new Vector3(site.X,0,site.Z)*(m.phase==1?1:-1);
            if(direction.sqrMagnitude>.0001f)marchMarker.localRotation=Quaternion.LookRotation(direction);
            RefreshMarchFormation(m);
            float cycle=(Time.unscaledTime*.8f)%1f;
            for(int i=0;i<4;i++)if(marchTroopRoots[i].gameObject.activeSelf)marchTroops[i]?.MarchPose(cycle,i*.17f);
        }
        void RefreshMarchFormation(MarchState m){
            int mask=0;
            if(m.infantry+m.woundedInfantry>0)mask|=1;
            if(m.cavalry+m.woundedCavalry>0)mask|=2;
            if(m.archers+m.woundedArchers>0)mask|=4;
            if(m.siege+m.woundedSiege>0)mask|=8;
            if(mask==troopMask)return;troopMask=mask;
            for(int i=0;i<4;i++)marchTroopRoots[i].gameObject.SetActive((mask&(1<<i))!=0);
        }
        void UpdateRoute(string id,bool active){
            if(routeId==id&&routeActive==active)return;routeId=id;routeActive=active;
            var site=WorldCatalog.Find(id);int count=site==null?0:Mathf.Clamp(Mathf.CeilToInt(new Vector2(site.X,site.Z).magnitude/0.48f),2,routeDashes.Length);
            for(int i=0;i<routeDashes.Length;i++){
                var dash=routeDashes[i];bool visible=i<count;dash.gameObject.SetActive(visible);if(!visible)continue;
                Vector3 direction=new Vector3(site.X,0,site.Z);float f=(i+.5f)/count;
                dash.localPosition=direction*f+Vector3.up*.061f;
                dash.localRotation=Quaternion.LookRotation(direction);
                dash.localScale=new Vector3(active ? .092f : .062f,.018f,direction.magnitude/count*.60f);
                dash.GetComponent<Renderer>().sharedMaterial=WorldBuilder.MaterialFor(active?new Color(.98f,.70f,.24f):new Color(.38f,.74f,.86f));
            }
        }
        void CreateNode(WorldSite site){
            var g=Group(transform,site.Id,new Vector3(site.X,0,site.Z));
            var pad=Shape(g,PrimitiveType.Cylinder,"Site pad",new Vector3(0,.045f,0),new Vector3(1.48f,.06f,1.48f),Gold).GetComponent<Renderer>();
            switch(site.Kind){
                case SiteKind.Camp:Keep(g,true);break;
                case SiteKind.Hunt:
                    for(int i=0;i<3;i++)Beast(g,new Vector3((i-1)*.37f,0,(i%2)*.3f));
                    break;
                case SiteKind.Food:
                    for(int i=0;i<5;i++){
                        float a=i*6.283f/5;Vector3 p=new Vector3(Mathf.Cos(a)*.36f,.27f,Mathf.Sin(a)*.36f);
                        Shape(g,PrimitiveType.Sphere,"Berry shrub",p,new Vector3(.34f,.4f,.34f),new Color(.43f,.61f,.29f));
                        Shape(g,PrimitiveType.Sphere,"Fruit",p+new Vector3(.06f,.16f,0),new Vector3(.13f,.13f,.13f),new Color(.88f,.50f,.17f));
                    }break;
                case SiteKind.Wood:
                    Tree(g,new Vector3(-.28f,.03f,0),.7f);Tree(g,new Vector3(.27f,.03f,.12f),.55f);break;
                case SiteKind.Stone:
                case SiteKind.Gold:
                    for(int i=0;i<4;i++){
                        var c=site.Kind==SiteKind.Gold?Gold:Stone;
                        Shape(g,PrimitiveType.Cube,"Deposit",new Vector3(-.29f+.20f*i,.24f+.07f*(i%2),.1f*(i%2)),new Vector3(.25f,.48f,.32f),c).transform.localRotation=Quaternion.Euler(9*i,24*i,0);
                    }break;
            }
            var label=Label(g,site.Name,new Vector3(0,1.57f,0),.12f);
            var n=g.gameObject.AddComponent<WorldNode>();n.Initialize(site,pad,label);nodes.Add(n);
        }
        void Road(Vector3 source,Vector3 destination,float width){
            Vector3 diff=destination-source;var road=Shape(transform,PrimitiveType.Cube,"Valley road",(source+destination)*.5f+Vector3.up*.025f,new Vector3(width,.02f,diff.magnitude),Earth);
            road.transform.localRotation=Quaternion.LookRotation(diff.normalized,Vector3.up);
        }
        void Keep(Transform parent,bool camp){
            Color accent=camp?new Color(.53f,.21f,.16f):Blue;
            Shape(parent,PrimitiveType.Cube,"Keep base",new Vector3(0,.29f,0),new Vector3(.83f,.46f,.79f),Stone);
            Shape(parent,PrimitiveType.Cube,"Keep hall",new Vector3(0,.70f,0),new Vector3(.69f,.55f,.60f),Wood);
            Shape(parent,PrimitiveType.Cube,"Roof",new Vector3(0,1.03f,0),new Vector3(.84f,.16f,.76f),accent);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                Shape(parent,PrimitiveType.Cube,"Tower",new Vector3(x*.44f,.43f,z*.39f),new Vector3(.22f,.75f,.21f),Stone);
                Shape(parent,PrimitiveType.Cube,"Tower cap",new Vector3(x*.44f,.85f,z*.39f),new Vector3(.27f,.14f,.28f),accent);
            }
            Shape(parent,PrimitiveType.Cylinder,"Flagstaff",new Vector3(0,1.18f,0),new Vector3(.045f,.21f,.045f),Wood);
            Shape(parent,PrimitiveType.Cube,"Flag",new Vector3(.14f,1.33f,0),new Vector3(.29f,.17f,.04f),accent);
        }
        static void Beast(Transform g,Vector3 p){
            var b=Group(g,"Wild creature",p);var hide=new Color(.43f,.34f,.25f);
            Shape(b,PrimitiveType.Capsule,"Body",new Vector3(0,.31f,0),new Vector3(.29f,.35f,.23f),hide).transform.localRotation=Quaternion.Euler(90,0,0);
            Shape(b,PrimitiveType.Sphere,"Head",new Vector3(0,.37f,.22f),new Vector3(.24f,.22f,.25f),hide);
            Shape(b,PrimitiveType.Sphere,"Muzzle",new Vector3(0,.30f,.34f),new Vector3(.16f,.13f,.18f),Wood);
            for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)
                Shape(b,PrimitiveType.Cube,"Leg",new Vector3(x*.085f,.16f,z*.125f),new Vector3(.075f,.28f,.075f),hide);
        }
        static void Tree(Transform g,Vector3 p,float scale){
            var r=Group(g,"Fir",p);r.localScale=Vector3.one*scale;
            if(CityMeshVisual.TryAttach(r,Mathf.FloorToInt(Mathf.Abs(p.x*11+p.z*5))%2==0?"PineA":"PineB",1.54f))return;
            Shape(r,PrimitiveType.Cylinder,"Trunk",new Vector3(0,.34f,0),new Vector3(.13f,.35f,.13f),Wood);
            for(int i=0;i<3;i++)Shape(r,PrimitiveType.Sphere,"Canopy",new Vector3(0,.62f+i*.25f,0),new Vector3(.73f-i*.17f,.58f,.71f-i*.17f),Color.Lerp(Forest,Meadow,i*.21f));
        }
        TextMesh Label(Transform parent,string text,Vector3 p,float size){
            var g=new GameObject("Site name");g.transform.SetParent(parent,false);g.transform.localPosition=p;
            var t=g.AddComponent<TextMesh>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.fontSize=42;t.characterSize=size/4.2f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=Color.white;t.text=text;
            g.GetComponent<Renderer>().sharedMaterial=t.font.material;g.AddComponent<WorldBillboard>();return t;
        }
        internal static Transform Group(Transform parent,string name,Vector3 p){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=p;return g.transform;}
        internal static GameObject Shape(Transform parent,PrimitiveType type,string name,Vector3 p,Vector3 scale,Color c){
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;
            g.GetComponent<Renderer>().sharedMaterial=WorldBuilder.MaterialFor(c);var col=g.GetComponent<Collider>();if(col!=null)Destroy(col);return g;
        }
    }
}
