using System;
using System.Collections.Generic;
namespace BeastsAndBanners.Core
{
    [Serializable] public class TimedJob
    {
        public string kind="", target="";
        public int amount;
        public long endsAt;
        public bool Active => !string.IsNullOrEmpty(kind);
        public void Clear(){kind="";target="";amount=0;endsAt=0;}
    }
    [Serializable] public class GameState
    {
        public int schema=3;
        public int food=1200,wood=1200,stone=700,gold=350;
        public int wolfStars=0,wolfLevel=1,wolfXp=0,wolfParts=0,wolfShards=8,wolfElement=-1;
        public int troops=30,infantry=15,cavalry=7,archers=8;
        public int siege,woundedInfantry,woundedCavalry,woundedArchers,woundedSiege;
        public int researchLevel,agriculture,engineering,tactics;
        public int townHallLevel=1,barracksLevel=1,farmLevel=1,woodcutterLevel=1,forgeLevel=1,academyLevel=1,hospitalLevel=1,quarryLevel=1;
        public int battlesWon,stamina=100,dayReward=0;
        public int campaignProgress,huntsWon,gatheredResources,trainedUnits,trainedSiege,healedUnits,reportSerial;
        public List<string> claimedQuests=new List<string>();
        public MarchState march=new MarchState();
        public BattleResultData lastReport;
        public long lastSavedUtcTicks,lastProductionTicks,lastStaminaTicks,lastRewardDay;
        public TimedJob construction=new TimedJob(),training=new TimedJob(),research=new TimedJob(),healing=new TimedJob();
        public int Army => infantry+cavalry+archers+siege;
        public int Wounded => woundedInfantry+woundedCavalry+woundedArchers+woundedSiege;
        public int Level(string id){
            switch(id){case "Town Hall":return townHallLevel;case "Barracks":return barracksLevel;case "Farm":return farmLevel;
            case "Lumber Mill":return woodcutterLevel;case "Forge":return forgeLevel;case "Academy":return academyLevel;
            case "Hospital":return hospitalLevel;case "Quarry":return quarryLevel;default:return 0;}
        }
        public void SetLevel(string id,int value){
            switch(id){case "Town Hall":townHallLevel=value;break;case "Barracks":barracksLevel=value;break;case "Farm":farmLevel=value;break;
            case "Lumber Mill":woodcutterLevel=value;break;case "Forge":forgeLevel=value;break;case "Academy":academyLevel=value;break;
            case "Hospital":hospitalLevel=value;break;case "Quarry":quarryLevel=value;break;}
        }
        public int Tech(string id){switch(id){case "Agriculture":return agriculture;case "Engineering":return engineering;case "Tactics":return tactics;default:return 0;}}
    }
}
