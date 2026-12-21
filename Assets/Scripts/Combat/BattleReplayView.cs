using System;
using System.Collections.Generic;
using UnityEngine;
using BeastsAndBanners.Core;
using BeastsAndBanners.World;
namespace BeastsAndBanners.Combat
{
    /// <summary>Native visual playback only. Exact recorded unit counts are independent of illustrative
    /// 3D pieces. A bounded number of authored, articulated proxies handles arbitrarily large armies.</summary>
    public sealed class BattleReplayView:MonoBehaviour
    {
        sealed class Proxy
        {
            public Transform Root;public Vector3 Home;public int Team,Type,Index,Shown;
            public TroopMeshVisual Visual;public bool Live=true,Falling;
            public float DeathAge;public Vector3 DeathStart;public Quaternion DeathRotation;
        }
        sealed class Shot
        {
            public Transform Root;public int Team,Index;public bool Launched;
            public Vector3 Start,End;public float ReleaseTime;
        }
        readonly List<Proxy> proxies=new List<Proxy>();readonly List<Shot> shots=new List<Shot>();
        static readonly int[] ProxyLimits={5,4,4,2};
        BattleResultData report;int nextRound;
        float elapsed;
        const float RoundSeconds=1.65f,DeathSeconds=.42f;
        bool paused,finished;
        public bool Paused=>paused;
        public bool Finished=>finished;
        public int Round=>nextRound;
        public int PlayerRemaining{get;private set;}
        public int EnemyRemaining{get;private set;}
        public event Action Changed;
        static readonly Color Wood=new Color(.37f,.25f,.16f),Azure=new Color(.13f,.47f,.67f),Crimson=new Color(.72f,.28f,.16f),Steel=new Color(.68f,.71f,.70f),Fur=new Color(.50f,.46f,.41f);
        static bool Counts(int[] value)=>value!=null&&value.Length==4&&Array.TrueForAll(value,n=>n>=0);
        static long Sum(int[] value)=>(long)value[0]+value[1]+value[2]+value[3];
        public static bool ValidReport(BattleResultData data){
            if(data==null||!Counts(data.playerComposition)||!Counts(data.enemyComposition)||data.rounds==null||data.rounds.Count<1||data.rounds.Count>10)return false;
            if(Sum(data.playerComposition)!=data.playerStart||Sum(data.enemyComposition)!=data.enemyStart)return false;
            int[] previousP=data.playerComposition,previousE=data.enemyComposition;int index=1;
            foreach(var r in data.rounds){
                if(r==null||r.round!=index++||!Counts(r.playerComposition)||!Counts(r.enemyComposition)||Sum(r.playerComposition)!=r.playerRemaining||Sum(r.enemyComposition)!=r.enemyRemaining)return false;
                for(int k=0;k<4;k++)if(r.playerComposition[k]>previousP[k]||r.enemyComposition[k]>previousE[k])return false;
                if(Sum(previousP)-Sum(r.playerComposition)!=r.playerLosses||Sum(previousE)-Sum(r.enemyComposition)!=r.enemyLosses)return false;
                previousP=r.playerComposition;previousE=r.enemyComposition;
            }
            return true;
        }
        // Exact ceiling of a representative fraction; no floating-point rounding can revive or hide the final survivor.
        public static int RepresentedPieces(int initial,int remaining,int limit){
            if(initial<=0||remaining<=0||limit<=0)return 0;
            int shown=Math.Min(initial,limit),left=Math.Min(initial,remaining);
            return (int)(((long)shown*left+initial-1)/initial);
        }
        public bool Initialize(BattleResultData data)
        {
            if(!ValidReport(data))return false;
            report=data;PlayerRemaining=data.playerStart;EnemyRemaining=data.enemyStart;
            var arena=gameObject.AddComponent<BattleArenaVisual>();arena.Build();
            CreateForce(0,data.playerComposition);CreateForce(1,data.enemyComposition);
            for(int team=0;team<2;team++)for(int i=0;i<3;i++){
                var projectile=WorldMapView.Group(transform,"Ranged projectile",Vector3.zero);
                var shaft=WorldMapView.Shape(projectile,PrimitiveType.Cylinder,"Arrow shaft",Vector3.zero,new Vector3(.018f,.16f,.018f),Wood);
                shaft.transform.localRotation=Quaternion.Euler(90,0,0);
                WorldMapView.Shape(projectile,PrimitiveType.Cube,"Arrow head",new Vector3(0,0,.18f),new Vector3(.049f,.025f,.068f),Steel);
                WorldMapView.Shape(projectile,PrimitiveType.Cube,"Fletching",new Vector3(0,0,-.145f),new Vector3(.049f,.045f,.053f),team==0?Azure:Crimson);
                projectile.gameObject.SetActive(false);shots.Add(new Shot{Root=projectile,Team=team,Index=i});
            }
            return true;
        }
        void CreateForce(int team,int[] composition){
            float side=team==0?-1:1;
            for(int type=0;type<4;type++){
                int count=Math.Min(ProxyLimits[type],composition[type]);if(count<=0)continue;
                for(int i=0;i<count;i++){
                    float x,z;
                    if(type==0){int col=i%3,row=i/3;x=(col-1)*.83f;z=side*(1.7f+row*.78f);}
                    else if(type==1){int col=i%2,row=i/2;x=(team==0?-1:1)*(2.12f+col*.85f);z=side*(2.0f+row*1.24f);}
                    else if(type==2){int col=i%4;x=(col-1.5f)*.79f;z=side*3.60f;}
                    else{x=(team==0?1:-1)*(2.04f+i*.95f);z=side*4.65f;}
                    var home=new Vector3(x,0,z);var g=WorldMapView.Group(transform,(team==0?"Banner ":"Rival ")+type+"-"+i,home);
                    g.localRotation=Quaternion.Euler(0,team==0?0:180,0);
                    if(!TroopMeshVisual.TryAttach(g,type,team,out var visual))CreateUnit(g,type,team==0?Azure:Crimson);
                    proxies.Add(new Proxy{Root=g,Home=home,Team=team,Type=type,Index=i,Shown=count,Visual=visual});
                }
            }
        }
        static void Part(Transform g,PrimitiveType primitive,string name,Vector3 p,Vector3 size,Color c){WorldMapView.Shape(g,primitive,name,p,size,c);}
        static void CreateUnit(Transform g,int type,Color cloth){
            if(type==3){
                Part(g,PrimitiveType.Cube,"Siege chassis",new Vector3(0,.28f,0),new Vector3(.54f,.22f,.78f),Wood);
                foreach(int side in new[]{-1,1})foreach(int end in new[]{-1,1}){
                    var wheel=WorldMapView.Shape(g,PrimitiveType.Cylinder,"Wheel",new Vector3(side*.30f,.19f,end*.24f),new Vector3(.29f,.07f,.29f),Wood);wheel.transform.localRotation=Quaternion.Euler(0,0,90);
                }
                Part(g,PrimitiveType.Cube,"Launcher frame",new Vector3(0,.49f,0),new Vector3(.35f,.23f,.40f),Wood);
                var arm=WorldMapView.Shape(g,PrimitiveType.Cube,"Throwing arm",new Vector3(0,.67f,.12f),new Vector3(.10f,.10f,.65f),Wood);arm.transform.localRotation=Quaternion.Euler(-27,0,0);
                Part(g,PrimitiveType.Cube,"Standard",new Vector3(.2f,.83f,-.25f),new Vector3(.14f,.25f,.05f),cloth);return;
            }
            if(type==1){
                Part(g,PrimitiveType.Capsule,"Mount body",new Vector3(0,.36f,0),new Vector3(.31f,.49f,.28f),Fur);
                // A horizontally elongated mount and a distinct rider.
                g.GetChild(0).localRotation=Quaternion.Euler(90,0,0);
                Part(g,PrimitiveType.Sphere,"Mount head",new Vector3(0,.55f,.36f),new Vector3(.24f,.28f,.26f),Fur);
                foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Part(g,PrimitiveType.Cube,"Mount leg",new Vector3(x*.11f,.15f,z*.24f),new Vector3(.075f,.30f,.075f),Fur);
            }
            float h=type==1?.64f:0;
            Part(g,PrimitiveType.Capsule,"Armoured torso",new Vector3(0,.45f+h,0),new Vector3(.29f,.28f,.23f),cloth);
            Part(g,PrimitiveType.Sphere,"Animal head",new Vector3(0,.78f+h,.03f),new Vector3(.24f,.24f,.23f),Fur);
            Part(g,PrimitiveType.Sphere,"Muzzle",new Vector3(0,.75f+h,.14f),new Vector3(.15f,.11f,.15f),Fur);
            foreach(int s in new[]{-1,1}){
                Part(g,PrimitiveType.Cube,"Ear",new Vector3(s*.075f,.91f+h,0),new Vector3(.065f,.13f,.055f),Fur);
                Part(g,PrimitiveType.Capsule,"Arm",new Vector3(s*.19f,.44f+h,0),new Vector3(.095f,.16f,.095f),Steel);
                if(type!=1)Part(g,PrimitiveType.Capsule,"Boot",new Vector3(s*.09f,.17f,0),new Vector3(.105f,.16f,.105f),Wood);
            }
            if(type==0){
                Part(g,PrimitiveType.Cube,"Shield",new Vector3(-.22f,.43f+h,.13f),new Vector3(.24f,.34f,.08f),cloth);
                Part(g,PrimitiveType.Cube,"Blade",new Vector3(.22f,.49f+h,.15f),new Vector3(.065f,.44f,.05f),Steel);
            }else if(type==1){
                var spear=WorldMapView.Shape(g,PrimitiveType.Cylinder,"Lance",new Vector3(.21f,.59f+h,.24f),new Vector3(.045f,.50f,.045f),Wood);spear.transform.localRotation=Quaternion.Euler(78,0,0);
            }else{
                Part(g,PrimitiveType.Capsule,"Bow",new Vector3(.21f,.49f,.12f),new Vector3(.045f,.30f,.045f),Wood);
                Part(g,PrimitiveType.Cube,"Quiver",new Vector3(0,.48f,-.14f),new Vector3(.11f,.27f,.10f),Wood);
            }
        }

        void Update(){
            if(report==null||paused)return;
            float dt=Time.deltaTime;
            UpdateCasualties(dt);if(finished)return;
            elapsed+=dt;
            while(elapsed>=RoundSeconds&&!finished){
                elapsed-=RoundSeconds;ApplyRound(nextRound);nextRound++;
                ResetShots();
                if(nextRound>=report.rounds.Count){Finish();return;}
                Changed?.Invoke();
            }
            float t=Mathf.Clamp01(elapsed/RoundSeconds);
            float wave=Mathf.Sin(t*Mathf.PI);
            foreach(var proxy in proxies){
                if(!proxy.Live)continue;
                float dir=proxy.Team==0?1:-1;
                float step=proxy.Type==0?1.15f:proxy.Type==1?1.3f:proxy.Type==3 ? .06f : .09f;
                float offset=proxy.Index*.125f;
                float flank=proxy.Type==1?Mathf.Sign(-proxy.Home.x)*wave*.28f:0;
                proxy.Root.localPosition=proxy.Home+new Vector3(flank,wave*.015f,dir*wave*step);
                proxy.Root.localRotation=Quaternion.Euler(0,proxy.Team==0?0:180,0);
                proxy.Visual?.Pose(t,offset);
            }
            UpdateShots(t);
        }
        void UpdateCasualties(float dt){
            foreach(var p in proxies){
                if(!p.Falling)continue;p.DeathAge+=dt;float t=Mathf.Clamp01(p.DeathAge/DeathSeconds),ease=Mathf.SmoothStep(0,1,t);
                float sign=p.Index%2==0?-1:1;
                p.Root.localPosition=p.DeathStart+new Vector3(sign*.18f*ease,-.10f*ease,.05f*ease);
                p.Root.localRotation=p.DeathRotation*Quaternion.Euler(0,0,sign*83*ease);
                if(t>=1){p.Falling=false;p.Root.gameObject.SetActive(false);}
            }
        }
        Proxy RangedSource(int team,int index){
            int i=0;foreach(var p in proxies)if(p.Team==team&&p.Live&&(p.Type==2||p.Type==3)){if(i++==index)return p;}return null;
        }
        Proxy Target(Proxy source){
            Proxy winner=null;float distance=float.PositiveInfinity;
            foreach(var p in proxies)if(p.Live&&p.Team!=source.Team){
                float d=(p.Root.position-source.Root.position).sqrMagnitude;if(d<distance){distance=d;winner=p;}
            }return winner;
        }
        void UpdateShots(float t){
            foreach(var shot in shots){
                float release=.39f+shot.Index*.047f,end=release+.39f;
                if(t<release||t>=end){shot.Root.gameObject.SetActive(false);continue;}
                if(!shot.Launched){
                    var source=RangedSource(shot.Team,shot.Index);if(source==null)continue;
                    var target=Target(source);if(target==null)continue;
                    var point=source.Visual!=null?source.Visual.ReleasePoint:source.Root.position+Vector3.up*.63f;
                    shot.Start=transform.InverseTransformPoint(point);
                    shot.End=transform.InverseTransformPoint(target.Root.position)+Vector3.up*.58f;
                    shot.ReleaseTime=release;shot.Root.localScale=Vector3.one*(source.Type==3?1.4f:.88f);shot.Launched=true;
                }
                float v=Mathf.Clamp01((t-shot.ReleaseTime)/.39f),w=Mathf.Min(1,v+.025f);
                Vector3 at=Vector3.Lerp(shot.Start,shot.End,v)+Vector3.up*(Mathf.Sin(v*Mathf.PI)*.84f);
                Vector3 ahead=Vector3.Lerp(shot.Start,shot.End,w)+Vector3.up*(Mathf.Sin(w*Mathf.PI)*.84f);
                shot.Root.localPosition=at;
                if((ahead-at).sqrMagnitude>1e-7f)shot.Root.localRotation=Quaternion.LookRotation(ahead-at);
                shot.Root.gameObject.SetActive(true);
            }
        }
        void ResetShots(){foreach(var shot in shots){shot.Launched=false;shot.Root.gameObject.SetActive(false);}}
        void ApplyRound(int index){
            if(index<0||index>=report.rounds.Count)return;var r=report.rounds[index];PlayerRemaining=r.playerRemaining;EnemyRemaining=r.enemyRemaining;
            foreach(var p in proxies){
                int[] start=p.Team==0?report.playerComposition:report.enemyComposition;
                int[] remaining=p.Team==0?r.playerComposition:r.enemyComposition;
                int visible=RepresentedPieces(start[p.Type],remaining[p.Type],p.Shown);
                if(p.Live&&p.Index>=visible){
                    p.Live=false;p.Falling=true;p.DeathAge=0;p.DeathStart=p.Root.localPosition;p.DeathRotation=p.Root.localRotation;p.Visual?.Rest();
                }
            }
        }
        public void TogglePause(){if(!finished){paused=!paused;Changed?.Invoke();}}
        public void Skip(){if(report==null||finished)return;ApplyRound(report.rounds.Count-1);nextRound=report.rounds.Count;Finish();}
        void Finish(){
            finished=true;paused=false;ResetShots();
            foreach(var p in proxies)if(p.Live){p.Root.localPosition=p.Home;p.Root.localRotation=Quaternion.Euler(0,p.Team==0?0:180,0);p.Visual?.Rest();}
            Changed?.Invoke();
        }
    }
}
