"""Original city/campaign catalog and authoritative rules shared by the realm service.
Catalog order and amounts intentionally match the native offline prototype.
The server never accepts client resources, building levels, hero stats, time or rewards.
"""
BUILDINGS=("Town Hall","Barracks","Farm","Lumber Mill","Quarry","Forge","Academy","Hospital")
TECHS=("Agriculture","Engineering","Tactics")
# id,name,kind,level,required hall,required camps,stamina,travel seconds,enemy size
SITES=(
 ("meadow_hunt","Meadow prowlers","Hunt",1,1,0,5,8,13),
 ("berries","Sunberry meadow","Food",1,1,0,0,8,0),
 ("cedar","Cedar grove","Wood",1,1,0,0,10,0),
 ("cairn","Old cairn","Stone",1,1,0,0,12,0),
 ("camp_1","Thornwatch camp","Camp",1,1,0,8,12,19),
 ("boar","Bramble tuskers","Hunt",2,2,0,7,15,27),
 ("brook","Silverbrook","Gold",2,2,1,0,18,0),
 ("camp_2","Raven's crossing","Camp",2,2,1,9,16,32),
 ("stag","Frosthorn herd","Hunt",3,3,1,9,20,43),
 ("camp_3","Ashwood outpost","Camp",3,3,2,10,22,49),
 ("grain","Golden highlands","Food",3,3,2,0,20,0),
 ("camp_4","Ridgeguard fort","Camp",4,4,3,11,24,75),
 ("crystal","Moonstone quarry","Stone",4,4,3,0,24,0),
 ("camp_5","Emberhold","Camp",5,5,4,12,27,105),
 ("camp_6","The Iron Banner","Camp",6,6,5,14,30,142),
)
SITE={x[0]:x for x in SITES}
# ID: (state counter, target, [food, wood, stone, gold, shards])
QUESTS={
 "hall2":("hall",2,(240,240,160,80,2)),
 "train10":("trainedUnits",10,(180,120,80,55,2)),
 "research1":("researchLevel",1,(120,220,80,75,2)),
 "hunt1":("huntsWon",1,(260,160,100,60,3)),
 "gather200":("gatheredResources",200,(220,220,120,80,2)),
 "star1":("wolfStars",1,(220,120,100,75,4)),
 "element":("elementChosen",1,(180,180,100,120,3)),
 "camp1":("campaignProgress",1,(300,300,230,120,4)),
 "hall3":("hall",3,(400,400,320,160,3)),
 "heal10":("healedUnits",10,(220,120,100,90,3)),
 "hunt5":("huntsWon",5,(380,380,230,170,6)),
 "star2":("wolfStars",2,(450,450,350,160,6)),
 "camp3":("campaignProgress",3,(600,600,450,240,7)),
 "siege":("trainedSiege",10,(500,500,300,200,5)),
 "hall6":("hall",6,(900,900,700,350,8)),
 "camp6":("campaignProgress",6,(1400,1400,900,550,12)),
}
COUNTER_CAP=2_147_483_647

def counter(n):return min(COUNTER_CAP,max(0,n))

def progression_defaults(now,hall=1):
    return dict(schema=2,foodRemainder=0,woodRemainder=0,levels=[hall]*8,techs=[0]*3,buildTarget="",researchTarget="",researchAt=0,
                wolfStars=0,wolfParts=0,wolfLevel=1,wolfXp=0,wolfShards=8,wolfElement=-1,
                stamina=100,staminaAt=now,dayReward=0,campaignProgress=0,huntsWon=0,battlesWon=0,
                gatheredResources=0,trainedUnits=0,trainedSiege=0,healedUnits=0,claimedQuests=[],pveReportSerial=0,lastPveReport=None)

def migrate(s,now):
    # v1 tied every city function to Hall level. Preserve those derived capabilities by
    # starting all buildings at that Hall level, retain old queues/army/alliance/resources.
    if s.get("schema",1)<2:
        s.update(progression_defaults(now,max(1,min(25,s["hall"]))))
        if s["buildAt"]:s["buildTarget"]="Town Hall"
        if s.get("march"):
            m=s["march"];m.setdefault("kind","raid")
            m.setdefault("arrival",m["departure"]+m["travel"])
            m.setdefault("returnStart",m["arrival"])
            m.setdefault("returnFraction",1.0);m.setdefault("recalled",False)
            m.setdefault("heroStars",0);m.setdefault("heroLevel",1);m.setdefault("heroElement",-1);m.setdefault("tactics",0)
    s.setdefault("foodRemainder",0);s.setdefault("woodRemainder",0)
    s["hall"]=s["levels"][0]
    return s

def hero_stats(s):
    return dict(heroStars=s["wolfStars"],heroLevel=s["wolfLevel"],heroElement=s["wolfElement"],tactics=s["techs"][2])

def modifiers(snapshot):
    stars=snapshot["heroStars"];level=snapshot["heroLevel"];element=snapshot["heroElement"];tactics=snapshot["tactics"]
    atk=1+stars*.12+level*.025+tactics*.055+(.08 if element==1 else .05 if element==3 else 0)
    defense=1+stars*.035+tactics*.035+(.08 if element==2 else .045 if element==0 else 0)
    return atk,defense

def quest_progress(s,key):
    if key=="researchLevel":return sum(s["techs"])
    if key=="elementChosen":return int(s["wolfElement"]>=0)
    return s[key]

def pve_enemy(site):
    _,_,kind,level,_,_,_,_,count=site
    if kind=="Hunt":
        cavalry=count//3
        return [count-cavalry,cavalry,0,0]
    infantry=count//2;cavalry=count//5;siege=count//10 if level>=3 else 0
    return [infantry,cavalry,count-infantry-cavalry-siege,siege]

def pve_rewards(site,win,army):
    _,_,kind,level,*_=site
    if kind in ("Hunt","Camp"):
        if not win:return dict(food=0,wood=0,stone=0,gold=0,xp=10,shards=0)
        return dict(food=100+level*40,wood=90+level*35,stone=40+level*20,gold=45+level*15,xp=45+level*15,shards=5 if kind=="Camp" else 3)
    reward=dict(food=0,wood=0,stone=0,gold=0,xp=0,shards=0)
    amount=army*(6+level*3)
    reward[kind.lower()]=max(1,amount//3) if kind=="Gold" else amount
    return reward
