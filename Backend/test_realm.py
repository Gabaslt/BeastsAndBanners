"""Real HTTP + SQLite integration checks, runnable with python3 -m unittest -v."""
import concurrent.futures, http.client, json, tempfile, threading, unittest, uuid
from http.server import ThreadingHTTPServer
from pathlib import Path
from realm_api import Realm, handler_for, battle

class RealmTests(unittest.TestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory();self.path=str(Path(self.tmp.name)/"realm.sqlite")
        self.now=1_800_000_000
        self.realm=Realm(self.path,lambda:self.now)
        self.server=ThreadingHTTPServer(("127.0.0.1",0),handler_for(self.realm))
        self.thread=threading.Thread(target=self.server.serve_forever,daemon=True);self.thread.start()
        self.port=self.server.server_address[1]
    def tearDown(self):
        self.server.shutdown();self.server.server_close();self.thread.join();self.tmp.cleanup()
    def req(self,path,token="",obj=None,status=200):
        conn=http.client.HTTPConnection("127.0.0.1",self.port,timeout=10)
        try:
            headers={"Authorization":"Bearer "+token}
            if obj is not None:headers["Content-Type"]="application/json"
            conn.request("GET" if obj is None else "POST","/v1/"+path,None if obj is None else json.dumps(obj),headers)
            response=conn.getresponse();body=json.loads(response.read())
            self.assertEqual(response.status,status,body)
            self.assertEqual(body["ok"],status==200,body)
            return body
        finally:conn.close()
    def register(self,name):
        return self.req("register",obj=dict(name=name,password="a-strong-test-password"))["token"]
    def get(self,t):return self.req("realm",t)
    def act(self,t,a,status=200,**params):
        return self.req("action",t,dict(action=a,nonce=uuid.uuid4().hex,**params),status)
    def test_auth_persistence_and_authority(self):
        a=self.register("Wolfguard")
        self.req("realm","",status=401)
        self.req("register",obj=dict(name="WOLFGUARD",password="a-strong-test-password"),status=409)
        self.req("login",obj=dict(name="Wolfguard",password="wrong-password"),status=401)
        old=self.get(a)
        # Unknown input fields are not merged into server state.
        self.act(a,"upgrade",food=999999999,hall=25)
        s=self.get(a)["state"];self.assertEqual(s["hall"],1);self.assertEqual(s["food"],1200)
        self.now+=25
        self.assertEqual(self.get(a)["state"]["hall"],2)
        # Open a second repository object against the real persisted database.
        copy=Realm(self.path,lambda:self.now)
        self.assertEqual(copy.request("GET","/v1/realm",{},a)["state"]["hall"],2)
        b=self.req("login",obj=dict(name="wolfguard",password="a-strong-test-password"))["token"]
        self.req("realm",a,status=401);self.req("logout",b,{});self.req("realm",b,status=401)
        with self.realm.connect() as db:
            row=db.execute("SELECT password,salt FROM players").fetchone()
            self.assertEqual(len(row["password"]),32);self.assertEqual(len(row["salt"]),16)
    def test_concurrent_idempotence_and_rollback(self):
        a=self.register("Raven")
        body=dict(action="upgrade",nonce=uuid.uuid4().hex)
        with concurrent.futures.ThreadPoolExecutor(max_workers=4) as pool:
            responses=list(pool.map(lambda _:self.req("action",a,body),range(4)))
        self.assertTrue(all(r["state"]["wood"]==1050 for r in responses))
        self.req("action",a,dict(body,action="daily"),409)
        self.act(a,"train",status=400,unit=3,count=1)
        self.act(a,"train",status=400,unit=0,count=999999)
        self.assertEqual(self.get(a)["state"]["food"],1200)
        self.act(a,"train",unit=0,count=10);self.now+=30
        self.assertEqual(self.get(a)["state"]["troops"],[25,7,8,0])
        self.act(a,"daily");self.act(a,"daily",status=400)
    def test_alliance_chat_help_owner(self):
        a=self.register("Captain");b=self.register("Sentry");c=self.register("Stranger")
        group=self.act(a,"create_alliance",name="Frost Banner")
        gid=group["allianceId"];aid=group["selfId"]
        self.act(b,"join_alliance",target=gid)
        before=self.act(a,"upgrade")["state"]["buildAt"]
        self.act(c,"help",status=400,target=aid)
        self.act(b,"help",target=aid)
        self.assertEqual(self.get(a)["state"]["buildAt"],before-5)
        self.act(b,"help",status=400,target=aid)
        self.act(b,"chat",text="Ready for the frontier.")
        self.assertEqual(self.get(a)["chat"][0]["name"],"Sentry")
        self.assertEqual(self.get(c)["chat"],[])
        self.act(a,"leave_alliance")
        self.assertEqual(self.get(b)["owner"],self.get(b)["selfId"])
        self.act(b,"leave_alliance");self.assertEqual(self.get(c)["alliances"],[])
    def test_raid_shields_arrival_return_and_report(self):
        a=self.register("Attacker");b=self.register("Defender")
        self.act(a,"upgrade");self.act(b,"upgrade")
        self.act(a,"train",unit=0,count=20)
        self.now+=60
        victim=self.get(b);bid=victim["selfId"]
        troops=self.get(a)["state"]["troops"]
        self.act(a,"raid",status=400,target=bid,troops=troops)
        self.now+=1800
        before_a=self.get(a)["state"];before_b=self.get(b)["state"]
        self.act(a,"raid",status=400,target=bid,troops=[-1,0,0,100])
        launched=self.act(a,"raid",target=bid,troops=troops)["state"]
        self.assertEqual(sum(launched["troops"]),0)
        self.assertEqual(launched["march"]["phase"],"outbound")
        self.now=launched["march"]["due"]
        arrived=self.get(b);d=arrived["state"];report=arrived["reports"][0]
        march=self.get(a)["state"]["march"];self.assertEqual(march["phase"],"returning")
        self.assertEqual(sum(d["troops"])+report["enemyLost"],sum(before_b["troops"]))
        self.assertEqual(sum(march["troops"])+report["playerLost"],sum(before_a["troops"]))
        self.assertGreater(d["shieldUntil"],self.now)
        self.now=march["due"]
        returned=self.get(a)
        self.assertIsNone(returned["state"]["march"])
        self.assertEqual(returned["state"]["troops"],march["troops"])
        self.assertEqual(returned["state"]["wounded"],march["wounded"])
        self.assertEqual(len(returned["reports"]),1);self.assertEqual(self.get(b)["reports"][0]["id"],report["id"])
        for _ in range(2):self.assertEqual(self.get(a)["state"]["troops"],march["troops"])
        if sum(returned["state"]["wounded"]):
            self.act(a,"heal");self.now+=100;self.assertLess(sum(self.get(a)["state"]["wounded"]),sum(march["wounded"]))
    def test_recall_and_same_alliance(self):
        a=self.register("Ranger");b=self.register("Sentinel")
        self.act(a,"upgrade");self.act(b,"upgrade");self.now+=1900
        bid=self.get(b)["selfId"];troops=self.get(a)["state"]["troops"]
        gid=self.act(a,"create_alliance",name="Oak Shield")["allianceId"]
        self.act(b,"join_alliance",target=gid)
        self.act(a,"raid",status=400,target=bid,troops=troops)
        self.act(b,"leave_alliance")
        self.act(a,"raid",target=bid,troops=troops)
        self.now+=5
        recall=self.act(a,"recall")["state"]["march"];self.assertEqual(recall["due"],self.now+5)
        self.now+=5
        s=self.get(a);self.assertEqual(s["state"]["troops"],troops);self.assertEqual(s["reports"],[])
        # Alliance changes before arrival prevent combat.
        self.now+=120
        self.act(a,"raid",target=bid,troops=troops)
        self.act(b,"join_alliance",target=gid)
        self.now+=120
        self.assertEqual(self.get(a)["state"]["troops"],troops);self.assertEqual(self.get(b)["reports"],[])
    def test_city_research_hero_and_quests(self):
        a=self.register("ProgressWolf")
        base=self.get(a)["state"];self.assertEqual(base["schema"],2);self.assertEqual(base["levels"],[1]*8)
        self.act(a,"upgrade",status=400,name="Farm")
        self.act(a,"element",status=400,element=1)
        self.act(a,"quest",status=400,name="hall2")
        self.act(a,"upgrade",name="Town Hall")
        self.act(a,"upgrade",status=400,name="Town Hall")
        self.now+=25
        s=self.act(a,"quest",name="hall2")["state"];self.assertEqual(s["wolfShards"],10)
        self.act(a,"quest",status=400,name="hall2")
        self.act(a,"upgrade",name="Farm");self.act(a,"research",name="Agriculture")
        self.now+=25
        s=self.get(a)["state"];self.assertEqual(s["levels"],[2,1,2,1,1,1,1,1]);self.assertEqual(s["techs"],[1,0,0])
        self.act(a,"quest",name="research1")
        self.act(a,"train",status=400,unit=3,count=1)
        self.act(a,"train",status=400,unit=0,count=21)
        self.act(a,"train",unit=0,count=10)
        for _ in range(5):self.act(a,"evolve")
        s=self.get(a)["state"];self.assertEqual((s["wolfStars"],s["wolfParts"]),(1,0))
        self.act(a,"evolve",status=400)
        self.act(a,"element",element=0);self.act(a,"element",status=400,element=1)
        self.act(a,"quest",name="element")
        self.now+=30;self.act(a,"quest",name="train10")
        s=self.get(a)["state"];self.assertEqual(s["trainedUnits"],10);self.assertEqual(s["wolfElement"],0)
    def test_pve_arrival_return_gather_and_recall(self):
        a=self.register("Hunter")
        self.act(a,"expedition",status=400,name="camp_2",troops=[1,0,0,0])
        self.act(a,"expedition",status=400,name="berries",troops=[-1,0,0,0])
        s=self.act(a,"expedition",name="berries",troops=[8,2,3,0])["state"]
        self.assertEqual(sum(s["troops"]),17);self.assertEqual(s["march"]["kind"],"pve")
        self.now+=8
        at=self.get(a)["state"];self.assertEqual(at["march"]["rewards"]["food"],117);self.assertEqual(at["gatheredResources"],0)
        before=at["food"];self.now+=8
        s=self.get(a)["state"];self.assertIsNone(s["march"]);self.assertEqual(s["gatheredResources"],117)
        self.assertEqual(sum(s["troops"]),30);self.assertGreaterEqual(s["food"],before+117)
        self.assertEqual(self.get(a)["state"]["gatheredResources"],117)
        self.act(a,"expedition",name="meadow_hunt",troops=[5,2,3,0]);self.now+=3
        m=self.act(a,"recall")["state"]["march"];self.assertTrue(m["recalled"]);self.assertAlmostEqual(m["returnFraction"],.375)
        self.now+=3;s=self.get(a)["state"];self.assertEqual(s["stamina"],95);self.assertEqual(s["wolfXp"],0);self.assertEqual(sum(s["troops"]),30)
        self.act(a,"expedition",name="meadow_hunt",troops=[15,7,8,0]);self.now+=8
        arrived=self.get(a)["state"];self.assertIsNone(arrived["lastPveReport"]);self.assertEqual(arrived["huntsWon"],0)
        report=arrived["march"]["report"];self.assertTrue(report["victory"])
        self.assertEqual(sum(arrived["march"]["troops"])+report["playerLost"],30)
        self.now+=8;s=self.get(a)["state"];self.assertEqual(s["huntsWon"],1);self.assertEqual(s["wolfXp"],60);self.assertEqual(s["lastPveReport"]["siteName"],"Meadow prowlers")
        self.act(a,"hero_level");self.act(a,"quest",name="hunt1")
        self.assertEqual(self.get(a)["state"]["wolfLevel"],2)
    def test_migration_and_production_poll_independence(self):
        a=self.register("Legacy")
        # Synthetic v1 persisted profile, no external accounts or client-provided data.
        with self.realm.transaction() as db:
            row=db.execute("SELECT id,state FROM players").fetchone()
            s=json.loads(row["state"])
            keys=("hall","food","wood","stone","gold","troops","wounded","produced","buildAt","trainAt","trainType","trainCount","healAt","healCount","shieldUntil","raidCooldown","march","wins","losses","points","lastDaily","helpedBy","helpedBuildAt")
            v1={k:s[k] for k in keys};v1["hall"]=3;v1["buildAt"]=self.now+25
            db.execute("UPDATE players SET state=? WHERE id=?",(json.dumps(v1),row["id"]))
        s=self.get(a)["state"];self.assertEqual(s["levels"],[3]*8);self.assertEqual(s["buildTarget"],"Town Hall")
        self.now+=25;s=self.get(a)["state"];self.assertEqual(s["levels"],[4]+[3]*7)
        from realm_api import produce,new_state
        begin=self.now;one=new_state(begin);many=new_state(begin)
        one["techs"][0]=many["techs"][0]=1
        for i in range(1,21):produce(many,begin+i*5)
        produce(one,begin+100)
        self.assertEqual((one["food"],one["wood"],one["foodRemainder"],one["woodRemainder"]),(many["food"],many["wood"],many["foodRemainder"],many["woodRemainder"]))
    def test_campaign_secure_once_and_shared_march(self):
        a=self.register("CampWolf");b=self.register("OtherWolf")
        self.act(a,"upgrade");self.act(b,"upgrade")
        self.act(a,"train",unit=0,count=20);self.now+=1900
        s=self.get(a)["state"];bid=self.get(b)["selfId"]
        self.act(a,"expedition",name="camp_1",troops=s["troops"])
        self.act(a,"raid",status=400,target=bid,troops=[1,0,0,0])
        self.now+=12
        self.assertEqual(self.get(a)["state"]["campaignProgress"],0)
        self.now+=12
        won=self.get(a)["state"];self.assertEqual(won["campaignProgress"],1)
        self.act(a,"expedition",status=400,name="camp_1",troops=[1,0,0,0]);self.act(a,"quest",name="camp1")
        self.assertEqual(self.get(a)["state"]["campaignProgress"],1)
    def test_offline_production_cap_and_stamina(self):
        a=self.register("LongSleep")
        self.act(a,"upgrade",name="Town Hall")
        self.act(a,"expedition",name="meadow_hunt",troops=[15,7,8,0])
        self.now+=48*3600
        s=self.req("login",obj=dict(name="LongSleep",password="a-strong-test-password"))
        state=self.get(s["token"])["state"]
        self.assertEqual(state["stamina"],100);self.assertEqual(state["hall"],2)
        self.assertEqual(state["huntsWon"],1)
        # Only 12 hours of passive production plus the one claimed expedition reward.
        self.assertEqual(state["food"],1200+(43200//5)*8+140)
        self.assertEqual(state["wolfXp"],60)
        self.assertEqual(self.get(s["token"])["state"]["wolfXp"],60)
    def test_catalog_parity(self):
        import re
        from realm_progression import SITES,QUESTS,BUILDINGS,TECHS
        root=Path(__file__).resolve().parent.parent
        cs=(root/"Assets/Scripts/Core/WorldCatalog.cs").read_text()
        pattern=r'new WorldSite\("([^"]+)","([^"]+)",SiteKind\.(\w+),([0-9]+),([0-9]+),([0-9]+),([0-9]+),([0-9]+),([0-9]+),'
        sites=[tuple(x[:3])+tuple(int(v) for v in x[3:]) for x in re.findall(pattern,cs)]
        self.assertEqual(tuple(sites),SITES)
        cs=(root/"Assets/Scripts/Core/QuestCatalog.cs").read_text()
        pattern=r'new QuestDefinition\("([^"]+)","[^"]+","[^"]+",([0-9]+),s=>[^,]+,([0-9]+),([0-9]+),([0-9]+),([0-9]+),([0-9]+)\)'
        vals={m[0]:(int(m[1]),tuple(int(v) for v in m[2:])) for m in re.findall(pattern,cs)}
        self.assertEqual(vals,{k:(v[1],v[2]) for k,v in QUESTS.items()})
        cs=(root/"Assets/Scripts/Core/GameManager.cs").read_text()
        self.assertEqual(tuple(re.findall(r'"([^"]+)"',re.search(r'Buildings=\{([^}]+)\}',cs).group(1))),BUILDINGS)
        self.assertEqual(tuple(re.findall(r'"([^"]+)"',re.search(r'Technologies=\{([^}]+)\}',cs).group(1))),TECHS)
    def test_geography_and_territory_capture(self):
        a=self.register("Atlas");b=self.register("RivalAtlas")
        # Geographic cities derive from persistent IDs and never from client-supplied coordinates.
        wa=self.get(a)["world"];wb=self.get(b)["world"]
        self.assertNotEqual((wa["x"],wa["z"]),(wb["x"],wb["z"]))
        self.assertTrue(any(x["name"]=="RivalAtlas" for x in wa["cities"]))
        self.act(a,"upgrade");self.act(b,"upgrade")
        self.act(a,"train",unit=0,count=20);self.act(b,"train",unit=0,count=20)
        self.now+=1900
        self.act(b,"train",unit=0,count=20);self.now+=60
        self.act(a,"create_alliance",name="Alpine Flag");self.act(b,"create_alliance",name="Rival Flag")
        wa=self.get(a);fort=next(f for f in wa["world"]["forts"] if f["level"]==1)
        fid=fort["id"];gid=wa["allianceId"]
        self.act(a,"capture",status=400,name="fort_100000_100000",troops=[1,0,0,0])
        m=self.act(a,"capture",name=fid,troops=wa["state"]["troops"])["state"]["march"]
        from realm_geography import travel_seconds
        self.assertEqual(m["travel"],travel_seconds(m["fromX"],m["fromZ"],m["toX"],m["toZ"]))
        self.assertEqual((m["toX"],m["toZ"]),(fort["x"],fort["z"]))
        self.assertEqual(self.get(a)["world"]["territories"],0)
        self.now=m["due"]
        arrived=self.get(a);state=arrived["state"]
        self.assertEqual(arrived["world"]["territories"],1)
        self.assertIsNone(state["lastWorldReport"])
        self.assertEqual(state["march"]["report"]["victory"],True)
        current=next(f for f in self.get(b)["world"]["forts"] if f["id"]==fid)
        self.assertEqual(current["allianceId"],gid)
        self.act(b,"capture",status=400,name=fid,troops=[1,0,0,0])
        self.now=state["march"]["due"]
        returned=self.get(a)["state"]
        self.assertEqual(returned["fortCaptures"],1);self.assertIsNone(returned["march"])
        self.assertTrue(returned["lastWorldReport"]["victory"])
        before=returned["gold"];after=self.act(a,"territory_daily")["state"]
        self.assertEqual(after["gold"],before+35)
        self.act(a,"territory_daily",status=400)
        self.now=current["protectedUntil"]+1
        before_b=self.get(b)
        m=self.act(b,"capture",name=fid,troops=before_b["state"]["troops"])["state"]["march"]
        self.now=m["due"]
        self.assertTrue(self.get(b)["state"]["march"]["report"]["victory"])
        self.assertEqual(self.get(a)["world"]["territories"],0)
        self.assertEqual(self.get(b)["world"]["territories"],1)
        self.now+=m["travel"];self.act(b,"leave_alliance")
        self.assertEqual(next(f for f in self.get(a)["world"]["forts"] if f["id"]==fid)["allianceId"],0)
    def test_territory_alliance_change_and_unique_coordinates(self):
        from realm_geography import spawn,fort_positions,in_range
        coords=[spawn(i) for i in range(1,5001)]
        self.assertEqual(len(set(coords)),5000)
        self.assertTrue(all(x%4==z%4==0 for x,z in coords))
        self.assertTrue(all(x%4!=0 and z%4!=0 for _,x,z,_ in fort_positions(0,0)))
        self.assertFalse(in_range(0,0,40,40))
        a=self.register("Nomad");self.act(a,"upgrade");self.now+=25
        self.act(a,"create_alliance",name="Nomad Banner")
        before=self.get(a);fort=next(f for f in before["world"]["forts"] if f["level"]==1)
        self.act(a,"capture",name=fort["id"],troops=before["state"]["troops"])
        self.act(a,"leave_alliance")
        self.now+=150
        after=self.get(a)
        self.assertEqual(after["world"]["territories"],0)
        self.assertEqual(after["state"]["troops"],before["state"]["troops"])
        self.assertIsNone(after["state"]["lastWorldReport"])
    def rally_setup(self,group_size=3):
        tokens=[self.register("RallyPlayer"+str(i)) for i in range(group_size+1)]
        for t in tokens:
            self.act(t,"upgrade");self.act(t,"train",unit=0,count=20)
        self.now+=60
        group=self.act(tokens[0],"create_alliance",name="Rally Crest")
        for t in tokens[1:group_size]:self.act(t,"join_alliance",target=group["allianceId"])
        fort=next(f for f in group["world"]["forts"] if f["level"]==1)
        return tokens,fort,group["allianceId"]
    def test_rally_muster_combat_conservation_and_replay(self):
        (a,b,c,d),fort,gid=self.rally_setup()
        initial=[self.get(t)["state"] for t in (a,b,c)]
        plans=[[20,5,3,0],[24,3,8,0],[15,7,4,0]]
        first=self.act(a,"rally_create",name=fort["id"],troops=plans[0]);r=first["rallies"][0]
        rid=r["id"];deadline=r["due"]
        self.assertEqual(r["members"],1);self.assertEqual(first["state"]["march"]["phase"],"assembling")
        self.assertEqual(self.get(d)["rallies"],[])
        self.act(d,"rally_join",status=400,target=rid,troops=[1,0,0,0])
        self.act(a,"expedition",status=400,name="berries",troops=[1,0,0,0])
        self.act(a,"leave_alliance",status=400)
        with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:
            request=dict(action="rally_join",nonce=uuid.uuid4().hex,target=rid,troops=plans[1])
            results=list(pool.map(lambda _:self.req("action",b,request),range(3)))
        self.assertTrue(all(x["rallies"][0]["members"]==2 for x in results))
        self.act(c,"rally_join",target=rid,troops=plans[2])
        self.assertEqual(self.get(a)["rallies"][0]["army"],sum(map(sum,plans)))
        for i,t in enumerate((a,b,c)):
            self.assertEqual(self.get(t)["state"]["troops"],[x-y for x,y in zip(initial[i]["troops"],plans[i])])
        self.now=deadline-1;self.assertEqual(self.get(a)["state"]["march"]["phase"],"assembling")
        self.now=deadline
        outbound=self.get(c);m=outbound["state"]["march"]
        self.assertEqual(m["phase"],"outbound")
        self.assertEqual(outbound["rallies"][0]["phase"],"outbound")
        self.assertEqual(self.get(a)["state"]["march"]["due"],m["due"])
        self.act(a,"rally_withdraw",status=400);self.act(a,"recall",status=400)
        self.now=m["due"]
        battle_states=[self.get(t)["state"] for t in (a,b,c)]
        reports=[s["march"]["report"] for s in battle_states]
        self.assertEqual(len({x["rallyId"] for x in reports}),1)
        self.assertTrue(all(x["victory"] for x in reports))
        self.assertEqual(sum(x["personalLost"] for x in reports),reports[0]["playerLost"])
        for i in range(4):self.assertEqual(sum(x["personalLossComposition"][i] for x in reports),reports[0]["playerLossComposition"][i])
        self.assertEqual(sum(r["playerLosses"] for r in reports[0]["rounds"]),reports[0]["playerLost"])
        for i,s in enumerate(battle_states):
            self.assertEqual(sum(plans[i]),sum(s["march"]["troops"])+reports[i]["personalLost"])
            self.assertEqual(s["march"]["phase"],"returning")
            self.assertEqual((s["march"]["fromX"],s["march"]["fromZ"]),(s["realmX"],s["realmZ"]))
        self.assertEqual(self.get(b)["world"]["territories"],1)
        self.assertEqual(self.get(b)["rallies"],[])
        # Restart the service against the same DB before the independently timed returns.
        copy=Realm(self.path,lambda:self.now)
        self.assertEqual(copy.request("GET","/v1/realm",{},b)["state"]["march"]["rallyId"],rid)
        self.now=max(s["march"]["due"] for s in battle_states)
        returned=[self.get(t)["state"] for t in (a,b,c)]
        for i,s in enumerate(returned):
            self.assertIsNone(s["march"]);self.assertEqual(s["rallyWins"],1)
            self.assertEqual(s["lastRallyReport"]["rallyId"],rid)
            self.assertEqual(s["troops"],[n-l for n,l in zip(initial[i]["troops"],reports[i]["personalLossComposition"])])
        self.assertEqual(sum(s["wolfShards"]-i["wolfShards"] for s,i in zip(returned,initial)),4)
        self.assertEqual(sum(s["points"]-i["points"] for s,i in zip(returned,initial)),12)
        self.assertEqual(self.get(c)["state"]["lastRallyReport"],returned[2]["lastRallyReport"])
    def test_rally_withdraw_and_expired_muster(self):
        (a,b,c,d),fort,gid=self.rally_setup()
        t_before=self.get(a)["state"]["troops"];b_before=self.get(b)["state"]["troops"]
        r=self.act(a,"rally_create",name=fort["id"],troops=[10,0,0,0])["rallies"][0]
        self.act(b,"rally_join",target=r["id"],troops=[12,0,0,0])
        self.now+=10;self.act(b,"rally_withdraw")
        self.assertEqual(self.get(a)["rallies"][0]["members"],1)
        self.assertEqual(self.get(b)["state"]["march"]["phase"],"returning")
        self.now+=20
        self.assertEqual(self.get(b)["state"]["troops"],b_before)
        self.now=r["due"]-1
        self.act(c,"rally_join",status=400,target=r["id"],troops=[10,0,0,0])
        self.now=r["due"]+2
        self.assertIsNone(self.get(a)["state"]["march"])
        self.assertEqual(self.get(a)["state"]["troops"],t_before)
        self.assertEqual(self.get(a)["world"]["territories"],0)
        self.assertIsNone(self.get(a)["state"]["lastRallyReport"])
        self.now+=25
        r=self.act(a,"rally_create",name=fort["id"],troops=[10,0,0,0])["rallies"][0]
        self.act(b,"rally_join",target=r["id"],troops=[10,0,0,0])
        self.now+=10
        self.act(a,"rally_withdraw")
        self.assertEqual(self.get(b)["rallies"],[])
        self.now+=30
        self.assertEqual(self.get(a)["state"]["troops"],t_before)
        self.assertEqual(self.get(b)["state"]["troops"],b_before)
        self.assertIsNone(self.get(b)["state"]["march"])
    def test_rally_target_changes_before_arrival(self):
        (a,b,c,d),fort,gid=self.rally_setup()
        # An allied solo capture during the gathering period cancels at the muster.
        r=self.act(a,"rally_create",name=fort["id"],troops=[20,0,0,0])["rallies"][0]
        self.act(b,"rally_join",target=r["id"],troops=[20,0,0,0])
        cstate=self.get(c)["state"]
        solo=self.act(c,"capture",name=fort["id"],troops=cstate["troops"])["state"]["march"]
        self.now=solo["due"];self.assertEqual(self.get(a)["world"]["territories"],1)
        self.now=r["due"]+100
        for t in (a,b):
            s=self.get(t)["state"];self.assertIsNone(s["march"]);self.assertIsNone(s["lastRallyReport"]);self.assertEqual(s["rallyWins"],0)
        self.assertEqual(self.get(a)["rallies"],[])
    def test_rally_rival_capture_after_departure(self):
        (a,b,c,d),fort,gid=self.rally_setup()
        rival=self.act(d,"create_alliance",name="Rival Rally")["allianceId"]
        a_before=self.get(a)["state"]["troops"];b_before=self.get(b)["state"]["troops"]
        r=self.act(a,"rally_create",name=fort["id"],troops=[20,0,0,0])["rallies"][0]
        self.act(b,"rally_join",target=r["id"],troops=[20,0,0,0])
        self.now=r["due"]-10
        solo=self.act(d,"capture",name=fort["id"],troops=self.get(d)["state"]["troops"])["state"]["march"]
        self.now=r["due"]
        group=self.get(a)["state"]["march"];self.assertEqual(group["phase"],"outbound")
        self.assertGreater(solo["due"],self.now)
        self.assertLess(solo["due"],group["due"])
        self.now=solo["due"]
        self.assertEqual(next(x for x in self.get(a)["world"]["forts"] if x["id"]==fort["id"])["allianceId"],rival)
        self.now=group["due"]
        self.assertEqual(self.get(b)["state"]["march"]["phase"],"returning")
        self.now+=180
        for token,before in ((a,a_before),(b,b_before)):
            s=self.get(token)["state"]
            self.assertIsNone(s["march"]);self.assertIsNone(s["lastRallyReport"])
            self.assertEqual(s["troops"],before);self.assertEqual(s["rallyWins"],0)
        self.assertEqual(self.get(a)["world"]["territories"],0)
    def test_rally_integer_allocations(self):
        from realm_rally import proportional,divide_losses
        import random
        rng=random.Random(18)
        for _ in range(400):
            weights=[rng.randrange(1000) for i in range(5)]
            if not sum(weights):continue
            amount=rng.randrange(sum(weights)+1);split=proportional(amount,weights)
            self.assertEqual(sum(split),amount);self.assertTrue(all(0<=x<=w for x,w in zip(split,weights)))
            self.assertEqual(split,proportional(amount,weights))
        m=[{"troops":[4,3,0,0]},{"troops":[9,1,6,0]},{"troops":[0,4,3,0]}];loss=[7,3,4,0]
        result=divide_losses(m,loss)
        self.assertEqual([sum(r[i] for r in result) for i in range(4)],loss)
        self.assertTrue(all(0<=r[i]<=p["troops"][i] for r,p in zip(result,m) for i in range(4)))
    def test_battle_conservation_random(self):
        import random
        r=random.Random(170)
        for _ in range(1000):
            a=[r.randrange(1000) for i in range(4)];b=[r.randrange(1000) for i in range(4)]
            p,e,win,rounds=battle(a,b,2,3)
            self.assertTrue(all(0<=x<=y for x,y in zip(p,a)));self.assertTrue(all(0<=x<=y for x,y in zip(e,b)))
            self.assertEqual(sum(x["playerLosses"] for x in rounds),sum(a)-sum(p))
            self.assertEqual(sum(x["enemyLosses"] for x in rounds),sum(b)-sum(e))
            self.assertEqual((p,e,win,rounds),battle(a,b,2,3))
if __name__=="__main__":unittest.main()
