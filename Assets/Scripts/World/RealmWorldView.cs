using System;
using System.Collections.Generic;
using UnityEngine;
using BeastsAndBanners.Online;
using BeastsAndBanners.Combat;

namespace BeastsAndBanners.World
{
    /// <summary>Bounded, authoritative nearby world. Rendering never resolves a march or ownership.</summary>
    public sealed class RealmWorldView:MonoBehaviour
    {
        const float Scale=.72f;
        readonly Dictionary<string,RealmMapNode> nodes=new Dictionary<string,RealmMapNode>();
        readonly Dictionary<int,RealmRallyMarker> rallyMarkers=new Dictionary<int,RealmRallyMarker>();
        readonly Transform[] dashes=new Transform[32],units=new Transform[4];
        readonly TroopMeshVisual[] visuals=new TroopMeshVisual[4];
        readonly Color meadow=new Color(.30f,.42f,.25f),forest=new Color(.13f,.25f,.17f),gold=new Color(.92f,.63f,.26f),blue=new Color(.09f,.42f,.65f),allied=new Color(.25f,.59f,.38f),rival=new Color(.62f,.20f,.18f),neutral=new Color(.43f,.46f,.43f);
        Transform marker;
        RealmResponse current;
        Func<long> clock;
        string selection="";
        int mask=-1;
        public void Initialize(){
            WorldMapView.Shape(transform,PrimitiveType.Cube,"Realm ground",new Vector3(0,-.25f,0),new Vector3(33,.5f,33),meadow);
            // Rounded, low-frequency terrain color variation. Shared palettes avoid per-tile material instances.
            for(int x=-15;x<=15;x+=3)for(int z=-15;z<=15;z+=3){
                float shade=Mathf.Round(Mathf.PerlinNoise((x+23)*.12f,(z+23)*.12f)*5)/5;
                WorldMapView.Shape(transform,PrimitiveType.Cube,"Terrain",new Vector3(x,.009f,z),new Vector3(3,.02f,3),Color.Lerp(forest,meadow,.35f+shade*.65f));
            }
            // Border scenery is outside the reachable circle, so never intersects a selectable city.
            for(int i=0;i<28;i++){
                float a=i*Mathf.PI*2/28;float r=14.5f+(i%3)*.47f;
                var tree=WorldMapView.Group(transform,"Border pine",new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r));
                CityMeshVisual.TryAttach(tree,i%2==0?"PineA":"PineB",.9f+(i%4)*.22f);
            }
            for(int i=0;i<dashes.Length;i++){
                dashes[i]=WorldMapView.Shape(transform,PrimitiveType.Cube,"March route",Vector3.zero,new Vector3(.08f,.025f,.30f),gold).transform;
                dashes[i].gameObject.SetActive(false);
            }
            marker=WorldMapView.Group(transform,"Realm expedition",Vector3.zero);
            WorldMapView.Shape(marker,PrimitiveType.Cylinder,"March platform",Vector3.up*.06f,new Vector3(.75f,.04f,.75f),gold);
            WorldMapView.Shape(marker,PrimitiveType.Cylinder,"March pole",Vector3.up*.55f,new Vector3(.045f,.45f,.045f),neutral);
            WorldMapView.Shape(marker,PrimitiveType.Cube,"March banner",new Vector3(.15f,.88f,0),new Vector3(.31f,.22f,.05f),blue);
            for(int i=0;i<4;i++){
                units[i]=WorldMapView.Group(marker,"March class "+i,new Vector3((i%2==0?-.23f:.23f),0,i<2?-.21f:.21f));units[i].localScale=Vector3.one*.30f;
                if(!TroopMeshVisual.TryAttach(units[i],i,0,out visuals[i]))WorldMapView.Shape(units[i],PrimitiveType.Capsule,"Troop",Vector3.up*.45f,Vector3.one*.35f,blue);
            }
            marker.gameObject.SetActive(false);
            var sun=new GameObject("Realm sunlight").AddComponent<Light>();sun.transform.SetParent(transform,false);sun.type=LightType.Directional;sun.intensity=1.25f;sun.color=new Color(1,.91f,.78f);sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(45,-30,0);
        }
        Vector3 Position(int x,int z)=>new Vector3((x-current.world.x)*Scale,0,(z-current.world.z)*Scale);
        RealmMapNode Get(string key,bool fort,int x,int z){
            if(!nodes.TryGetValue(key,out var node)){
                var root=WorldMapView.Group(transform,key,Vector3.zero);node=root.gameObject.AddComponent<RealmMapNode>();node.Initialize(key,fort);nodes.Add(key,node);
            }
            node.transform.localPosition=Position(x,z);return node;
        }
        public void Refresh(RealmResponse response,string selected,Func<long> serverClock){
            clock=serverClock;
            if(response?.world==null)return;
            if(!ReferenceEquals(current,response)){
                current=response;var keep=new HashSet<string>();long now=clock();
                foreach(var p in current.world.cities??Array.Empty<RealmPlayer>()){
                    if(p==null)continue;string key="city:"+p.id;keep.Add(key);
                    bool own=p.id==current.selfId;Color c=own?blue:current.allianceId>0&&p.allianceId==current.allianceId?allied:rival;
                    Get(key,false,p.x,p.z).SetData((own?"Home":p.name)+" • "+p.hall,c,key==selected,p.shieldUntil>now);
                }
                foreach(var f in current.world.forts??Array.Empty<RealmFort>()){
                    if(f==null)continue;string key="fort:"+f.id;keep.Add(key);Color c=f.allianceId==0?neutral:f.allianceId==current.allianceId?allied:rival;
                    Get(key,true,f.x,f.z).SetData("Outpost • "+f.level,c,key==selected,f.protectedUntil>now);
                }
                var remove=new List<string>();foreach(var entry in nodes)if(!keep.Contains(entry.Key)){entry.Value.gameObject.SetActive(false);Destroy(entry.Value.gameObject);remove.Add(entry.Key);}
                foreach(var key in remove)nodes.Remove(key);selection=selected;RefreshRoute();RefreshRallies();
            }else if(selection!=selected){
                selection=selected;foreach(var entry in nodes)entry.Value.SetSelected(entry.Key==selected);
            }
            UpdateMarker();
        }
        RealmMarch ActiveMarch(){
            var m=current?.state?.march;return m!=null&&(m.kind=="raid"||m.kind=="fort"||m.kind=="rally")&&(m.phase=="outbound"||m.phase=="returning"||m.phase=="assembling")?m:null;
        }
        void RefreshRoute(){
            var m=ActiveMarch();Vector3 a=m==null?Vector3.zero:Position(m.fromX,m.fromZ),b=m==null?Vector3.zero:Position(m.toX,m.toZ);
            Vector3 delta=b-a;int n=m==null||delta.sqrMagnitude<.01f?0:Mathf.Clamp(Mathf.CeilToInt(delta.magnitude/.42f),2,dashes.Length);
            for(int i=0;i<dashes.Length;i++){
                dashes[i].gameObject.SetActive(i<n);if(i>=n)continue;
                dashes[i].localPosition=a+delta*((i+.5f)/n)+Vector3.up*.06f;dashes[i].localRotation=Quaternion.LookRotation(delta);dashes[i].localScale=new Vector3(.08f,.025f,delta.magnitude/n*.55f);
            }
        }
        void RefreshRallies(){
            var keep=new HashSet<int>();
            foreach(var r in current.rallies??Array.Empty<RealmRally>()){
                if(r==null)continue;
                // Display only beacon routes that can be reached from this bounded map.
                float radius=current.world.radius*Scale;
                Vector3 a=Position(r.leaderX,r.leaderZ),b=Position(r.x,r.z);
                if(a.sqrMagnitude>radius*radius||b.sqrMagnitude>radius*radius)continue;
                keep.Add(r.id);
                if(!rallyMarkers.TryGetValue(r.id,out var flag)){
                    var root=WorldMapView.Group(transform,"Alliance rally "+r.id,Vector3.zero);
                    flag=root.gameObject.AddComponent<RealmRallyMarker>();flag.Initialize();rallyMarkers.Add(r.id,flag);
                }
                flag.Configure(r,a,b);flag.Animate(clock());
            }
            var remove=new List<int>();
            foreach(var entry in rallyMarkers)if(!keep.Contains(entry.Key)){entry.Value.gameObject.SetActive(false);Destroy(entry.Value.gameObject);remove.Add(entry.Key);}
            foreach(var id in remove)rallyMarkers.Remove(id);
        }
        void Update(){
            UpdateMarker();
            if(clock!=null)foreach(var flag in rallyMarkers.Values)flag.Animate(clock());
        }
        void UpdateMarker(){
            if(marker==null)return;var m=ActiveMarch();marker.gameObject.SetActive(m!=null);if(m==null)return;
            long now=clock!=null?clock():current.serverTime;
            float f=m.phase!="returning"?Mathf.Clamp01((float)((double)(now-m.departure)/Math.Max(1,m.arrival-m.departure))):
                Mathf.Clamp01(m.returnFraction)*(1-Mathf.Clamp01((float)((double)(now-m.returnStart)/Math.Max(1,m.due-m.returnStart))));
            Vector3 a=Position(m.fromX,m.fromZ),b=Position(m.toX,m.toZ);marker.localPosition=Vector3.Lerp(a,b,f)+Vector3.up*.06f;
            Vector3 dir=(b-a)*(m.phase!="returning"?1:-1);if(dir.sqrMagnitude>.01f)marker.localRotation=Quaternion.LookRotation(dir);
            int next=0;for(int i=0;i<4;i++)if(RealmClient.Unit(m.troops,i)+RealmClient.Unit(m.wounded,i)>0)next|=1<<i;
            if(next!=mask){mask=next;for(int i=0;i<4;i++)units[i].gameObject.SetActive((mask&(1<<i))!=0);}
            for(int i=0;i<4;i++)if(units[i].gameObject.activeSelf)visuals[i]?.MarchPose((Time.unscaledTime*.8f)%1f,i*.17f);
        }
    }
}
