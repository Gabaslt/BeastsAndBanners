using System;
using System.Collections.Generic;
using UnityEngine;
using BeastsAndBanners.Combat;
namespace BeastsAndBanners.Core
{
    public sealed class GameManager:MonoBehaviour
    {
        const string SaveKey="bnb_save_v3",BackupKey="bnb_save_v3_backup",PreviousKey="bnb_save_v2",PreviousBackup="bnb_save_v2_backup",LegacyKey="bnb_save_v1";
        public static GameManager Instance{get;private set;}
        public GameState State{get;private set;}
        public event Action OnStateChanged;
        public string LastMessage{get;private set;}="";
        public BattleResultData LastBattle=>State.lastReport;
        public static readonly string[] Buildings={"Town Hall","Barracks","Farm","Lumber Mill","Quarry","Forge","Academy","Hospital"};
        public static readonly string[] Technologies={"Agriculture","Engineering","Tactics"};
        public static readonly string[] Troops={"Infantry","Cavalry","Archers","Siege"};
        public static long Now=>DateTime.UtcNow.Ticks;
        const long Second=TimeSpan.TicksPerSecond,Day=TimeSpan.TicksPerDay;
        float refresh;
        void Awake(){
            if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);Load();Tick(Now);Save();
        }
        void OnDestroy(){if(Instance==this)Instance=null;}
        void Update(){refresh+=Time.unscaledDeltaTime;if(refresh<1)return;refresh=0;Tick(Now);OnStateChanged?.Invoke();}
        void OnApplicationPause(bool paused){if(paused)Save();else{Tick(Now);Save();OnStateChanged?.Invoke();}}
        void OnApplicationQuit(){Save();}
        private GameState Read(string key){try{if(!PlayerPrefs.HasKey(key))return null;var result=JsonUtility.FromJson<GameState>(PlayerPrefs.GetString(key));if(result==null||result.townHallLevel<1)return null;return result;}catch(Exception){return null;}}
        public void Load(){
            State=Read(SaveKey)??Read(BackupKey)??Read(PreviousKey)??Read(PreviousBackup);
            if(State==null){
                State=Read(LegacyKey)??new GameState();
                if(PlayerPrefs.HasKey(LegacyKey)){int army=Mathf.Max(0,State.troops);State.infantry=army/2;State.cavalry=army/4;State.archers=army-State.infantry-State.cavalry;}
            }
            State.schema=3;State.food=ClampResource(State.food);State.wood=ClampResource(State.wood);State.stone=ClampResource(State.stone);State.gold=ClampResource(State.gold);
            State.wolfStars=Mathf.Clamp(State.wolfStars,0,5);State.wolfParts=Mathf.Clamp(State.wolfParts,0,4);State.wolfLevel=Mathf.Clamp(State.wolfLevel,1,60);
            State.wolfShards=Mathf.Max(0,State.wolfShards);State.wolfXp=Mathf.Max(0,State.wolfXp);State.stamina=Mathf.Clamp(State.stamina,0,100);
            State.wolfElement=State.wolfStars==0?-1:Mathf.Clamp(State.wolfElement,-1,3);
            State.construction=State.construction??new TimedJob();State.training=State.training??new TimedJob();State.research=State.research??new TimedJob();State.healing=State.healing??new TimedJob();
            State.claimedQuests=State.claimedQuests??new List<string>();State.march=State.march??new MarchState();
            State.infantry=ClampUnits(State.infantry);State.cavalry=ClampUnits(State.cavalry);State.archers=ClampUnits(State.archers);State.siege=ClampUnits(State.siege);
            State.woundedInfantry=ClampUnits(State.woundedInfantry);State.woundedCavalry=ClampUnits(State.woundedCavalry);State.woundedArchers=ClampUnits(State.woundedArchers);State.woundedSiege=ClampUnits(State.woundedSiege);
            State.campaignProgress=Mathf.Clamp(State.campaignProgress,0,6);
            State.agriculture=Mathf.Clamp(State.agriculture,0,50);State.engineering=Mathf.Clamp(State.engineering,0,50);State.tactics=Mathf.Clamp(State.tactics,0,50);
            State.researchLevel=State.agriculture+State.engineering+State.tactics;
            foreach(var b in Buildings)State.SetLevel(b,Mathf.Clamp(State.Level(b),1,25));
            long now=Now;
            if(State.lastProductionTicks<=0||State.lastProductionTicks>now)State.lastProductionTicks=now;
            if(State.lastStaminaTicks<=0||State.lastStaminaTicks>now)State.lastStaminaTicks=now;
            if(State.march.Active&&WorldCatalog.Find(State.march.siteId)==null){
                ExpeditionRules.Recover(State);
            }
        }
        public void Save(){
            if(State==null)return;State.troops=State.Army;State.lastSavedUtcTicks=Now;
            // Retain the last valid save; never replace the backup with malformed primary JSON.
            if(Read(SaveKey)!=null)PlayerPrefs.SetString(BackupKey,PlayerPrefs.GetString(SaveKey));
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(State));PlayerPrefs.Save();
        }
        static int ClampResource(long x)=>(int)Math.Max(0,Math.Min(1000000000L,x));
        static int ClampUnits(long x)=>(int)Math.Max(0,Math.Min(1000000L,x));
        private void Add(int food,int wood,int stone,int gold){State.food=ClampResource((long)State.food+food);State.wood=ClampResource((long)State.wood+wood);State.stone=ClampResource((long)State.stone+stone);State.gold=ClampResource((long)State.gold+gold);}
        private bool Spend(int food,int wood,int stone,int gold){if(food<0||wood<0||stone<0||gold<0||State.food<food||State.wood<wood||State.stone<stone||State.gold<gold)return false;Add(-food,-wood,-stone,-gold);return true;}
        private void ProduceUntil(long now){
            if(now<=State.lastProductionTicks)return;int steps=(int)((now-State.lastProductionTicks)/(5*Second));if(steps==0)return;
            float bonus=1+State.agriculture*.08f;
            Add(Mathf.RoundToInt(steps*8*State.farmLevel*bonus),Mathf.RoundToInt(steps*7*State.woodcutterLevel*bonus),steps*5*State.quarryLevel,steps*State.townHallLevel);
            State.lastProductionTicks+=steps*5*Second;
        }
        public void Tick(long now){
            // Exactly twelve hours of production at most per offline gap. Events are still resolved chronologically.
            long earliest=now-12L*TimeSpan.TicksPerHour;
            if(State.lastProductionTicks<earliest)State.lastProductionTicks=earliest;
            if(State.lastProductionTicks>now)State.lastProductionTicks=now;
            bool changed=false;
            for(int i=0;i<6;i++){
                TimedJob next=null;long nextTime=long.MaxValue;
                foreach(var job in new[]{State.construction,State.training,State.research,State.healing})
                    if(job.Active&&job.endsAt<=now&&job.endsAt<nextTime){next=job;nextTime=job.endsAt;}
                long marchTime=State.march.phase==1?State.march.arrival:State.march.phase==2?State.march.returnAt:long.MaxValue;
                bool marchDue=State.march.Active&&marchTime<=now&&marchTime<=nextTime;
                if(!marchDue&&next==null)break;
                long eventTime=marchDue?marchTime:nextTime;ProduceUntil(Math.Max(State.lastProductionTicks,eventTime));
                if(marchDue){
                    string message;
                    bool advanced=State.march.phase==1?ExpeditionRules.Arrive(State,eventTime,out message):ExpeditionRules.Return(State,eventTime,out message);
                    if(!advanced)break;LastMessage=message;
                }else Complete(next);
                changed=true;
            }
            long before=State.lastProductionTicks;ProduceUntil(now);changed|=before!=State.lastProductionTicks;
            if(now<State.lastStaminaTicks)State.lastStaminaTicks=now;
            int regen=(int)Math.Min(100,(now-State.lastStaminaTicks)/(60*Second));
            if(regen>0){State.stamina=Mathf.Min(100,State.stamina+regen);State.lastStaminaTicks=now;changed=true;}
            if(changed)Save();
        }
        private void Complete(TimedJob j){
            switch(j.kind){
                case "Build":if(State.Level(j.target)>0)State.SetLevel(j.target,Mathf.Min(25,State.Level(j.target)+1));break;
                case "Train":
                    int count=Math.Max(0,j.amount);
                    if(j.target=="Infantry")State.infantry=ClampUnits((long)State.infantry+count);
                    else if(j.target=="Cavalry")State.cavalry=ClampUnits((long)State.cavalry+count);
                    else if(j.target=="Archers")State.archers=ClampUnits((long)State.archers+count);
                    else if(j.target=="Siege"){State.siege=ClampUnits((long)State.siege+count);State.trainedSiege+=count;}
                    State.trainedUnits+=count;break;
                case "Research":
                    if(j.target=="Agriculture")State.agriculture++;else if(j.target=="Engineering")State.engineering++;else if(j.target=="Tactics")State.tactics++;
                    State.researchLevel=State.agriculture+State.engineering+State.tactics;break;
                case "Heal":
                    int remaining=Math.Max(0,j.amount),n;
                    n=Math.Min(remaining,State.woundedInfantry);State.woundedInfantry-=n;State.infantry+=n;remaining-=n;
                    n=Math.Min(remaining,State.woundedCavalry);State.woundedCavalry-=n;State.cavalry+=n;remaining-=n;
                    n=Math.Min(remaining,State.woundedArchers);State.woundedArchers-=n;State.archers+=n;remaining-=n;
                    n=Math.Min(remaining,State.woundedSiege);State.woundedSiege-=n;State.siege+=n;remaining-=n;
                    State.healedUnits+=Math.Max(0,j.amount-remaining);break;
            }j.Clear();
        }
        private bool Fail(string message){LastMessage=message;OnStateChanged?.Invoke();return false;}
        private bool Changed(string message){LastMessage=message;Save();OnStateChanged?.Invoke();return true;}
        private static void StartJob(TimedJob j,string kind,string target,int amount,int seconds){j.kind=kind;j.target=target;j.amount=amount;j.endsAt=Now+Math.Max(1,seconds)*Second;}
        public static int SecondsLeft(TimedJob j)=>!j.Active?0:SecondsUntil(j.endsAt);
        public static int SecondsUntil(long time)=>(int)Math.Max(0,Math.Min(int.MaxValue,(time-Now+Second-1)/Second));
        public int GetLevel(string building)=>State.Level(building);
        public int BuildWood(string building)=>150*State.Level(building)*State.Level(building);
        public int BuildStone(string building)=>100*State.Level(building)*State.Level(building);
        public int BuildTime(string building)=>Mathf.Max(8,Mathf.CeilToInt(State.Level(building)*25/(1+State.engineering*.1f)));
        public bool Upgrade(string building){
            Tick(Now);int level=State.Level(building);if(level==0||level>=25)return Fail("Maximum level reached or invalid building.");
            if(State.construction.Active)return Fail("Construction queue is busy.");
            if(building!="Town Hall"&&level>=State.townHallLevel)return Fail("Upgrade Town Hall first.");
            if(!Spend(0,BuildWood(building),BuildStone(building),0))return Fail("Not enough wood or stone.");
            StartJob(State.construction,"Build",building,1,BuildTime(building));return Changed(building+" construction started.");
        }
        public int TroopCount(string type){switch(type){case "Infantry":return State.infantry;case "Cavalry":return State.cavalry;case "Archers":return State.archers;case "Siege":return State.siege;default:return 0;}}
        public bool SiegeUnlocked=>State.barracksLevel>=3&&State.forgeLevel>=2;
        public int TrainingCapacity=>10+State.barracksLevel*10;
        public int TroopFood(string type)=>type=="Cavalry"?7:type=="Siege"?10:5;
        public int TroopWood(string type)=>type=="Archers"?4:type=="Siege"?8:1;
        public int TroopGold(string type)=>type=="Siege"?4:2;
        public bool Train(string type,int count){
            Tick(Now);if(Array.IndexOf(Troops,type)<0)return Fail("Unknown troop type.");
            if(type=="Siege"&&!SiegeUnlocked)return Fail("Siege requires Barracks 3 and Forge 2.");
            if(count<1||count>TrainingCapacity)return Fail("Training capacity exceeded.");
            if(State.training.Active)return Fail("Training queue is busy.");
            if(!Spend(count*TroopFood(type),count*TroopWood(type),0,count*TroopGold(type)))return Fail("Not enough resources to train.");
            StartJob(State.training,"Train",type,count,Mathf.Max(5,count*3/State.barracksLevel));return Changed("Training "+count+" "+type+".");
        }
        public bool StartResearch(string tech){
            Tick(Now);if(Array.IndexOf(Technologies,tech)<0)return Fail("Unknown technology.");
            if(State.research.Active)return Fail("Research queue is busy.");int level=State.Tech(tech);
            if(level>=State.academyLevel*2)return Fail("Upgrade Academy first.");
            if(!Spend(0,100*(level+1),0,60*(level+1)))return Fail("Research needs wood and gold.");
            StartJob(State.research,"Research",tech,1,20*(level+1));return Changed(tech+" research started.");
        }
        public bool Heal(){
            Tick(Now);if(State.healing.Active)return Fail("Hospital queue is busy.");if(State.Wounded<=0)return Fail("No wounded units.");
            int count=Mathf.Min(10*State.hospitalLevel,State.Wounded);if(!Spend(count*3,0,0,0))return Fail("Healing requires food.");
            StartJob(State.healing,"Heal","Wounded",count,count*2);return Changed("Treating "+count+" wounded troops.");
        }
        public bool ChooseElement(int element){
            if(element<0||element>3)return Fail("Invalid element.");if(State.wolfStars==0)return Fail("Unlock the first star to awaken an element.");
            if(State.wolfElement>=0)return Fail("Element already chosen.");State.wolfElement=element;return Changed("Element awakened.");
        }
        public int PartCost=>1+State.wolfStars;
        public bool EvolveWolf(){
            if(State.wolfStars>=5)return Fail("Wolf reached maximum stars.");if(State.wolfShards<PartCost)return Fail("Not enough Wolf shards.");
            if(State.wolfStars>=1&&State.wolfElement<0)return Fail("Choose an element before evolving further.");State.wolfShards-=PartCost;State.wolfParts++;
            if(State.wolfParts>=5){State.wolfParts=0;State.wolfStars++;return Changed("Wolf evolved to "+State.wolfStars+" stars!");}return Changed("Wolf fragment "+State.wolfParts+"/5 activated.");
        }
        public bool LevelWolf(){
            if(State.wolfLevel>=60)return Fail("Maximum hero level.");int cost=State.wolfLevel*35;if(State.wolfXp<cost)return Fail("Need "+cost+" hero XP.");
            State.wolfXp-=cost;State.wolfLevel++;return Changed("Wolf level increased.");
        }
        public bool DailyReward(){
            long day=Now/Day;if(State.lastRewardDay==day)return Fail("Daily reward already collected.");State.lastRewardDay=day;State.dayReward++;
            Add(250,250,140,75);State.wolfShards+=4;State.stamina=Mathf.Min(100,State.stamina+15);return Changed("Daily reward collected.");
        }
        public bool ClaimQuest(string id){
            return QuestCatalog.Claim(State,id,out string message)?Changed(message):Fail(message);
        }
        public int MarchCapacity=>ExpeditionRules.Capacity(State);
        public bool LaunchMarch(string siteId,int infantry,int cavalry,int archers,int siege){
            long now=Now;Tick(now);
            return ExpeditionRules.Depart(State,siteId,infantry,cavalry,archers,siege,now,out string message)?Changed(message):Fail(message);
        }
        public bool RecallMarch(){
            long now=Now;Tick(now);return ExpeditionRules.Recall(State,now,out string message)?Changed(message):Fail(message);
        }
    }
}
