using System;
namespace BeastsAndBanners.Core
{
    public sealed class QuestDefinition
    {
        public readonly string Id,Title,Description;
        public readonly int Target,Food,Wood,Stone,Gold,Shards;
        public readonly Func<GameState,int> Value;
        public QuestDefinition(string id,string title,string description,int target,Func<GameState,int> value,int food,int wood,int stone,int gold,int shards){
            Id=id;Title=title;Description=description;Target=target;Value=value;Food=food;Wood=wood;Stone=stone;Gold=gold;Shards=shards;}
        public int Progress(GameState state)=>Math.Max(0,Math.Min(Target,Value(state)));
        public bool Completed(GameState state)=>Progress(state)>=Target;
        public bool Claimed(GameState state)=>state.claimedQuests!=null&&state.claimedQuests.Contains(Id);
    }
    public static class QuestCatalog
    {
        public static readonly QuestDefinition[] All={
            new QuestDefinition("hall2","Raise the banner","Reach Town Hall level 2.",2,s=>s.townHallLevel,240,240,160,80,2),
            new QuestDefinition("train10","First recruits","Finish training 10 troops.",10,s=>s.trainedUnits,180,120,80,55,2),
            new QuestDefinition("research1","The scholar's path","Finish any research.",1,s=>s.researchLevel,120,220,80,75,2),
            new QuestDefinition("hunt1","Into the wild","Win a hunt and return home.",1,s=>s.huntsWon,260,160,100,60,3),
            new QuestDefinition("gather200","Stock the granary","Return with 200 gathered resources.",200,s=>s.gatheredResources,220,220,120,80,2),
            new QuestDefinition("star1","Wolf's awakening","Evolve Wolf to one star.",1,s=>s.wolfStars,220,120,100,75,4),
            new QuestDefinition("element","Spirit bond","Choose Wolf's element.",1,s=>s.wolfElement>=0?1:0,180,180,100,120,3),
            new QuestDefinition("camp1","A foothold","Secure Thornwatch camp.",1,s=>s.campaignProgress,300,300,230,120,4),
            new QuestDefinition("hall3","Stone and timber","Reach Town Hall level 3.",3,s=>s.townHallLevel,400,400,320,160,3),
            new QuestDefinition("heal10","Look after your own","Heal 10 wounded troops.",10,s=>s.healedUnits,220,120,100,90,3),
            new QuestDefinition("hunt5","Warden of the wild","Win five hunts.",5,s=>s.huntsWon,380,380,230,170,6),
            new QuestDefinition("star2","A greater guardian","Evolve Wolf to two stars.",2,s=>s.wolfStars,450,450,350,160,6),
            new QuestDefinition("camp3","Beyond the valley","Secure the first three camps.",3,s=>s.campaignProgress,600,600,450,240,7),
            new QuestDefinition("siege","Engineers of war","Train ten siege crews.",10,s=>s.trainedSiege,500,500,300,200,5),
            new QuestDefinition("hall6","Alpine stronghold","Reach Town Hall level 6.",6,s=>s.townHallLevel,900,900,700,350,8),
            new QuestDefinition("camp6","Banner of the valley","Secure the Iron Banner camp.",6,s=>s.campaignProgress,1400,1400,900,550,12)
        };
        public static QuestDefinition Find(string id){foreach(var q in All)if(q.Id==id)return q;return null;}
        public static bool Claim(GameState state,string id,out string message){
            var q=Find(id);if(q==null){message="Unknown quest.";return false;}
            if(q.Claimed(state)){message="Quest reward already received.";return false;}
            if(!q.Completed(state)){message="Quest is not complete.";return false;}
            if(state.claimedQuests==null)state.claimedQuests=new System.Collections.Generic.List<string>();
            state.claimedQuests.Add(id);ExpeditionRules.AddResources(state,q.Food,q.Wood,q.Stone,q.Gold);
            state.wolfShards=ExpeditionRules.Counter((long)state.wolfShards+q.Shards);
            message=q.Title+" reward claimed.";return true;
        }
    }
}
