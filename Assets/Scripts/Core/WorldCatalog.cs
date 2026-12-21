using System;
using System.Collections.Generic;
namespace BeastsAndBanners.Core
{
    public enum SiteKind { Hunt, Camp, Food, Wood, Stone, Gold }
    [Serializable] public sealed class WorldSite
    {
        public string Id,Name;
        public SiteKind Kind;
        public int Level, RequiredHall, RequiredCampaign, Stamina, TravelSeconds, Enemy;
        public float X,Z;
        public WorldSite(string id,string name,SiteKind kind,int level,int hall,int campaign,int stamina,int travel,int enemy,float x,float z)
        {Id=id;Name=name;Kind=kind;Level=level;RequiredHall=hall;RequiredCampaign=campaign;Stamina=stamina;TravelSeconds=travel;Enemy=enemy;X=x;Z=z;}
        public bool Combat=>Kind==SiteKind.Camp||Kind==SiteKind.Hunt;
    }
    public static class WorldCatalog
    {
        public static readonly WorldSite[] Sites={
            new WorldSite("meadow_hunt","Meadow prowlers",SiteKind.Hunt,1,1,0,5,8,13,-2,-3.5f),
            new WorldSite("berries","Sunberry meadow",SiteKind.Food,1,1,0,0,8,0,3,-3),
            new WorldSite("cedar","Cedar grove",SiteKind.Wood,1,1,0,0,10,0,-4,1),
            new WorldSite("cairn","Old cairn",SiteKind.Stone,1,1,0,0,12,0,3.7f,2),
            new WorldSite("camp_1","Thornwatch camp",SiteKind.Camp,1,1,0,8,12,19,0,4.7f),
            new WorldSite("boar","Bramble tuskers",SiteKind.Hunt,2,2,0,7,15,27,-5.4f,-4),
            new WorldSite("brook","Silverbrook",SiteKind.Gold,2,2,1,0,18,0,5.7f,-.8f),
            new WorldSite("camp_2","Raven's crossing",SiteKind.Camp,2,2,1,9,16,32,5.0f,5.0f),
            new WorldSite("stag","Frosthorn herd",SiteKind.Hunt,3,3,1,9,20,43,-6.3f,3.8f),
            new WorldSite("camp_3","Ashwood outpost",SiteKind.Camp,3,3,2,10,22,49,-3.5f,6.7f),
            new WorldSite("grain","Golden highlands",SiteKind.Food,3,3,2,0,20,0,1,-6.6f),
            new WorldSite("camp_4","Ridgeguard fort",SiteKind.Camp,4,4,3,11,24,75,6.4f,-5),
            new WorldSite("crystal","Moonstone quarry",SiteKind.Stone,4,4,3,0,24,0,-7.0f,-.3f),
            new WorldSite("camp_5","Emberhold",SiteKind.Camp,5,5,4,12,27,105,6.5f,7),
            new WorldSite("camp_6","The Iron Banner",SiteKind.Camp,6,6,5,14,30,142,-7.4f,-6.7f)
        };
        public static WorldSite Find(string id){foreach(var site in Sites)if(site.Id==id)return site;return null;}
        public static bool Unlocked(WorldSite site,GameState state)=>site!=null&&state.townHallLevel>=site.RequiredHall&&state.campaignProgress>=site.RequiredCampaign;
        public static bool Cleared(WorldSite site,GameState state)=>site!=null&&site.Kind==SiteKind.Camp&&state.campaignProgress>=site.Level;
        public static string Requirement(WorldSite site,GameState state){
            if(site==null)return "Unknown site";
            if(Cleared(site,state))return "Secured";
            if(state.townHallLevel<site.RequiredHall)return "Town Hall "+site.RequiredHall+" required";
            if(state.campaignProgress<site.RequiredCampaign)return "Secure camp "+site.RequiredCampaign+" first";
            return "Available";
        }
    }
    [Serializable] public sealed class MarchState
    {
        public string siteId="";
        // 0 = idle, 1 = outbound, 2 = returning, 3 = online rally gathering.
        public int phase;
        public long departure,arrival,returnAt,returnStart;
        public float returnFraction=1;
        public bool recalled;
        public int infantry,cavalry,archers,siege;
        public int woundedInfantry,woundedCavalry,woundedArchers,woundedSiege;
        public int heroStars,heroLevel,heroElement,tactics;
        public int food,wood,stone,gold,xp,shards;
        public BattleResultData result;
        public bool Active=>phase==1||phase==2||phase==3;
        public int Army=>infantry+cavalry+archers+siege;
    }
    // Persisted report does not contain any UnityEngine objects.
    [Serializable] public sealed class BattleResultData
    {
        public int serial,stage,playerStart,enemyStart,infantryLost,cavalryLost,archersLost,siegeLost,enemyLost;
        public int[] playerComposition,enemyComposition;
        public string siteName;
        public bool victory;
        public List<BattleRoundData> rounds=new List<BattleRoundData>();
        public int PlayerLost=>infantryLost+cavalryLost+archersLost+siegeLost;
    }
    [Serializable] public sealed class BattleRoundData
    {
        public int round,playerRemaining,enemyRemaining,playerLosses,enemyLosses;
        public int[] playerComposition,enemyComposition;
    }
}
