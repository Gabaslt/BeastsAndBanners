"""Beasts & Banners authoritative realm alpha. Standard library only.
Development: python3 realm_api.py --db realm.sqlite --port 8765
Private production testing requires a trusted TLS reverse proxy, backups and an ops review.
The native client never uploads offline save data or decides battle results.
"""
import argparse, contextlib, hashlib, hmac, json, math, re, secrets, sqlite3, ssl, threading, time
from collections import defaultdict, deque
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from realm_geography import spawn, distance_sq, in_range, travel_seconds, fort_positions, garrison, route, WORLD_RADIUS, WORLD_MAX_CITIES, FORT_PROTECTION
from realm_rally import RALLY_MUSTER, RALLY_MIN_MEMBERS, RALLY_MAX_MEMBERS, RALLY_LIMIT, proportional, aggregate, divide_losses
from realm_progression import BUILDINGS, TECHS, SITE, QUESTS, counter, progression_defaults, migrate, hero_stats, modifiers, quest_progress, pve_enemy, pve_rewards

CLASSES = ("Infantry", "Cavalry", "Archers", "Siege")
ATTACK = (1.0, 1.20, 1.10, 1.38)
DEFENSE = (1.20, .95, .88, .74)
COUNTER = ((1,1.27,.82,1.12),(.82,1,1.27,1.14),(1.27,.82,1,.91),(1.09,.83,1.11,1))
RESOURCE_CAP, UNIT_CAP = 1_000_000_000, 1_000_000
MAX_BODY = 8192

class RealmError(Exception):
    def __init__(self, message, status=400):
        super().__init__(message); self.status = status

def require(condition, message, status=400):
    if not condition: raise RealmError(message,status)

def intarg(obj,key,lo,hi):
    value=obj.get(key)
    require(type(value) is int and lo<=value<=hi, "Invalid "+key)
    return value

def textarg(obj,key,lo,hi,pattern=None):
    value=obj.get(key)
    require(isinstance(value,str) and lo<=len(value)<=hi and (pattern is None or re.fullmatch(pattern,value)), "Invalid "+key)
    return value

def digest(value):
    return hashlib.sha256(value.encode()).hexdigest()

def password_hash(password,salt):
    return hashlib.scrypt(password.encode(), salt=salt, n=16384,r=8,p=1,dklen=32)

def damage(attacker,defender,modifier):
    if not sum(attacker) or not sum(defender): return [0]*4
    lost=[]
    for d in range(4):
        raw=sum(attacker[a]*ATTACK[a]*COUNTER[a][d] for a in range(4))
        raw*=modifier*.074*defender[d]/sum(defender)/DEFENSE[d]
        lost.append(min(defender[d],max(0,math.floor(raw+.5))))
    if not sum(lost): lost[max(range(4),key=lambda i:defender[i])]=1
    return lost

def battle(attacker,defender,attack_hall,defense_hall,attack_hero=(1,1),defense_hero=(1,1),pve_stage=0):
    p,e=list(attacker),list(defender)
    rounds=[]
    for n in range(1,11):
        if not sum(p) or not sum(e): break
        if pve_stage:
            pl=damage(e,p,(1+pve_stage*.012)/attack_hero[1])
            el=damage(p,e,attack_hero[0])
        else:
            pl=damage(e,p,(1+.04*defense_hall)*defense_hero[0]/((1+.02*attack_hall)*attack_hero[1]))
            el=damage(p,e,(1+.04*attack_hall)*attack_hero[0]/((1+.04*defense_hall)*defense_hero[1]))
        p=[x-y for x,y in zip(p,pl)]; e=[x-y for x,y in zip(e,el)]
        rounds.append(dict(round=n,playerRemaining=sum(p),enemyRemaining=sum(e),playerLosses=sum(pl),enemyLosses=sum(el),playerComposition=p.copy(),enemyComposition=e.copy()))
    victory=bool(sum(p) and (not sum(e) or sum(p)*sum(defender)>sum(e)*sum(attacker)))
    return p,e,victory,rounds

def new_state(now):
    return dict(**progression_defaults(now),hall=1,food=1200,wood=1200,stone=700,gold=350,troops=[15,7,8,0],wounded=[0]*4,
                produced=now,buildAt=0,trainAt=0,trainType=0,trainCount=0,healAt=0,healCount=0,
                shieldUntil=now+1800,raidCooldown=0,march=None,wins=0,losses=0,points=0,
                lastDaily=-1,helpedBuildAt=0,helpedBy=[])

def add_resource(state,key,amount):
    state[key]=max(0,min(RESOURCE_CAP,state[key]+amount))

def produce(state,now):
    if now<state["produced"]: return
    if state["staminaAt"]>now:state["staminaAt"]=now
    regen=(now-state["staminaAt"])//60
    if regen>0:
        state["stamina"]=min(100,state["stamina"]+regen);state["staminaAt"]+=regen*60
    state["produced"]=max(state["produced"],now-43200)
    steps=(now-state["produced"])//5
    if steps:
        levels=state["levels"];bonus=100+state["techs"][0]*8
        for key,rate,level in (("food",8,levels[2]),("wood",7,levels[3])):
            remainder=key+"Remainder"
            amount,state[remainder]=divmod(steps*rate*level*bonus+state[remainder],100)
            add_resource(state,key,amount)
        add_resource(state,"stone",steps*5*levels[4])
        add_resource(state,"gold",steps*levels[0])
        state["produced"]+=steps*5

def spend(state, **cost):
    require(all(state[key]>=value for key,value in cost.items()),"Not enough resources.")
    for key,value in cost.items(): add_resource(state,key,-value)

def next_event(s):
    times=[s[k] for k in ("buildAt","trainAt","healAt","researchAt") if s[k]>0]
    if s["march"]:times.append(s["march"]["due"])
    return min(times,default=2**62)

def heal_losses(s,losses):
    for i,loss in enumerate(losses): s["wounded"][i]=min(UNIT_CAP,s["wounded"][i]+loss//2)

class Realm:
    def __init__(self,path,clock=time.time):
        self.path=path; self.clock=clock
        with self.connect() as db:
            db.executescript("""
            PRAGMA journal_mode=WAL;
            CREATE TABLE IF NOT EXISTS players(id INTEGER PRIMARY KEY, name TEXT COLLATE NOCASE UNIQUE NOT NULL,
              salt BLOB NOT NULL, password BLOB NOT NULL, state TEXT NOT NULL, alliance INTEGER REFERENCES alliances(id));
            CREATE TABLE IF NOT EXISTS sessions(token TEXT PRIMARY KEY, player INTEGER NOT NULL REFERENCES players(id), expires INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS alliances(id INTEGER PRIMARY KEY, name TEXT COLLATE NOCASE UNIQUE NOT NULL, owner INTEGER NOT NULL REFERENCES players(id));
            CREATE TABLE IF NOT EXISTS chat(id INTEGER PRIMARY KEY, alliance INTEGER NOT NULL REFERENCES alliances(id), player INTEGER NOT NULL REFERENCES players(id), text TEXT NOT NULL, at INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS reports(id INTEGER PRIMARY KEY, attacker INTEGER NOT NULL REFERENCES players(id), defender INTEGER NOT NULL REFERENCES players(id), data TEXT NOT NULL, at INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS requests(player INTEGER NOT NULL REFERENCES players(id), nonce TEXT NOT NULL, fingerprint TEXT NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(player,nonce));
            CREATE INDEX IF NOT EXISTS requests_by_time ON requests(player,at);
            CREATE TABLE IF NOT EXISTS forts(id TEXT PRIMARY KEY,x INTEGER NOT NULL,z INTEGER NOT NULL,level INTEGER NOT NULL,
              alliance INTEGER REFERENCES alliances(id) ON DELETE SET NULL,captured INTEGER NOT NULL DEFAULT 0,protected_until INTEGER NOT NULL DEFAULT 0,UNIQUE(x,z));
            CREATE INDEX IF NOT EXISTS forts_by_position ON forts(x,z);
            CREATE INDEX IF NOT EXISTS forts_by_owner ON forts(alliance);
            CREATE TABLE IF NOT EXISTS rallies(id INTEGER PRIMARY KEY AUTOINCREMENT, alliance INTEGER NOT NULL REFERENCES alliances(id),
              leader INTEGER NOT NULL REFERENCES players(id), fort TEXT NOT NULL REFERENCES forts(id), phase TEXT NOT NULL, due INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS rallies_by_alliance ON rallies(alliance);
            CREATE UNIQUE INDEX IF NOT EXISTS rally_alliance_target ON rallies(alliance,fort);
            """)
    @contextlib.contextmanager
    def connect(self):
        db=sqlite3.connect(self.path,timeout=10)
        db.row_factory=sqlite3.Row;db.execute("PRAGMA foreign_keys=ON")
        try:yield db
        finally:db.close()
    @contextlib.contextmanager
    def transaction(self):
        with self.connect() as db:
            db.execute("BEGIN IMMEDIATE")
            try:yield db;db.commit()
            except BaseException:db.rollback();raise
    def authenticate(self,mode,obj,now):
        name=textarg(obj,"name",3,20,r"[A-Za-z0-9_]+")
        password=textarg(obj,"password",10,128)
        with self.transaction() as db:
            if mode=="register":
                require(db.execute("SELECT 1 FROM players WHERE name=?",(name,)).fetchone() is None,"Name unavailable.",409)
                salt=secrets.token_bytes(16)
                player=db.execute("INSERT INTO players(name,salt,password,state) VALUES(?,?,?,?)",(name,salt,password_hash(password,salt),json.dumps(new_state(now)))).lastrowid
            else:
                row=db.execute("SELECT id,salt,password FROM players WHERE name=?",(name,)).fetchone()
                hashed=password_hash(password,row["salt"] if row else b"\0"*16)
                require(row is not None and hmac.compare_digest(hashed,row["password"]),"Invalid credentials.",401)
                player=row["id"]
            token=secrets.token_urlsafe(32)
            db.execute("DELETE FROM sessions WHERE expires<=?",(now,))
            # One active session per account.
            db.execute("DELETE FROM sessions WHERE player=?",(player,))
            db.execute("INSERT INTO sessions VALUES(?,?,?)",(digest(token),player,now+86400))
            return dict(ok=True,token=token,message="Connected.")
    def authorize(self,db,token,now):
        require(isinstance(token,str) and 32<=len(token)<=128,"Sign in required.",401)
        row=db.execute("SELECT player FROM sessions WHERE token=? AND expires>?",(digest(token),now)).fetchone()
        require(row is not None,"Session expired. Sign in again.",401)
        return row["player"]
    def advance(self,db,now):
        # Small alpha realm: process globally ordered events transactionally, including
        # defender training/upgrades before attack if completion time is earlier.
        rows=db.execute("SELECT id,name,state,alliance FROM players").fetchall()
        states={r["id"]:migrate(json.loads(r["state"]),now) for r in rows}
        for i,s in states.items():
            s["realmX"],s["realmZ"]=spawn(i)
            s.setdefault("fortCaptures",0);s.setdefault("lastTerritoryDaily",-1);s.setdefault("lastWorldReport",None);s.setdefault("worldReportSerial",0)
            s.setdefault("rallyWins",0);s.setdefault("lastRallyReport",None);s.setdefault("rallyReportSerial",0);s.setdefault("rallyNotice","")
        # Migrate active v1/v2 raids without changing their recorded travel duration.
        for i,s in states.items():
            m=s.get("march")
            if m and m["kind"]=="raid" and "fromX" not in m and m["target"] in states:
                d=states[m["target"]];m.update(route(s["realmX"],s["realmZ"],d["realmX"],d["realmZ"]))
        people={r["id"]:r for r in rows}
        originals={r["id"]:r["state"] for r in rows}
        # Cap an entire offline gap once, not separately for each old due event.
        for s in states.values():s["produced"]=max(s["produced"],now-43200)
        while states:
            due,who=min((next_event(s),i) for i,s in states.items())
            if due>now:break
            s=states[who];produce(s,due)
            if s["buildAt"]==due:
                i=BUILDINGS.index(s["buildTarget"]);s["levels"][i]=min(25,s["levels"][i]+1);s["hall"]=s["levels"][0]
                s["buildAt"]=0;s["buildTarget"]="";s["helpedBy"]=[]
            if s["researchAt"]==due:
                i=TECHS.index(s["researchTarget"]);s["techs"][i]=min(50,s["techs"][i]+1);s["researchAt"]=0;s["researchTarget"]=""
            if s["trainAt"]==due:
                i=s["trainType"];n=s["trainCount"];s["troops"][i]=min(UNIT_CAP,s["troops"][i]+n)
                s["trainedUnits"]=counter(s["trainedUnits"]+n)
                if i==3:s["trainedSiege"]=counter(s["trainedSiege"]+n)
                s["trainAt"]=0;s["trainCount"]=0
            if s["healAt"]==due:
                n=s["healCount"]
                for i,w in enumerate(s["wounded"]):
                    amount=min(n,w,UNIT_CAP-s["troops"][i]);s["wounded"][i]-=amount;s["troops"][i]+=amount;n-=amount
                s["healedUnits"]=counter(s["healedUnits"]+s["healCount"]-n);s["healAt"]=0;s["healCount"]=0
            m=s["march"]
            if m and m["due"]==due:
                if m["kind"]=="rally" and m["phase"] in ("assembling","outbound"):
                    self.advance_rally(db,states,people,m["rallyId"],due)
                    continue
                if m["phase"]=="outbound":
                    if m["kind"]=="pve":
                        site=SITE[m["siteId"]];kind=site[2];stage=site[3]
                        if kind in ("Hunt","Camp"):
                            start=m["troops"].copy();enemy=pve_enemy(site)
                            p,e,win,rounds=battle(start,enemy,m["hall"],stage,modifiers(m),pve_stage=stage)
                            pl=[x-y for x,y in zip(start,p)];el=[x-y for x,y in zip(enemy,e)]
                            m["troops"]=p;m["wounded"]=[x*3//4 for x in pl]
                            s["pveReportSerial"]=counter(s["pveReportSerial"]+1)
                            m["report"]=dict(id=s["pveReportSerial"],stage=stage,siteName=site[1],attacker=people[who]["name"],defender=site[1],
                                victory=win,playerStart=sum(start),enemyStart=sum(enemy),playerLost=sum(pl),enemyLost=sum(el),
                                playerComposition=start,enemyComposition=enemy,playerLossComposition=pl,at=due,rounds=rounds)
                            m["rewards"]=pve_rewards(site,win,sum(p))
                        else:
                            m["rewards"]=pve_rewards(site,True,sum(m["troops"]))
                    elif m["kind"]=="fort":
                        fort=db.execute("SELECT * FROM forts WHERE id=?",(m["targetFort"],)).fetchone()
                        ally=people[who]["alliance"]
                        if fort is not None and ally is not None and ally==m["allianceId"] and fort["alliance"]!=ally and fort["protected_until"]<=due:
                            level=fort["level"];start=m["troops"].copy();enemy=garrison(level,fort["alliance"] is not None)
                            p,e,win,rounds=battle(start,enemy,m["hall"],level,modifiers(m),pve_stage=level)
                            pl=[x-y for x,y in zip(start,p)];el=[x-y for x,y in zip(enemy,e)]
                            m["troops"]=p;m["wounded"]=[x*3//4 for x in pl]
                            s["worldReportSerial"]=counter(s["worldReportSerial"]+1)
                            report=dict(id=s["worldReportSerial"],stage=level,siteName=f"Ridgewatch {fort['x']},{fort['z']}",attacker=people[who]["name"],
                                defender="Territory garrison",victory=win,playerStart=sum(start),enemyStart=sum(enemy),playerLost=sum(pl),enemyLost=sum(el),
                                playerComposition=start,enemyComposition=enemy,playerLossComposition=pl,at=due,rounds=rounds)
                            m["report"]=report
                            m["rewards"]=dict(food=150*level if win else 0,wood=120*level if win else 0,stone=90*level if win else 0,gold=75*level if win else 0,
                                xp=60*level if win else 10,shards=4 if win else 0)
                            if win:
                                db.execute("UPDATE forts SET alliance=?,captured=?,protected_until=? WHERE id=?",(ally,due,due+FORT_PROTECTION,fort["id"]))
                                s["fortCaptures"]=counter(s["fortCaptures"]+1);s["points"]=counter(s["points"]+12*level)
                    else:
                        target=m["target"];d=states[target];produce(d,due)
                        # Recheck alliance and protection at arrival, not only at departure.
                        same=people[who]["alliance"] is not None and people[who]["alliance"]==people[target]["alliance"]
                        if not same and d["shieldUntil"]<=due:
                            start=m["troops"].copy();enemy=d["troops"].copy()
                            p,e,win,rounds=battle(start,enemy,m["hall"],d["hall"],modifiers(m),modifiers(hero_stats(d)))
                            pl=[x-y for x,y in zip(start,p)];el=[x-y for x,y in zip(enemy,e)]
                            m["troops"]=p;m["wounded"]=[x//2 for x in pl]
                            d["troops"]=e;heal_losses(d,el)
                            s["wins" if win else "losses"]+=1;d["losses" if win else "wins"]+=1
                            s["points"]=counter(s["points"]+(8 if win else 0));d["points"]=counter(d["points"]+(5 if not win else 0))
                            loot=0
                            if win:
                                loot=min(sum(p)*8,max(0,d["food"]-500),d["food"]//10);add_resource(d,"food",-loot);m["loot"]=loot
                            d["shieldUntil"]=due+120
                            result=dict(attacker=people[who]["name"],defender=people[target]["name"],victory=win,playerStart=sum(start),enemyStart=sum(enemy),
                                        playerLost=sum(pl),enemyLost=sum(el),playerComposition=start,enemyComposition=enemy,playerLossComposition=pl,food=loot,at=due,rounds=rounds)
                            db.execute("INSERT INTO reports(attacker,defender,data,at) VALUES(?,?,?,?)",(who,target,json.dumps(result),due))
                    m["phase"]="returning";m["returnStart"]=due;m["returnFraction"]=1.0;m["due"]=due+m["travel"]
                else:
                    for i in range(4):
                        s["troops"][i]=min(UNIT_CAP,s["troops"][i]+m["troops"][i]);s["wounded"][i]=min(UNIT_CAP,s["wounded"][i]+m["wounded"][i])
                    if m["kind"]=="pve" and not m["recalled"]:
                        rewards=m.get("rewards");site=SITE[m["siteId"]]
                        if rewards is not None:
                            for key in ("food","wood","stone","gold"):add_resource(s,key,rewards[key])
                            s["wolfXp"]=counter(s["wolfXp"]+rewards["xp"]);s["wolfShards"]=counter(s["wolfShards"]+rewards["shards"])
                            if m.get("report"):
                                s["lastPveReport"]=m["report"]
                                if m["report"]["victory"]:
                                    s["battlesWon"]=counter(s["battlesWon"]+1)
                                    if site[2]=="Hunt":s["huntsWon"]=counter(s["huntsWon"]+1)
                                    if site[2]=="Camp" and site[3]==s["campaignProgress"]+1:s["campaignProgress"]=site[3]
                            elif site[2] not in ("Hunt","Camp"):
                                s["gatheredResources"]=counter(s["gatheredResources"]+sum(rewards[k] for k in ("food","wood","stone","gold")))
                    elif m["kind"]=="fort" and not m["recalled"]:
                        rewards=m.get("rewards")
                        if rewards and m.get("report"):
                            for key in ("food","wood","stone","gold"):add_resource(s,key,rewards[key])
                            s["wolfXp"]=counter(s["wolfXp"]+rewards["xp"]);s["wolfShards"]=counter(s["wolfShards"]+rewards["shards"])
                            s["lastWorldReport"]=m["report"]
                    elif m["kind"]=="rally" and not m["recalled"]:
                        rewards=m.get("rewards")
                        if rewards and m.get("report"):
                            for key in ("food","wood","stone","gold"):add_resource(s,key,rewards[key])
                            s["wolfXp"]=counter(s["wolfXp"]+rewards["xp"]);s["wolfShards"]=counter(s["wolfShards"]+rewards["shards"])
                            s["points"]=counter(s["points"]+rewards["points"])
                            s["lastRallyReport"]=m["report"]
                            if m["report"]["victory"]:s["rallyWins"]=counter(s["rallyWins"]+1)
                            s["rallyNotice"]="Rally victory." if m["report"]["victory"] else "Rally defeated."
                    elif m["kind"]=="raid":
                        add_resource(s,"food",m["loot"])
                    s["march"]=None
        for who,s in states.items():
            produce(s,now)
            value=json.dumps(s,separators=(",",":"))
            if value!=originals[who]:db.execute("UPDATE players SET state=? WHERE id=?",(value,who))
        return states
    def action(self,db,who,states,obj,now):
        s=states[who];a=textarg(obj,"action",1,32)
        row=db.execute("SELECT * FROM players WHERE id=?",(who,)).fetchone();alliance=row["alliance"]
        if a=="upgrade":
            name=obj.get("name");name="Town Hall" if name is None or name=="" else name;require(isinstance(name,str) and name in BUILDINGS,"Unknown building.")
            i=BUILDINGS.index(name);level=s["levels"][i]
            require(not s["buildAt"] and level<25,"Construction unavailable.")
            require(i==0 or level<s["hall"],"Upgrade Town Hall first.")
            spend(s,wood=150*level*level,stone=100*level*level)
            s["buildAt"]=now+max(8,math.ceil(level*25/(1+s["techs"][1]*.1)));s["buildTarget"]=name;s["helpedBy"]=[]
        elif a=="train":
            i=intarg(obj,"unit",0,3);n=intarg(obj,"count",1,10+10*s["levels"][1])
            require(i!=3 or (s["levels"][1]>=3 and s["levels"][5]>=2),"Siege requires Barracks 3 and Forge 2.")
            require(not s["trainAt"],"Training queue is busy.")
            march=s["march"]
            deployed=(march["troops"][i]+march["wounded"][i]) if march else 0
            require(s["troops"][i]+s["wounded"][i]+deployed+n<=UNIT_CAP,"Troop capacity reached.")
            spend(s,food=n*(5,7,5,10)[i],wood=n*(1,1,4,8)[i],gold=n*(2,2,2,4)[i])
            s["trainAt"]=now+max(5,n*3//s["levels"][1]);s["trainType"]=i;s["trainCount"]=n
        elif a=="heal":
            require(not s["healAt"] and sum(s["wounded"])>0,"Healing unavailable.")
            n=min(sum(s["wounded"]),s["levels"][7]*10);spend(s,food=n*3);s["healAt"]=now+n*2;s["healCount"]=n
        elif a=="daily":
            require(s["lastDaily"]!=now//86400,"Daily chest already claimed.")
            for k,v in zip(("food","wood","stone","gold"),(250,250,140,75)):add_resource(s,k,v)
            s["lastDaily"]=now//86400;s["dayReward"]=counter(s["dayReward"]+1)
            s["wolfShards"]=counter(s["wolfShards"]+4);s["stamina"]=min(100,s["stamina"]+15)
        elif a=="research":
            name=textarg(obj,"name",1,32);require(name in TECHS,"Unknown technology.")
            i=TECHS.index(name);n=s["techs"][i]
            require(not s["researchAt"] and n<min(50,s["levels"][6]*2),"Research unavailable; upgrade Academy.")
            spend(s,wood=100*(n+1),gold=60*(n+1));s["researchAt"]=now+20*(n+1);s["researchTarget"]=name
        elif a=="evolve":
            cost=1+s["wolfStars"]
            require(s["wolfStars"]<5 and s["wolfShards"]>=cost,"Evolution unavailable.")
            require(s["wolfStars"]==0 or s["wolfElement"]>=0,"Choose an element before evolving further.")
            s["wolfShards"]-=cost;s["wolfParts"]+=1
            if s["wolfParts"]==5:s["wolfStars"]+=1;s["wolfParts"]=0
        elif a=="element":
            element=intarg(obj,"element",0,3)
            require(s["wolfStars"]>=1 and s["wolfElement"]<0,"Element unavailable or already chosen.")
            s["wolfElement"]=element
        elif a=="hero_level":
            require(s["wolfLevel"]<60 and s["wolfXp"]>=35*s["wolfLevel"],"Not enough hero XP or maximum level.")
            s["wolfXp"]-=35*s["wolfLevel"];s["wolfLevel"]+=1
        elif a=="quest":
            quest=textarg(obj,"name",1,32);require(quest in QUESTS,"Unknown quest.")
            key,goal,reward=QUESTS[quest]
            require(quest not in s["claimedQuests"] and quest_progress(s,key)>=goal,"Quest unavailable or already claimed.")
            s["claimedQuests"].append(quest)
            for k,v in zip(("food","wood","stone","gold"),reward[:4]):add_resource(s,k,v)
            s["wolfShards"]=counter(s["wolfShards"]+reward[4])
        elif a=="expedition":
            siteid=textarg(obj,"name",1,32);require(siteid in SITE,"Unknown destination.")
            site=SITE[siteid];_,_,kind,level,hall,camp,stamina,travel,_=site
            require(s["march"] is None,"An expedition is already underway.")
            require(s["hall"]>=hall and s["campaignProgress"]>=camp,"Destination not unlocked.")
            require(kind!="Camp" or s["campaignProgress"]<level,"Camp already secured.")
            require(s["stamina"]>=stamina,"Not enough stamina.")
            plan=obj.get("troops")
            require(isinstance(plan,list) and len(plan)==4 and all(type(n) is int and 0<=n<=s["troops"][i] for i,n in enumerate(plan)),"Invalid troop allocation.")
            require(0<sum(plan)<=20+s["hall"]*30,"Expedition capacity exceeded.")
            s["stamina"]-=stamina;s["troops"]=[x-y for x,y in zip(s["troops"],plan)]
            s["march"]=dict(kind="pve",siteId=siteid,phase="outbound",target=0,troops=plan,departure=now,arrival=now+travel,due=now+travel,travel=travel,hall=s["hall"],wounded=[0]*4,loot=0,
                returnStart=0,returnFraction=1.0,recalled=False,rewards=None,report=None,**hero_stats(s))
        elif a=="create_alliance":
            require(alliance is None,"Leave your alliance first.")
            name=textarg(obj,"name",3,20,r"[A-Za-z0-9 _-]+").strip();require(len(name)>=3,"Invalid alliance name.")
            require(db.execute("SELECT 1 FROM alliances WHERE name=?",(name,)).fetchone() is None,"Alliance name unavailable.",409)
            spend(s,gold=100)
            gid=db.execute("INSERT INTO alliances(name,owner) VALUES(?,?)",(name,who)).lastrowid
            db.execute("UPDATE players SET alliance=? WHERE id=?",(gid,who))
        elif a=="join_alliance":
            require(alliance is None,"Leave your alliance first.")
            gid=intarg(obj,"target",1,2**31-1)
            require(db.execute("SELECT 1 FROM alliances WHERE id=?",(gid,)).fetchone() is not None,"Alliance not found.")
            require(db.execute("SELECT COUNT(*) FROM players WHERE alliance=?",(gid,)).fetchone()[0]<20,"Alliance is full.")
            db.execute("UPDATE players SET alliance=? WHERE id=?",(gid,who))
        elif a=="leave_alliance":
            require(alliance is not None,"Not in an alliance.")
            require(not s["march"] or s["march"]["kind"]!="rally","Wait for your rally troops to return.")
            group=db.execute("SELECT owner FROM alliances WHERE id=?",(alliance,)).fetchone()
            db.execute("UPDATE players SET alliance=NULL WHERE id=?",(who,))
            if group["owner"]==who:
                other=db.execute("SELECT id FROM players WHERE alliance=? ORDER BY id LIMIT 1",(alliance,)).fetchone()
                if other:db.execute("UPDATE alliances SET owner=? WHERE id=?",(other["id"],alliance))
                else:
                    db.execute("DELETE FROM chat WHERE alliance=?",(alliance,))
                    db.execute("UPDATE forts SET alliance=NULL,captured=0,protected_until=0 WHERE alliance=?",(alliance,))
                    db.execute("DELETE FROM alliances WHERE id=?",(alliance,))
        elif a=="help":
            require(alliance is not None,"Join an alliance first.")
            target=intarg(obj,"target",1,2**31-1)
            require(target!=who and target in states,"Invalid member.")
            require(db.execute("SELECT alliance FROM players WHERE id=?",(target,)).fetchone()[0]==alliance,"Not an alliance member.")
            d=states[target];require(d["buildAt"]>now+1 and who not in d["helpedBy"] and len(d["helpedBy"])<5,"No construction help available.")
            d["helpedBy"].append(who);d["buildAt"]=max(now+1,d["buildAt"]-5)
            db.execute("UPDATE players SET state=? WHERE id=?",(json.dumps(d),target))
        elif a=="chat":
            require(alliance is not None,"Join an alliance first.")
            msg=textarg(obj,"text",1,240).strip()
            require(msg and all(c.isprintable() for c in msg),"Invalid message.")
            require(db.execute("SELECT COUNT(*) FROM chat WHERE player=? AND at>?",(who,now-10)).fetchone()[0]<3,"Chat rate limit.")
            db.execute("INSERT INTO chat(alliance,player,text,at) VALUES(?,?,?,?)",(alliance,who,msg,now))
            db.execute("DELETE FROM chat WHERE alliance=? AND id NOT IN (SELECT id FROM chat WHERE alliance=? ORDER BY id DESC LIMIT 100)",(alliance,alliance))
        elif a=="raid":
            target=intarg(obj,"target",1,2**31-1)
            require(target!=who and target in states,"Invalid target.")
            d=states[target];other=db.execute("SELECT alliance FROM players WHERE id=?",(target,)).fetchone()[0]
            require(alliance is None or other!=alliance,"Cannot attack alliance members.")
            require(s["hall"]>=2 and d["hall"]>=2 and abs(s["hall"]-d["hall"])<=2,"Target outside your Hall bracket.")
            require(in_range(s["realmX"],s["realmZ"],d["realmX"],d["realmZ"]),"Target outside geographic march range.")
            require(d["shieldUntil"]<=now,"Target is protected.")
            require(s["march"] is None and s["raidCooldown"]<=now,"Expedition unavailable.")
            plan=obj.get("troops")
            require(isinstance(plan,list) and len(plan)==4 and all(type(n) is int and 0<=n<=s["troops"][i] for i,n in enumerate(plan)),"Invalid troop allocation.")
            require(0<sum(plan)<=40*s["hall"],"Expedition capacity exceeded.")
            s["troops"]=[x-y for x,y in zip(s["troops"],plan)]
            travel=travel_seconds(s["realmX"],s["realmZ"],d["realmX"],d["realmZ"])
            s["shieldUntil"]=0;s["raidCooldown"]=now+120
            s["march"]=dict(kind="raid",phase="outbound",target=target,troops=plan,departure=now,arrival=now+travel,due=now+travel,travel=travel,hall=s["hall"],wounded=[0]*4,loot=0,
                returnStart=0,returnFraction=1.0,recalled=False,**hero_stats(s),**route(s["realmX"],s["realmZ"],d["realmX"],d["realmZ"]))
        elif a in ("rally_create","rally_join","rally_withdraw"):
            self.rally_action(db,who,states,obj,now,alliance,a)
        elif a=="capture":
            require(alliance is not None and s["hall"]>=2,"Join an alliance and upgrade Hall 2 first.")
            require(s["march"] is None and s["raidCooldown"]<=now,"Expedition unavailable.")
            name=textarg(obj,"name",3,64)
            self.ensure_forts(db,s["realmX"],s["realmZ"])
            fort=db.execute("SELECT * FROM forts WHERE id=?",(name,)).fetchone()
            require(fort is not None and in_range(s["realmX"],s["realmZ"],fort["x"],fort["z"]),"Outpost outside geographic march range.")
            require(fort["alliance"]!=alliance and fort["protected_until"]<=now,"Outpost already allied or protected.")
            require(s["hall"]>=fort["level"]+1,"Upgrade Town Hall for this outpost.")
            plan=obj.get("troops")
            require(isinstance(plan,list) and len(plan)==4 and all(type(n) is int and 0<=n<=s["troops"][i] for i,n in enumerate(plan)),"Invalid troop allocation.")
            require(0<sum(plan)<=40*s["hall"],"Expedition capacity exceeded.")
            travel=travel_seconds(s["realmX"],s["realmZ"],fort["x"],fort["z"])
            s["troops"]=[x-y for x,y in zip(s["troops"],plan)];s["shieldUntil"]=0;s["raidCooldown"]=now+120
            s["march"]=dict(kind="fort",targetFort=name,allianceId=alliance,target=0,phase="outbound",troops=plan,departure=now,arrival=now+travel,due=now+travel,travel=travel,hall=s["hall"],wounded=[0]*4,loot=0,
                returnStart=0,returnFraction=1.0,recalled=False,rewards=None,report=None,**hero_stats(s),**route(s["realmX"],s["realmZ"],fort["x"],fort["z"]))
        elif a=="territory_daily":
            require(alliance is not None and s["lastTerritoryDaily"]!=now//86400,"Territory supply unavailable.")
            strength=db.execute("SELECT COALESCE(SUM(level),0) FROM forts WHERE alliance=?",(alliance,)).fetchone()[0]
            require(strength>0,"Your alliance has no territory.")
            strength=min(10,strength)
            for k,v in zip(("food","wood","stone","gold"),(120,100,70,35)):add_resource(s,k,v*strength)
            s["lastTerritoryDaily"]=now//86400
        elif a=="recall":
            m=s["march"];require(m is not None and m["kind"]!="rally" and m["phase"]=="outbound","No recallable outbound expedition.")
            travelled=max(0,min(m["travel"],now-m["departure"]))
            m["due"]=now+max(1,travelled);m["phase"]="returning";m["recalled"]=True
            m["returnStart"]=now;m["returnFraction"]=travelled/m["travel"]
        else:raise RealmError("Unknown action.")
        db.execute("UPDATE players SET state=? WHERE id=?",(json.dumps(s),who))
    @staticmethod
    def rally_members(states,rid):
        return [(who,s,s["march"]) for who,s in sorted(states.items()) if s["march"] and
                s["march"]["kind"]=="rally" and s["march"].get("rallyId")==rid and s["march"]["phase"] in ("assembling","outbound")]

    @staticmethod
    def rally_plan(obj,s):
        plan=obj.get("troops")
        require(isinstance(plan,list) and len(plan)==4 and all(type(n) is int and 0<=n<=s["troops"][i] for i,n in enumerate(plan)),"Invalid troop allocation.")
        require(0<sum(plan)<=40*s["hall"],"Rally contribution exceeds capacity.")
        return plan

    @staticmethod
    def rally_target_valid(fort,alliance,now):
        return fort is not None and fort["alliance"]!=alliance and fort["protected_until"]<=now

    def rally_action(self,db,who,states,obj,now,alliance,action):
        s=states[who]
        if action=="rally_withdraw":
            m=s["march"]
            require(m is not None and m["kind"]=="rally" and m["phase"]=="assembling","Only a gathering rally can be withdrawn.")
            row=db.execute("SELECT * FROM rallies WHERE id=?",(m["rallyId"],)).fetchone()
            require(row is not None and row["phase"]=="assembling","Rally has departed.")
            if row["leader"]==who:
                for _,member,march in self.rally_members(states,row["id"]):
                    self.cancel_muster(member,march,now,"Leader canceled the rally.")
                db.execute("DELETE FROM rallies WHERE id=?",(row["id"],))
            else:
                self.cancel_muster(s,m,now,"Rally contribution withdrawn.")
            # Unlike regular actions, a command can change several participants' states.
            for i,state in states.items():
                if state["march"] and state["march"].get("rallyId")==row["id"]:
                    db.execute("UPDATE players SET state=? WHERE id=?",(json.dumps(state),i))
            return
        require(alliance is not None and s["hall"]>=2,"Join an alliance and upgrade Hall 2.")
        require(s["march"] is None and s["raidCooldown"]<=now,"Expedition unavailable.")
        plan=self.rally_plan(obj,s)
        if action=="rally_create":
            require(db.execute("SELECT COUNT(*) FROM rallies WHERE alliance=?",(alliance,)).fetchone()[0]<RALLY_LIMIT,"Alliance rally limit reached.")
            name=textarg(obj,"name",3,64);self.ensure_forts(db,s["realmX"],s["realmZ"])
            fort=db.execute("SELECT * FROM forts WHERE id=?",(name,)).fetchone()
            require(self.rally_target_valid(fort,alliance,now),"Outpost already allied or protected.")
            require(in_range(s["realmX"],s["realmZ"],fort["x"],fort["z"]) and s["hall"]>=fort["level"]+1,"Outpost beyond range or Hall requirement.")
            require(db.execute("SELECT 1 FROM rallies WHERE alliance=? AND fort=?",(alliance,name)).fetchone() is None,"Alliance already rallying this target.")
            rid=db.execute("INSERT INTO rallies(alliance,leader,fort,phase,due) VALUES(?,?,?,'assembling',?)",(alliance,who,name,now+RALLY_MUSTER)).lastrowid
            row=db.execute("SELECT * FROM rallies WHERE id=?",(rid,)).fetchone()
        else:
            rid=intarg(obj,"target",1,2**31-1)
            row=db.execute("SELECT * FROM rallies WHERE id=? AND alliance=?",(rid,alliance)).fetchone()
            require(row is not None and row["phase"]=="assembling","Rally not open to your alliance.")
            require(len(self.rally_members(states,rid))<RALLY_MAX_MEMBERS,"Rally full.")
            fort=db.execute("SELECT * FROM forts WHERE id=?",(row["fort"],)).fetchone()
            require(self.rally_target_valid(fort,alliance,now),"Outpost already allied or protected.")
            require(in_range(s["realmX"],s["realmZ"],fort["x"],fort["z"]) and s["hall"]>=fort["level"]+1,"Outpost beyond range or Hall requirement.")
        leader=states[row["leader"]]
        require(in_range(s["realmX"],s["realmZ"],leader["realmX"],leader["realmZ"]),"Rally beacon outside range.")
        travel=1 if row["leader"]==who else travel_seconds(s["realmX"],s["realmZ"],leader["realmX"],leader["realmZ"])
        require(now+travel<=row["due"],"Not enough time to reach the rally beacon.")
        s["troops"]=[x-y for x,y in zip(s["troops"],plan)];s["shieldUntil"]=0
        s["rallyNotice"]="Forming rally."
        s["march"]=dict(kind="rally",rallyId=rid,allianceId=alliance,targetFort=fort["id"],target=0,phase="assembling",
            troops=plan,wounded=[0]*4,departure=now,arrival=now+travel,due=row["due"],travel=travel,hall=s["hall"],
            returnStart=0,returnFraction=1.0,recalled=False,report=None,rewards=None,loot=0,
            **hero_stats(s),**route(s["realmX"],s["realmZ"],leader["realmX"],leader["realmZ"]))

    @staticmethod
    def cancel_muster(s,m,now,notice):
        travelled=max(0,min(m["travel"],now-m["departure"]))
        m.update(phase="returning",due=now+max(1,travelled),returnStart=now,returnFraction=travelled/m["travel"],recalled=True)
        s["rallyNotice"]=notice
        s["raidCooldown"]=max(s["raidCooldown"],now+20)

    @staticmethod
    def rally_return(s,m,fort,now):
        travel=travel_seconds(s["realmX"],s["realmZ"],fort["x"],fort["z"])
        m.update(phase="returning",arrival=now,due=now+travel,returnStart=now,returnFraction=1.0,travel=travel,
                 **route(s["realmX"],s["realmZ"],fort["x"],fort["z"]))

    def advance_rally(self,db,states,people,rid,due):
        row=db.execute("SELECT * FROM rallies WHERE id=?",(rid,)).fetchone()
        members=self.rally_members(states,rid)
        # Normal transactions cannot leave orphaned participants; fail safely for a damaged legacy DB.
        if row is None:
            for _,s,m in members:self.cancel_muster(s,m,due,"Rally unavailable.")
            return
        fort=db.execute("SELECT * FROM forts WHERE id=?",(row["fort"],)).fetchone()
        leader=states[row["leader"]]
        valid=all(people[i]["alliance"]==row["alliance"] for i,_,_ in members) and any(i==row["leader"] for i,_,_ in members)
        target_ok=self.rally_target_valid(fort,row["alliance"],due)
        if row["phase"]=="assembling":
            if len(members)<RALLY_MIN_MEMBERS or not valid or not target_ok:
                for _,s,m in members:self.cancel_muster(s,m,due,"Rally canceled: insufficient allies or protected target.")
                db.execute("DELETE FROM rallies WHERE id=?",(rid,));return
            travel=travel_seconds(leader["realmX"],leader["realmZ"],fort["x"],fort["z"])
            for _,s,m in members:
                m.update(phase="outbound",departure=due,arrival=due+travel,due=due+travel,travel=travel,
                    **route(leader["realmX"],leader["realmZ"],fort["x"],fort["z"]))
                s["raidCooldown"]=max(s["raidCooldown"],due+120);s["rallyNotice"]="Rally departed."
            db.execute("UPDATE rallies SET phase='outbound',due=? WHERE id=?",(due+travel,rid));return
        if valid and target_ok and len(members)>=RALLY_MIN_MEMBERS:
            marches=[m for _,_,m in members];start=aggregate(marches);weights=[sum(m["troops"]) for m in marches]
            level=fort["level"];enemy=garrison(level,fort["alliance"] is not None)
            buffs=[modifiers(m) for m in marches]
            combined=tuple(sum(w*b[i] for w,b in zip(weights,buffs))/sum(weights) for i in range(2))
            p,e,win,rounds=battle(start,enemy,leader["hall"],level,combined,pve_stage=level)
            losses=[x-y for x,y in zip(start,p)];elosses=[x-y for x,y in zip(enemy,e)]
            own_losses=divide_losses(marches,losses)
            totals=dict(food=150*level if win else 0,wood=120*level if win else 0,stone=90*level if win else 0,gold=75*level if win else 0,
                        xp=60*level if win else 10,shards=4 if win else 0,points=12*level if win else 0)
            split={k:proportional(n,weights) for k,n in totals.items()}
            report=dict(stage=level,siteName=f"Rally at Ridgewatch {fort['x']},{fort['z']}",attacker=people[row["leader"]]["name"],
                defender="Territory garrison",victory=win,playerStart=sum(start),enemyStart=sum(enemy),playerLost=sum(losses),enemyLost=sum(elosses),
                playerComposition=start,enemyComposition=enemy,playerLossComposition=losses,at=due,rounds=rounds,rallyId=rid,participants=len(members))
            if win:db.execute("UPDATE forts SET alliance=?,captured=?,protected_until=? WHERE id=?",(row["alliance"],due,due+FORT_PROTECTION,fort["id"]))
            for index,(_,s,m) in enumerate(members):
                own=own_losses[index];personal=sum(m["troops"]);m["troops"]=[n-loss for n,loss in zip(m["troops"],own)];m["wounded"]=[n*3//4 for n in own]
                s["rallyReportSerial"]=counter(s["rallyReportSerial"]+1)
                m["report"]=dict(report,id=s["rallyReportSerial"],personalStart=personal,personalLost=sum(own),personalLossComposition=own)
                m["rewards"]={k:v[index] for k,v in split.items()};s["rallyNotice"]="Rally won; returning." if win else "Rally defeated; returning."
                self.rally_return(s,m,fort,due)
        else:
            for _,s,m in members:
                s["rallyNotice"]="Target unavailable; rally returning without combat."
                if fort is None:self.cancel_muster(s,m,due,s["rallyNotice"])
                else:self.rally_return(s,m,fort,due)
        db.execute("DELETE FROM rallies WHERE id=?",(rid,))

    def rally_snapshot(self,db,states,alliance):
        if not alliance:return []
        groups=[]
        for row in db.execute("SELECT r.*,p.name leader_name,f.x,f.z,f.level FROM rallies r JOIN players p ON p.id=r.leader JOIN forts f ON f.id=r.fort WHERE r.alliance=? ORDER BY r.id",(alliance,)):
            crew=self.rally_members(states,row["id"])
            leader=states[row["leader"]]
            groups.append(dict(id=row["id"],leaderId=row["leader"],leaderName=row["leader_name"],targetFort=row["fort"],phase=row["phase"],due=row["due"],
                x=row["x"],z=row["z"],level=row["level"],leaderX=leader["realmX"],leaderZ=leader["realmZ"],maxMembers=RALLY_MAX_MEMBERS,
                members=len(crew),army=sum(sum(m["troops"]) for _,_,m in crew),
                contributors=[dict(id=i,army=sum(m["troops"]),arrival=m["arrival"]) for i,_,m in crew]))
        return groups

    @staticmethod
    def ensure_forts(db,x,z):
        db.executemany("INSERT OR IGNORE INTO forts(id,x,z,level) VALUES(?,?,?,?)",fort_positions(x,z))
    def geographic_snapshot(self,db,who,s,players,now,gid):
        x,z=s["realmX"],s["realmZ"]
        self.ensure_forts(db,x,z)
        nearby=[p for p in players if in_range(x,z,p["x"],p["z"],WORLD_RADIUS)]
        nearby.sort(key=lambda p:(distance_sq(x,z,p["x"],p["z"]),p["id"]))
        forts=[]
        for row in db.execute("SELECT f.*,a.name owner_name FROM forts f LEFT JOIN alliances a ON a.id=f.alliance WHERE x BETWEEN ? AND ? AND z BETWEEN ? AND ?",(x-WORLD_RADIUS,x+WORLD_RADIUS,z-WORLD_RADIUS,z+WORLD_RADIUS)):
            if not in_range(x,z,row["x"],row["z"],WORLD_RADIUS):continue
            forts.append(dict(id=row["id"],name=f"Ridgewatch {row['x']},{row['z']}",x=row["x"],z=row["z"],level=row["level"],allianceId=row["alliance"] or 0,
                allianceName=row["owner_name"] or "",protectedUntil=row["protected_until"],capturedAt=row["captured"],army=sum(garrison(row["level"],row["alliance"] is not None))))
        forts.sort(key=lambda f:(distance_sq(x,z,f["x"],f["z"]),f["id"]))
        territories=db.execute("SELECT COUNT(*),COALESCE(SUM(level),0) FROM forts WHERE alliance=?",(gid,)).fetchone() if gid else (0,0)
        return dict(x=x,z=z,radius=WORLD_RADIUS,cities=nearby[:WORLD_MAX_CITIES],forts=forts,territories=territories[0],territoryStrength=territories[1])
    def snapshot(self,db,who,states,now):
        s=states[who];r=db.execute("SELECT id,name,alliance FROM players WHERE id=?",(who,)).fetchone();gid=r["alliance"]
        group=db.execute("SELECT id,name,owner FROM alliances WHERE id=?",(gid,)).fetchone() if gid else None
        players=[]
        for p in db.execute("SELECT id,name,alliance FROM players"):
            i=p["id"];state=states[i]
            players.append(dict(id=i,name=p["name"],hall=state["hall"],army=sum(state["troops"]),points=state["points"],allianceId=p["alliance"] or 0,
                                x=state["realmX"],z=state["realmZ"],shieldUntil=state["shieldUntil"],buildAt=state["buildAt"],canHelp=bool(gid and p["alliance"]==gid and i!=who and state["buildAt"]>now+1 and who not in state["helpedBy"] and len(state["helpedBy"])<5)))
        players.sort(key=lambda x:(-x["points"],-x["hall"],x["id"]))
        members=[p for p in players if gid and p["allianceId"]==gid]
        targets=[p for p in players if p["id"]!=who and p["hall"]>=2 and s["hall"]>=2 and abs(p["hall"]-s["hall"])<=2 and (not gid or p["allianceId"]!=gid) and in_range(s["realmX"],s["realmZ"],p["x"],p["z"])][:30]
        groups=[dict(x) for x in db.execute("SELECT a.id,a.name,COUNT(p.id) members FROM alliances a LEFT JOIN players p ON p.alliance=a.id GROUP BY a.id ORDER BY members DESC,a.id LIMIT 30")]
        chat=[dict(x) for x in db.execute("SELECT p.name,c.text,c.at FROM chat c JOIN players p ON p.id=c.player WHERE c.alliance=? ORDER BY c.id DESC LIMIT 20",(gid,))] if gid else []
        report_rows=db.execute("SELECT id,data FROM reports WHERE attacker=? OR defender=? ORDER BY id DESC LIMIT 12",(who,who))
        reports=[dict(json.loads(x["data"]),id=x["id"]) for x in report_rows]
        # Expose only the authenticated player's detailed state.
        return dict(ok=True,serverTime=now,selfId=who,name=r["name"],allianceId=gid or 0,allianceName=group["name"] if group else "",
                    owner=group["owner"] if group else 0,state=s,rallies=self.rally_snapshot(db,states,gid),world=self.geographic_snapshot(db,who,s,players,now,gid),rankings=players[:30],targets=targets,members=members,alliances=groups,chat=chat,reports=reports)
    def request(self,method,path,obj,token):
        now=int(self.clock())
        if method=="POST" and path in ("/v1/register","/v1/login"):
            return self.authenticate(path.rsplit("/",1)[1],obj,now)
        require((method,path) in (("GET","/v1/realm"),("POST","/v1/action"),("POST","/v1/logout")),"Route not found.",404)
        with self.transaction() as db:
            who=self.authorize(db,token,now)
            if path=="/v1/logout":
                db.execute("DELETE FROM sessions WHERE token=?",(digest(token),));return dict(ok=True,message="Signed out.")
            states=self.advance(db,now)
            if path=="/v1/action":
                nonce=textarg(obj,"nonce",32,64,r"[a-fA-F0-9]+")
                fp=digest(json.dumps(obj,sort_keys=True,separators=(",",":")))
                old=db.execute("SELECT fingerprint FROM requests WHERE player=? AND nonce=?",(who,nonce)).fetchone()
                if old:require(old["fingerprint"]==fp,"Request ID already used.",409)
                else:
                    require(db.execute("SELECT COUNT(*) FROM requests WHERE player=? AND at>?",(who,now-10)).fetchone()[0]<20,"Action rate limit.",429)
                    self.action(db,who,states,obj,now)
                    db.execute("INSERT INTO requests VALUES(?,?,?,?)",(who,nonce,fp,now))
            return self.snapshot(db,who,states,now)

def handler_for(realm):
    lock=threading.Lock();attempts=defaultdict(deque)
    class Handler(BaseHTTPRequestHandler):
        server_version="BNBRealm/1"
        def log_message(self,*args):pass
        def respond(self,code,data):
            body=json.dumps(data,separators=(",",":")).encode()
            self.send_response(code);self.send_header("Content-Type","application/json");self.send_header("Cache-Control","no-store");self.send_header("Content-Length",str(len(body)));self.end_headers();self.wfile.write(body)
        def run(self):
            try:
                obj={}
                if self.command=="POST":
                    require(self.headers.get("Content-Type","").split(";")[0]=="application/json","JSON required.",415)
                    raw_length=self.headers.get("Content-Length","")
                    require(raw_length.isdigit() and 0<int(raw_length)<=MAX_BODY,"Invalid request size.",413)
                    try:obj=json.loads(self.rfile.read(int(raw_length)))
                    except (UnicodeError,ValueError):raise RealmError("Invalid JSON.")
                    require(isinstance(obj,dict),"JSON object required.")
                if self.path in ("/v1/login","/v1/register"):
                    with lock:
                        t=time.monotonic();ip=self.client_address[0]
                        if len(attempts)>2048:
                            for key in list(attempts):
                                if not attempts[key] or attempts[key][-1]<t-60:del attempts[key]
                        require(ip in attempts or len(attempts)<4096,"Too many authentication sources.",429)
                        q=attempts[ip]
                        while q and q[0]<t-60:q.popleft()
                        require(len(q)<20,"Too many authentication attempts.",429);q.append(t)
                auth=self.headers.get("Authorization","")
                token=auth[7:] if auth.startswith("Bearer ") else ""
                self.respond(200,realm.request(self.command,self.path,obj,token))
            except RealmError as error:self.respond(error.status,dict(ok=False,message=str(error)))
            except (BrokenPipeError,ConnectionResetError):pass
            except Exception:
                # Avoid logging credentials, authorization headers or bodies.
                self.respond(500,dict(ok=False,message="Server error."))
        do_GET=run;do_POST=run
        def setup(self):
            super().setup();self.connection.settimeout(12)
    return Handler

def main():
    p=argparse.ArgumentParser();p.add_argument("--db",default="realm.sqlite");p.add_argument("--port",type=int,default=8765);p.add_argument("--host",default="127.0.0.1");p.add_argument("--cert");p.add_argument("--key");args=p.parse_args()
    require(args.host in ("127.0.0.1","localhost","::1") or (args.cert and args.key),"Nonlocal listeners require TLS.")
    realm=Realm(args.db);server=ThreadingHTTPServer((args.host,args.port),handler_for(realm))
    if args.cert or args.key:
        require(args.cert and args.key,"TLS needs both certificate and key.")
        ctx=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);ctx.minimum_version=ssl.TLSVersion.TLSv1_2;ctx.load_cert_chain(args.cert,args.key);server.socket=ctx.wrap_socket(server.socket,server_side=True)
    print("Realm listening on",args.host,args.port,flush=True)
    try:server.serve_forever()
    except KeyboardInterrupt:pass
    finally:server.server_close()
if __name__=="__main__":main()
