using System;
using BeastsAndBanners.Combat;
namespace BeastsAndBanners.Core
{
    /// <summary>Pure expedition state machine, independent of Unity, UI, storage or frame timing.
    /// Every transition is guarded, so simulation/replay/save recovery cannot grant rewards twice.</summary>
    public static class ExpeditionRules
    {
        const long Second=TimeSpan.TicksPerSecond;
        public static int Capacity(GameState s)=>20+Math.Max(1,Math.Min(25,s.townHallLevel))*30;
        public static bool Depart(GameState s,string siteId,int infantry,int cavalry,int archers,int siege,long now,out string message){
            var site=WorldCatalog.Find(siteId);
            if(site==null){message="Unknown destination.";return false;}
            if(s.march!=null&&s.march.Active){message="An expedition is already underway.";return false;}
            if(!WorldCatalog.Unlocked(site,s)){message=WorldCatalog.Requirement(site,s);return false;}
            if(WorldCatalog.Cleared(site,s)){message="This camp is already secured.";return false;}
            long count=(long)infantry+cavalry+archers+siege;
            if(infantry<0||cavalry<0||archers<0||siege<0||infantry>s.infantry||cavalry>s.cavalry||archers>s.archers||siege>s.siege||count<1||count>Capacity(s)){
                message="Adjust the expedition's troop allocation.";return false;
            }
            if(s.stamina<site.Stamina){message="Not enough stamina.";return false;}
            s.stamina-=site.Stamina;s.infantry-=infantry;s.cavalry-=cavalry;s.archers-=archers;s.siege-=siege;
            long duration=site.TravelSeconds*Second;
            s.march=new MarchState{siteId=site.Id,phase=1,departure=now,arrival=now+duration,returnAt=now+2*duration,infantry=infantry,cavalry=cavalry,archers=archers,siege=siege,heroStars=s.wolfStars,heroLevel=s.wolfLevel,heroElement=s.wolfElement,tactics=s.tactics};
            message="Expedition departed for "+site.Name+".";return true;
        }
        public static bool Recall(GameState s,long now,out string message){
            var m=s.march;if(m==null||m.phase!=1||now>=m.arrival){message="Only an outbound expedition can be recalled.";return false;}
            long duration=Math.Max(Second,m.arrival-m.departure),travelled=Math.Max(0,Math.Min(duration,now-m.departure));
            m.returnFraction=(float)(travelled/(double)duration);m.returnStart=now;m.returnAt=now+Math.Max(Second,travelled);
            m.phase=2;m.recalled=true;message="Expedition recalled. Spent stamina is not refunded.";return true;
        }
        public static bool Arrive(GameState s,long now,out string message){
            var m=s.march;if(m==null||m.phase!=1||now<m.arrival){message="Expedition has not arrived.";return false;}
            var site=WorldCatalog.Find(m.siteId);if(site==null){Recover(s);message="Invalid expedition recovered.";return true;}
            if(site.Combat){
                var snapshot=new GameState{infantry=m.infantry,cavalry=m.cavalry,archers=m.archers,siege=m.siege,wolfStars=m.heroStars,wolfLevel=m.heroLevel,wolfElement=m.heroElement,tactics=m.tactics};
                var result=BattleResolver.Resolve(snapshot,site.Level,site.Enemy,site.Kind==SiteKind.Hunt,site.Name);
                s.reportSerial=Counter((long)s.reportSerial+1);result.serial=s.reportSerial;m.result=result;
                m.infantry-=result.infantryLost;m.cavalry-=result.cavalryLost;m.archers-=result.archersLost;m.siege-=result.siegeLost;
                m.woundedInfantry=result.infantryLost*3/4;m.woundedCavalry=result.cavalryLost*3/4;
                m.woundedArchers=result.archersLost*3/4;m.woundedSiege=result.siegeLost*3/4;
                if(result.victory){m.food=100+site.Level*40;m.wood=90+site.Level*35;m.stone=40+site.Level*20;m.gold=45+site.Level*15;m.xp=45+site.Level*15;m.shards=site.Kind==SiteKind.Camp?5:3;}else m.xp=10;
            }else{
                int amount=m.Army*(6+site.Level*3);
                switch(site.Kind){case SiteKind.Food:m.food=amount;break;case SiteKind.Wood:m.wood=amount;break;case SiteKind.Stone:m.stone=amount;break;case SiteKind.Gold:m.gold=Math.Max(1,amount/3);break;}
            }
            m.phase=2;m.returnStart=m.arrival;m.returnFraction=1;message="Expedition returning from "+site.Name+".";return true;
        }
        public static bool Return(GameState s,long now,out string message){
            var m=s.march;if(m==null||m.phase!=2||now<m.returnAt){message="Expedition has not returned.";return false;}
            var site=WorldCatalog.Find(m.siteId);
            RestoreTroops(s,m);
            // Invalid sites and recalled troops must not apply any rewards even if a save was malformed.
            if(site!=null&&!m.recalled&&(!site.Combat||m.result!=null)){
                AddResources(s,m.food,m.wood,m.stone,m.gold);
                s.wolfXp=Counter((long)s.wolfXp+Math.Max(0,m.xp));s.wolfShards=Counter((long)s.wolfShards+Math.Max(0,m.shards));
                if(m.result!=null){
                    s.lastReport=m.result;if(m.result.victory){s.battlesWon=Counter((long)s.battlesWon+1);
                        if(site.Kind==SiteKind.Hunt)s.huntsWon=Counter((long)s.huntsWon+1);
                        if(site.Kind==SiteKind.Camp&&site.Level==s.campaignProgress+1)s.campaignProgress=site.Level;
                    }
                    message=m.result.victory?"Victorious expedition returned.":"Expedition returned after defeat.";
                }else{if(!site.Combat)s.gatheredResources=Counter((long)s.gatheredResources+m.food+m.wood+m.stone+m.gold);
                    message="Gathering expedition returned with supplies.";}
            }else message="Recalled troops have returned home.";
            s.march=new MarchState();return true;
        }
        public static void Recover(GameState s){
            if(s.march!=null&&s.march.Active)RestoreTroops(s,s.march);
            s.march=new MarchState();
        }
        static void RestoreTroops(GameState s,MarchState m){
            s.infantry=Units((long)s.infantry+Math.Max(0,m.infantry));s.cavalry=Units((long)s.cavalry+Math.Max(0,m.cavalry));
            s.archers=Units((long)s.archers+Math.Max(0,m.archers));s.siege=Units((long)s.siege+Math.Max(0,m.siege));
            s.woundedInfantry=Units((long)s.woundedInfantry+Math.Max(0,m.woundedInfantry));s.woundedCavalry=Units((long)s.woundedCavalry+Math.Max(0,m.woundedCavalry));
            s.woundedArchers=Units((long)s.woundedArchers+Math.Max(0,m.woundedArchers));s.woundedSiege=Units((long)s.woundedSiege+Math.Max(0,m.woundedSiege));
        }
        public static void AddResources(GameState s,int food,int wood,int stone,int gold){
            s.food=Resource((long)s.food+Math.Max(0,food));s.wood=Resource((long)s.wood+Math.Max(0,wood));s.stone=Resource((long)s.stone+Math.Max(0,stone));s.gold=Resource((long)s.gold+Math.Max(0,gold));
        }
        static int Resource(long n)=>(int)Math.Max(0,Math.Min(1000000000L,n));
        static int Units(long n)=>(int)Math.Max(0,Math.Min(1000000L,n));
        internal static int Counter(long n)=>(int)Math.Max(0,Math.Min(int.MaxValue,n));
    }
}
