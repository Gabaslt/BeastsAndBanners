using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using BeastsAndBanners.Core;
using BeastsAndBanners.Combat;
namespace BeastsAndBanners.Editor
{
    public static class CombatRegressionChecks
    {
        [MenuItem("Beasts & Banners/Run deterministic checks")]
        public static void Run(){
            var initial=new GameState();Require(initial.Army==30,"Starting troops");
            Require(initial.Level("Town Hall")==1&&initial.Level("Unknown")==0,"Building catalog");
            initial.SetLevel("Forge",3);Require(initial.Level("Forge")==3,"Set building level");
            // Four-class deterministic combat across enemy strengths.
            for(int stage=1;stage<=50;stage++){
                var a=new GameState{infantry=50,cavalry=20,archers=30,siege=10,wolfStars=2,tactics=2};
                var first=BattleResolver.Resolve(a,stage);var second=BattleResolver.Resolve(a,stage);
                Require(first.PlayerLost==second.PlayerLost&&first.enemyLost==second.enemyLost&&first.victory==second.victory,"Deterministic results");
                Require(first.infantryLost>=0&&first.infantryLost<=a.infantry,"Infantry conservation");
                Require(first.cavalryLost>=0&&first.cavalryLost<=a.cavalry,"Cavalry conservation");
                Require(first.archersLost>=0&&first.archersLost<=a.archers,"Archer conservation");
                Require(first.siegeLost>=0&&first.siegeLost<=a.siege,"Siege conservation");
                Require(a.Army==110,"Battle must not mutate input");
                Require(BattleReplayView.ValidReport(first),"Replay validates actual combat rounds");
                int previous=a.Army,previousEnemy=first.enemyStart;
                foreach(var r in first.rounds){
                    Require(r.playerRemaining>=0&&r.playerRemaining==previous-r.playerLosses,"Player round conservation");
                    Require(r.enemyRemaining>=0&&r.enemyRemaining==previousEnemy-r.enemyLosses,"Enemy round conservation");
                    Require(BattleResolver.Sum(r.playerComposition)==r.playerRemaining,"Visual player report matches result");
                    Require(BattleResolver.Sum(r.enemyComposition)==r.enemyRemaining,"Visual enemy report matches result");
                    previous=r.playerRemaining;previousEnemy=r.enemyRemaining;
                }
                Require(previous==a.Army-first.PlayerLost,"Final army conservation");
                Require(previousEnemy==first.enemyStart-first.enemyLost,"Enemy conservation");
            }
            var noArmy=new GameState{infantry=0,cavalry=0,archers=0,siege=0};Require(!BattleResolver.Resolve(noArmy,1).victory,"Empty army cannot win");
            var stacked=new GameState{infantry=400,cavalry=300,archers=300,siege=100,wolfStars=5,wolfLevel=30};
            Require(BattleResolver.Resolve(stacked,1).victory,"Overwhelming army wins");
            // Unique map identifiers and campaign gates.
            var ids=new HashSet<string>();int camps=0;
            foreach(var site in WorldCatalog.Sites){
                Require(ids.Add(site.Id),"Unique map IDs");Require(site.TravelSeconds>0&&site.Stamina>=0,"Map timer valid");
                if(site.Kind==SiteKind.Camp){camps++;Require(site.RequiredCampaign==site.Level-1,"Sequential campaign unlock");}
            }
            Require(camps==6,"Campaign stage count");Require(WorldCatalog.Unlocked(WorldCatalog.Find("camp_1"),initial),"First camp available");
            Require(!WorldCatalog.Unlocked(WorldCatalog.Find("camp_2"),initial),"Second camp gated");
            initial.townHallLevel=2;initial.campaignProgress=1;Require(WorldCatalog.Cleared(WorldCatalog.Find("camp_1"),initial)&&WorldCatalog.Unlocked(WorldCatalog.Find("camp_2"),initial),"Camp advancement");
            ids.Clear();foreach(var q in QuestCatalog.All){Require(ids.Add(q.Id),"Unique quest IDs");Require(q.Target>0,"Quest target is valid");Require(q.Progress(initial)<=q.Target,"Quest progress cap");}
            var firstQuest=QuestCatalog.Find("hall2");Require(firstQuest.Completed(initial)&&!firstQuest.Claimed(initial),"Quest reward available");
            initial.claimedQuests.Add(firstQuest.Id);Require(firstQuest.Claimed(initial),"Quest claim persistence");
            // Serialize mid-march, including a report. This is essential for offline arrivals and returns.
            initial.march=new MarchState{siteId="meadow_hunt",phase=2,infantry=4,cavalry=3,archers=2,siege=1,returnAt=123456,result=BattleResolver.Resolve(stacked,1)};
            initial.lastReport=initial.march.result;var decoded=JsonUtility.FromJson<GameState>(JsonUtility.ToJson(initial));
            Require(decoded.march.Active&&decoded.march.Army==10&&decoded.march.returnAt==123456,"March save round trip");
            Require(decoded.march.result.rounds.Count==initial.march.result.rounds.Count&&decoded.lastReport.playerComposition.Length==4,"Battle save round trip");
            Require(QuestCatalog.Find("hall2").Claimed(decoded),"Quest save round trip");
            Require(BattleReplayView.ValidReport(decoded.lastReport),"Serialized report validates");
            decoded.lastReport.rounds[0].playerComposition[0]+=1;
            Require(!BattleReplayView.ValidReport(decoded.lastReport),"Tampered visual report is rejected");
            Require(BattleReplayView.RepresentedPieces(1000000,1,5)==1&&BattleReplayView.RepresentedPieces(1000000,0,5)==0,"Final survivor is represented exactly");
            Require(BattleReplayView.RepresentedPieces(20,10,5)==3&&BattleReplayView.RepresentedPieces(3,3,5)==3,"Representative count uses exact ceiling");
            ExpeditionLifecycle();
            Debug.Log("Beasts & Banners regression checks passed.");
        }
        static void ExpeditionLifecycle(){
            const long sec=TimeSpan.TicksPerSecond;long t=638700000000000000L;
            var gathering=new GameState();
            int home0=gathering.Army,food0=gathering.food;
            Require(ExpeditionRules.Depart(gathering,"berries",8,2,3,0,t,out _),"Gather expedition launch");
            Require(gathering.Army==home0-13&&gathering.march.Army==13,"March troop reservation");
            Require(!ExpeditionRules.Depart(gathering,"berries",1,0,0,0,t,out _),"Only one march");
            Require(!ExpeditionRules.Arrive(gathering,t+7*sec,out _),"Cannot resolve before arrival");
            Require(ExpeditionRules.Arrive(gathering,t+8*sec,out _),"Gather arrival");
            Require(gathering.food==food0&&gathering.march.food==117,"Rewards stay in transit");
            Require(!ExpeditionRules.Arrive(gathering,t+8*sec,out _),"Arrival cannot be duplicated");
            Require(!ExpeditionRules.Return(gathering,t+15*sec,out _),"Cannot return early");
            Require(ExpeditionRules.Return(gathering,t+16*sec,out _),"Gather return");
            Require(gathering.Army==home0&&gathering.food==food0+117&&gathering.gatheredResources==117,"Gather conservation");
            Require(!ExpeditionRules.Return(gathering,t+16*sec,out _)&&gathering.food==food0+117,"No duplicate rewards");
            var recall=new GameState();int oldStamina=recall.stamina;
            Require(ExpeditionRules.Depart(recall,"meadow_hunt",5,2,3,0,t,out _),"Hunt launch");
            Require(ExpeditionRules.Recall(recall,t+3*sec,out _),"Recall outbound");
            Require(recall.march.recalled&&recall.march.returnAt==t+6*sec,"Recall timer proportional");
            Require(!ExpeditionRules.Arrive(recall,t+8*sec,out _),"Recall cannot start battle");
            Require(ExpeditionRules.Return(recall,t+6*sec,out _),"Recall return");
            Require(recall.Army==30&&recall.stamina==oldStamina-5&&recall.wolfXp==0&&recall.battlesWon==0,"Recall conservation");
            var camp=new GameState{infantry=40,cavalry=20,archers=20,townHallLevel=2};
            Require(!ExpeditionRules.Depart(camp,"camp_2",10,0,0,0,t,out _),"Campaign gate");
            Require(ExpeditionRules.Depart(camp,"camp_1",40,20,20,0,t,out _),"First camp launch");
            Require(ExpeditionRules.Arrive(camp,t+12*sec,out _),"Camp encounter");
            var report=camp.march.result;Require(report!=null&&report.victory&&camp.campaignProgress==0,"Report generated, progress pending");
            int alive=camp.march.Army,wounded=camp.march.woundedInfantry+camp.march.woundedCavalry+camp.march.woundedArchers;
            Require(alive+report.PlayerLost==80,"Battle losses conserved");
            Require(ExpeditionRules.Return(camp,t+24*sec,out _),"Camp return");
            Require(camp.Army==alive&&camp.Wounded==wounded&&camp.campaignProgress==1&&camp.lastReport==report,"Camp return commits exact result");
            Require(!ExpeditionRules.Depart(camp,"camp_1",1,0,0,0,t+25*sec,out _),"Camp cannot be farmed twice");
            int shards=camp.wolfShards;Require(QuestCatalog.Claim(camp,"hall2",out _),"Quest claim");
            Require(!QuestCatalog.Claim(camp,"hall2",out _)&&camp.wolfShards==shards+2,"Quest grants once");
        }
        static void Require(bool condition,string label){if(!condition)throw new Exception("Regression check failed: "+label);}
    }
}
