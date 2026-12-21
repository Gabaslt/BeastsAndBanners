using System;
using System.IO;
using UnityEngine;
using BeastsAndBanners.Online;
using BeastsAndBanners.Combat;

namespace BeastsAndBanners.Editor
{
    /// <summary>Checks actual backend wire data against IL2CPP-compatible client DTOs before packaging.</summary>
    public static class OnlineContractChecks
    {
        static void Require(bool ok,string message){if(!ok)throw new Exception("Realm contract: "+message);}
        static RealmResponse LoadFixture(string file){
            string path=Path.Combine(Application.dataPath,"../Backend/fixtures/"+file);
            Require(File.Exists(path),"missing "+file);
            return JsonUtility.FromJson<RealmResponse>(File.ReadAllText(path));
        }
        public static void Run(){
            string path=Path.Combine(Application.dataPath,"../Backend/fixtures/realm_snapshot.json");
            Require(File.Exists(path),"backend fixture missing");
            var realm=JsonUtility.FromJson<RealmResponse>(File.ReadAllText(path));
            Require(realm!=null&&realm.ok&&realm.state!=null&&realm.serverTime>0&&realm.selfId>0,"snapshot parse");
            Require(realm.state.hall==2&&realm.state.troops!=null&&realm.state.troops.Length==4&&!realm.state.HasMarch,"state parse");
            Require(realm.allianceId>0&&realm.members!=null&&realm.members.Length==2&&realm.chat!=null&&realm.chat.Length==1,"alliance parse");
            Require(realm.world!=null&&realm.world.radius==18&&realm.world.cities.Length==2&&realm.world.forts.Length>0,"nearby geography parse");
            Require(realm.reports!=null&&realm.reports.Length==1,"report parse");
            var report=realm.reports[0];
            var replay=report.Replay();
            Require(replay!=null&&replay.playerComposition.Length==4&&replay.enemyComposition.Length==4&&replay.rounds.Count>0,"replay parse");
            int own=0,rival=0;
            foreach(var round in replay.rounds){own+=round.playerLosses;rival+=round.enemyLosses;}
            Require(own==replay.PlayerLost&&rival==replay.enemyLost,"replay conservation");
            Require(BattleReplayView.ValidReport(replay),"native replay validates actual server rounds");
            Require(RealmProjection.TryCreate(realm,out var city),"full city projection");
            Require(city.townHallLevel==2&&city.farmLevel==2&&city.barracksLevel==1&&city.agriculture==1,"independent building and research levels");
            Require(city.wolfStars==1&&city.wolfElement==2&&city.wolfLevel==1,"server Wolf progression");
            Require(city.lastReport!=null&&city.lastReport.siteName=="Meadow prowlers"&&BattleReplayView.ValidReport(city.lastReport),"actual PvE report");
            Require(city.Army==RealmClient.Sum(realm.state.troops),"projected army");
            int originalFood=realm.state.food;city.food=0;
            Require(realm.state.food==originalFood,"projection is detached from snapshot");
            string marchPath=Path.Combine(Application.dataPath,"../Backend/fixtures/realm_march_snapshot.json");
            Require(File.Exists(marchPath),"march fixture missing");
            var active=JsonUtility.FromJson<RealmResponse>(File.ReadAllText(marchPath));
            Require(RealmProjection.TryCreate(active,out var marchView),"project active march");
            Require(marchView.march.Active&&marchView.march.phase==1&&marchView.march.siteId=="berries"&&marchView.march.Army==1,"real PvE departure");
            Require(marchView.march.arrival-RealmProjection.Ticks(active.serverTime)==5*TimeSpan.TicksPerSecond,"server countdown");
            active.state.levels[0]=0;Require(!RealmProjection.TryCreate(active,out _),"reject malformed online city");

            string geoPath=Path.Combine(Application.dataPath,"../Backend/fixtures/realm_geography_snapshot.json");
            Require(File.Exists(geoPath),"geography fixture missing");
            var geo=JsonUtility.FromJson<RealmResponse>(File.ReadAllText(geoPath));
            Require(RealmProjection.TryCreate(geo,out var geoView),"geographic march projection");
            Require(geoView.march.Active&&geoView.march.siteId=="realm_fort"&&geo.state.march.targetFort!=null,"fort route kind");
            var route=geo.state.march;
            Require(route.fromX==geo.world.x&&route.fromZ==geo.world.z,"authoritative route origin");
            bool found=false;foreach(var fort in geo.world.forts)if(fort.id==route.targetFort&&fort.x==route.toX&&fort.z==route.toZ)found=true;
            Require(found,"authoritative route destination");
            int dx=route.toX-route.fromX,dz=route.toZ-route.fromZ;
            Require(route.travel==30+(int)Math.Ceiling(Math.Sqrt(dx*dx+dz*dz)*3),"distance travel parity");

            var muster=LoadFixture("realm_rally_assembly.json");
            Require(RealmProjection.TryCreate(muster,out var musterView),"rally assembly projection");
            Require(musterView.march.phase==3&&musterView.march.Active&&musterView.march.siteId=="realm_rally","assembly occupies active slot");
            Require(muster.rallies.Length==1&&muster.rallies[0].members==2&&muster.rallies[0].contributors.Length==2,"rally roster");
            Require(musterView.march.arrival==RealmProjection.Ticks(muster.rallies[0].due),"muster deadline");
            var outbound=LoadFixture("realm_rally_outbound.json");
            Require(RealmProjection.TryCreate(outbound,out var outboundView)&&outboundView.march.phase==1,"group march projection");
            Require(outbound.rallies[0].phase=="outbound"&&outbound.state.march.rallyId==muster.rallies[0].id,"shared rally identity");
            var returning=LoadFixture("realm_rally_returning.json");
            Require(RealmProjection.TryCreate(returning,out var returnView)&&returnView.march.phase==2&&returning.rallies.Length==0,"rally return projection");
            Require(returning.state.march.fromX==returning.world.x&&returning.state.march.fromZ==returning.world.z,"personal return route");
            var completed=LoadFixture("realm_rally_report.json");
            var groupReport=completed.state.lastRallyReport;
            Require(!completed.state.HasMarch&&groupReport!=null&&groupReport.victory&&groupReport.participants==2,"completed rally report");
            Require(groupReport.personalLossComposition.Length==4&&RealmClient.Sum(groupReport.personalLossComposition)==groupReport.personalLost,"personal loss accounting");
            Require(groupReport.personalLost<=groupReport.playerLost&&BattleReplayView.ValidReport(groupReport.Replay()),"aggregate replay accounting");

            Require(RealmClient.EndpointValid("https://realm.example.org",out var endpoint)&&endpoint=="https://realm.example.org","HTTPS endpoint");
            Require(!RealmClient.EndpointValid("http://realm.example.org",out _)&&!RealmClient.EndpointValid("https://name:secret@realm.example.org",out _)&&!RealmClient.EndpointValid("https://realm.example.org/other",out _),"unsafe endpoint accepted");
            var request=JsonUtility.ToJson(new RealmAction{action="raid",target=2,troops=new[]{1,2,3,0},nonce="0123456789abcdef0123456789abcdef"});
            Require(request.Contains("\"troops\":[1,2,3,0]")&&request.Contains("\"target\":2"),"action serialization");
            Debug.Log("Realm client contract verified against generated backend fixture.");
        }
    }
}
