"""Produce a deterministic-format fixture from real server code; no live users or secrets."""
import json, tempfile, uuid
from pathlib import Path
from realm_api import Realm
with tempfile.TemporaryDirectory() as folder:
    time=[1_800_000_000]
    r=Realm(str(Path(folder)/"test.sqlite"),lambda:time[0])
    a=r.request("POST","/v1/register",dict(name="FixtureWolf",password="fixture-only-password"),"")["token"]
    b=r.request("POST","/v1/register",dict(name="FixtureRaven",password="fixture-only-password"),"")["token"]
    def get(t):return r.request("GET","/v1/realm",{},t)
    def action(t,a,**kw):return r.request("POST","/v1/action",dict(action=a,nonce=uuid.uuid4().hex,**kw),t)
    action(a,"upgrade");action(b,"upgrade");action(a,"train",unit=0,count=20)
    time[0]+=1900
    bid=get(b)["selfId"];troops=get(a)["state"]["troops"]
    action(a,"raid",target=bid,troops=troops);time[0]+=200
    action(a,"create_alliance",name="Fixture Crest")
    action(b,"join_alliance",target=get(a)["allianceId"])
    action(b,"chat",text="Fixture chat.")
    # Real progression data, after completed online city and hero actions.
    action(a,"upgrade",name="Farm");action(a,"research",name="Agriculture");action(a,"daily")
    for _ in range(5):action(a,"evolve")
    action(a,"element",element=2)
    time[0]+=25
    available=get(a)["state"]["troops"]
    assert sum(available)>0
    action(a,"expedition",name="meadow_hunt",troops=available)
    time[0]+=16
    actual=get(a)
    assert actual["state"]["lastPveReport"] is not None
    output=Path(__file__).parent/"fixtures"/"realm_snapshot.json"
    output.write_text(json.dumps(actual,indent=2,sort_keys=True)+"\n")
    print(output.name, len(actual["reports"]), "PvP report,", len(actual["members"]), "members; PvE report included")
    available=actual["state"]["troops"];plan=[0]*4
    for i,v in enumerate(available):
        if v>0:plan[i]=1;break
    assert sum(plan)==1
    action(a,"expedition",name="berries",troops=plan);time[0]+=3
    march=get(a)
    assert march["state"]["march"]["phase"]=="outbound"
    (output.parent/"realm_march_snapshot.json").write_text(json.dumps(march,indent=2,sort_keys=True)+"\n")
    # Advance the gathering trip, then dispatch a real neutral-territory march.
    time[0]+=180
    actual=get(a)
    fort=next(f for f in actual["world"]["forts"] if f["level"]==1)
    plan=[0]*4
    for i,v in enumerate(actual["state"]["troops"]):
        if v>0:plan[i]=1;break
    assert sum(plan)==1
    action(a,"capture",name=fort["id"],troops=plan)
    time[0]+=2
    geo=get(a)
    assert geo["state"]["march"]["kind"]=="fort"
    assert geo["state"]["march"]["toX"]==fort["x"]
    (output.parent/"realm_geography_snapshot.json").write_text(json.dumps(geo,indent=2,sort_keys=True)+"\n")
    # Two genuine allied accounts muster and launch, then return a shared replay.
    time[0]+=180
    action(a,"train",unit=0,count=20);action(b,"train",unit=0,count=20)
    time[0]+=60
    def contribution(t):
        return [min(n,20) for n in get(t)["state"]["troops"]]
    actual=get(a);fort=next(f for f in actual["world"]["forts"] if f["level"]==1 and not f["allianceId"])
    group=action(a,"rally_create",name=fort["id"],troops=contribution(a))["rallies"][0]
    rally=action(b,"rally_join",target=group["id"],troops=contribution(b))
    assert rally["state"]["march"]["phase"]=="assembling" and rally["rallies"][0]["members"]==2
    (output.parent/"realm_rally_assembly.json").write_text(json.dumps(rally,indent=2,sort_keys=True)+"\n")
    time[0]=group["due"]
    rally=get(b);assert rally["state"]["march"]["phase"]=="outbound"
    (output.parent/"realm_rally_outbound.json").write_text(json.dumps(rally,indent=2,sort_keys=True)+"\n")
    time[0]=rally["state"]["march"]["due"]
    rally=get(b);assert rally["state"]["march"]["phase"]=="returning"
    (output.parent/"realm_rally_returning.json").write_text(json.dumps(rally,indent=2,sort_keys=True)+"\n")
    time[0]+=180
    rally=get(b);assert rally["state"]["lastRallyReport"] is not None and rally["state"]["lastRallyReport"]["victory"]
    (output.parent/"realm_rally_report.json").write_text(json.dumps(rally,indent=2,sort_keys=True)+"\n")
