using System;
using System.Collections.Generic;
using BeastsAndBanners.Core;
using BeastsAndBanners.Combat;

namespace BeastsAndBanners.Online
{
    /// <summary>Read-only adapter from the authoritative server snapshot to the existing native
    /// scene/UI model. It creates a fresh detached GameState; the local GameManager never receives it.
    /// Online time is derived from the server's Unix clock, never the device's wall clock.</summary>
    public static class RealmProjection
    {
        public const long EpochTicks=621355968000000000L;
        public static long Ticks(long unixSeconds){
            if(unixSeconds<0||unixSeconds>(DateTime.MaxValue.Ticks-EpochTicks)/TimeSpan.TicksPerSecond)return 0;
            return EpochTicks+unixSeconds*TimeSpan.TicksPerSecond;
        }
        static long EndTicks(long seconds)=>seconds>0?Ticks(seconds):0;
        static bool ValidArray(int[] array,int length,int min,int max){
            if(array==null||array.Length!=length)return false;
            foreach(int value in array)if(value<min||value>max)return false;
            return true;
        }
        static TimedJob Job(string kind,string target,int amount,long due){
            return due>0?new TimedJob{kind=kind,target=target??"",amount=amount,endsAt=EndTicks(due)}:new TimedJob();
        }
        public static bool TryCreate(RealmResponse response,out GameState result){
            result=null;var s=response?.state;
            if(response==null||!response.ok||s==null||s.schema!=2||Ticks(response.serverTime)<=0||
                !ValidArray(s.levels,8,1,25)||!ValidArray(s.techs,3,0,50)||!ValidArray(s.troops,4,0,1000000)||!ValidArray(s.wounded,4,0,1000000)||
                s.hall!=s.levels[0]||s.wolfLevel<1||s.wolfLevel>60||s.wolfStars<0||s.wolfStars>5||s.wolfParts<0||s.wolfParts>4||
                s.wolfElement< -1||s.wolfElement>3||s.stamina<0||s.stamina>100||s.campaignProgress<0||s.campaignProgress>6||
                s.food<0||s.wood<0||s.stone<0||s.gold<0||s.wolfXp<0||s.wolfShards<0)return false;
            if(s.buildAt>0&&Array.IndexOf(GameManager.Buildings,s.buildTarget)<0)return false;
            if(s.researchAt>0&&Array.IndexOf(GameManager.Technologies,s.researchTarget)<0)return false;
            if(s.trainAt>0&&(s.trainType<0||s.trainType>=4||s.trainCount<1))return false;
            if(s.healAt>0&&s.healCount<1)return false;
            var view=new GameState{
                food=s.food,wood=s.wood,stone=s.stone,gold=s.gold,
                townHallLevel=s.levels[0],barracksLevel=s.levels[1],farmLevel=s.levels[2],woodcutterLevel=s.levels[3],
                quarryLevel=s.levels[4],forgeLevel=s.levels[5],academyLevel=s.levels[6],hospitalLevel=s.levels[7],
                agriculture=s.techs[0],engineering=s.techs[1],tactics=s.techs[2],researchLevel=s.techs[0]+s.techs[1]+s.techs[2],
                infantry=s.troops[0],cavalry=s.troops[1],archers=s.troops[2],siege=s.troops[3],troops=RealmClient.Sum(s.troops),
                woundedInfantry=s.wounded[0],woundedCavalry=s.wounded[1],woundedArchers=s.wounded[2],woundedSiege=s.wounded[3],
                wolfStars=s.wolfStars,wolfParts=s.wolfParts,wolfLevel=s.wolfLevel,wolfXp=s.wolfXp,wolfShards=s.wolfShards,wolfElement=s.wolfElement,
                stamina=s.stamina,dayReward=s.dayReward,battlesWon=s.battlesWon,huntsWon=s.huntsWon,campaignProgress=s.campaignProgress,
                gatheredResources=s.gatheredResources,trainedUnits=s.trainedUnits,trainedSiege=s.trainedSiege,healedUnits=s.healedUnits,
                reportSerial=s.pveReportSerial,
                claimedQuests=new List<string>(s.claimedQuests??Array.Empty<string>()),
                lastProductionTicks=Ticks(s.produced),lastStaminaTicks=Ticks(s.staminaAt),
                lastRewardDay=s.lastDaily<0?-1:EpochTicks/TimeSpan.TicksPerDay+s.lastDaily,
                construction=Job("Build",s.buildTarget,1,s.buildAt),
                training=Job("Train",s.trainType>=0&&s.trainType<4?GameManager.Troops[s.trainType]:"",s.trainCount,s.trainAt),
                research=Job("Research",s.researchTarget,1,s.researchAt),
                healing=Job("Heal","Wounded",s.healCount,s.healAt)
            };
            if(s.lastPveReport!=null){var replay=s.lastPveReport.Replay();if(BattleReplayView.ValidReport(replay))view.lastReport=replay;}
            if(s.HasMarch){
                var m=s.march;
                if((m.kind!="pve"&&m.kind!="raid"&&m.kind!="fort"&&m.kind!="rally")||(m.phase!="outbound"&&m.phase!="returning"&&!(m.kind=="rally"&&m.phase=="assembling"))||
                    !ValidArray(m.troops,4,0,1000000)||!ValidArray(m.wounded,4,0,1000000)||
                    m.travel<1||m.travel>86400||m.arrival<m.departure||m.due<m.departure||Ticks(m.due)<=0||
                    (m.kind=="pve"&&WorldCatalog.Find(m.siteId)==null))return false;
                view.march=new MarchState{
                    siteId=m.kind=="pve"?m.siteId:m.kind=="fort"?"realm_fort":m.kind=="rally"?"realm_rally":"realm_raid",phase=m.phase=="assembling"?3:m.phase=="outbound"?1:2,
                    departure=Ticks(m.departure),arrival=Ticks(m.phase=="assembling"?m.due:m.arrival),
                    returnAt=Ticks(m.phase=="outbound"?m.arrival+m.travel:m.due),
                    returnStart=EndTicks(m.returnStart),returnFraction=Math.Max(0,Math.Min(1,m.returnFraction)),recalled=m.recalled,
                    infantry=m.troops[0],cavalry=m.troops[1],archers=m.troops[2],siege=m.troops[3],
                    woundedInfantry=m.wounded[0],woundedCavalry=m.wounded[1],woundedArchers=m.wounded[2],woundedSiege=m.wounded[3],
                    heroStars=m.heroStars,heroLevel=m.heroLevel,heroElement=m.heroElement,tactics=m.tactics
                };
            }
            result=view;return true;
        }
    }
}
