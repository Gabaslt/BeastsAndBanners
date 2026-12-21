using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using BeastsAndBanners.Core;

namespace BeastsAndBanners.Online
{
    [Serializable] public sealed class RealmCredentials { public string name,password; }
    [Serializable] public sealed class RealmAction
    {
        public string action,nonce,name,text;
        public int target,unit,count,element;
        public int[] troops;
    }
    [Serializable] public sealed class RealmResponse
    {
        public bool ok;
        public string message,token,name,allianceName;
        public long serverTime;
        public int selfId,allianceId,owner;
        public RealmState state;
        public RealmWorld world;
        public RealmRally[] rallies;
        public RealmPlayer[] rankings,targets,members;
        public RealmAlliance[] alliances;
        public RealmChat[] chat;
        public RealmReport[] reports;
    }
    [Serializable] public sealed class RealmState
    {
        public int schema,hall,food,wood,stone,gold,wins,losses,points,trainType,trainCount,healCount;
        public int wolfStars,wolfParts,wolfLevel,wolfXp,wolfShards,wolfElement,stamina,dayReward,campaignProgress,huntsWon,battlesWon,gatheredResources,trainedUnits,trainedSiege,healedUnits,pveReportSerial;
        public int[] troops,wounded,levels,techs;
        public string buildTarget,researchTarget;
        public string[] claimedQuests;
        public long buildAt,trainAt,healAt,researchAt,shieldUntil,raidCooldown,lastDaily,produced,staminaAt;
        public int fortCaptures,worldReportSerial,rallyWins,rallyReportSerial;
        public string rallyNotice;
        public long lastTerritoryDaily;
        public RealmReport lastPveReport,lastWorldReport,lastRallyReport;
        public RealmMarch march;
        public bool HasMarch=>march!=null&&!string.IsNullOrEmpty(march.phase);
    }
    [Serializable] public sealed class RealmMarch
    {
        public string phase,kind,siteId,targetFort;
        public int allianceId,fromX,fromZ,toX,toZ,rallyId;
        public int target,travel,hall,heroStars,heroLevel,heroElement,tactics;
        public long departure,arrival,due,returnStart;
        public bool recalled;
        public float returnFraction;
        public int[] troops,wounded;
    }
    [Serializable] public sealed class RealmPlayer
    {
        public int id,hall,army,points,allianceId,x,z;
        public string name;
        public long shieldUntil,buildAt;
        public bool canHelp;
    }
    [Serializable] public sealed class RealmWorld
    {
        public int x,z,radius,territories,territoryStrength;
        public RealmPlayer[] cities;
        public RealmFort[] forts;
    }
    [Serializable] public sealed class RealmFort
    {
        public string id,name,allianceName;
        public int x,z,level,allianceId,army;
        public long protectedUntil,capturedAt;
    }
    [Serializable] public sealed class RealmRally
    {
        public int id,leaderId,x,z,level,leaderX,leaderZ,maxMembers,members,army;
        public string leaderName,targetFort,phase;
        public long due;
        public RealmContributor[] contributors;
    }
    [Serializable] public sealed class RealmContributor {public int id,army;public long arrival;}
    [Serializable] public sealed class RealmAlliance {public int id,members;public string name;}
    [Serializable] public sealed class RealmChat {public string name,text;public long at;}
    [Serializable] public sealed class RealmReport
    {
        public int id,stage,playerStart,enemyStart,playerLost,enemyLost,food,rallyId,participants,personalStart,personalLost;
        public int[] personalLossComposition;
        public string attacker,defender,siteName;
        public bool victory;
        public long at;
        public int[] playerComposition,enemyComposition,playerLossComposition;
        public BattleRoundData[] rounds;
        public BattleResultData Replay(){
            if(playerComposition==null||enemyComposition==null||playerLossComposition==null||playerLossComposition.Length!=4||rounds==null||rounds.Length==0)return null;
            return new BattleResultData{siteName=string.IsNullOrEmpty(siteName)?attacker+" vs "+defender:siteName,serial=id,stage=Math.Max(1,stage),victory=victory,playerStart=playerStart,enemyStart=enemyStart,
                playerComposition=playerComposition,enemyComposition=enemyComposition,infantryLost=playerLossComposition[0],cavalryLost=playerLossComposition[1],
                archersLost=playerLossComposition[2],siegeLost=playerLossComposition[3],enemyLost=enemyLost,rounds=new System.Collections.Generic.List<BattleRoundData>(rounds)};
        }
    }
    /// <summary>Authenticated native HTTPS client. No local-save or locally-calculated battle uploads.</summary>
    public sealed class RealmClient:MonoBehaviour
    {
        public event Action Changed;
        public RealmResponse Snapshot{get;private set;}
        public string Message{get;private set;}="Connect to your realm.";
        public bool Busy{get;private set;}
        string endpoint="",token="",pendingAction="";
        float synchronizedAt;
        public bool Connected=>token.Length>0;
        public bool HasPending=>pendingAction.Length>0;
        public long ServerNow=>Snapshot==null?0:Snapshot.serverTime+(long)Mathf.Max(0,Time.realtimeSinceStartup-synchronizedAt);
        public int SecondsUntil(long end)=>(int)Math.Max(0,Math.Min(int.MaxValue,end-ServerNow));
        public static int Sum(int[] values){int n=0;if(values!=null)foreach(int x in values)n+=Mathf.Max(0,x);return n;}
        public static int Unit(int[] values,int i)=>values!=null&&i>=0&&i<values.Length?Mathf.Max(0,values[i]):0;
        public static bool EndpointValid(string value,out string root){
            root="";
            if(!Uri.TryCreate(value?.Trim(),UriKind.Absolute,out var uri))return false;
            bool allowed=uri.Scheme==Uri.UriSchemeHttps;
#if UNITY_EDITOR
            allowed|=uri.IsLoopback&&uri.Scheme==Uri.UriSchemeHttp;
#endif
            if(!allowed||!string.IsNullOrEmpty(uri.UserInfo)||uri.AbsolutePath!="/"||!string.IsNullOrEmpty(uri.Query)||!string.IsNullOrEmpty(uri.Fragment)||string.IsNullOrEmpty(uri.Host))return false;
            root=uri.GetLeftPart(UriPartial.Authority);return true;
        }
        public void Connect(string url,string name,string password,bool create){
            if(Busy||Connected)return;
            if(!EndpointValid(url,out endpoint)){Notify("Enter a valid HTTPS realm address.");return;}
            if(string.IsNullOrWhiteSpace(name)||password==null||password.Length<10){Notify("A username and password (10+ characters) are required.");return;}
            Busy=true;StartCoroutine(SignIn(create,JsonUtility.ToJson(new RealmCredentials{name=name.Trim(),password=password})));
        }
        IEnumerator SignIn(bool create,string credentials){
            RealmResponse response=null;int code=0;
            yield return Send(create?"/v1/register":"/v1/login",credentials,(r,c)=>{response=r;code=c;});
            if(code==200&&response!=null&&response.ok&&!string.IsNullOrEmpty(response.token)){
                token=response.token;pendingAction="";Snapshot=null;
                yield return Send("/v1/realm",null,ApplySnapshot);
            }else Message=response?.message??"Could not reach realm; check address or connection.";
            Busy=false;Changed?.Invoke();
        }
        public void Sync(){if(!Connected||Busy)return;Busy=true;StartCoroutine(Fetch());}
        IEnumerator Fetch(){yield return Send("/v1/realm",null,ApplySnapshot);Busy=false;Changed?.Invoke();}
        public void Act(RealmAction action){
            if(!Connected||Busy||HasPending||action==null)return;
            action.nonce=Guid.NewGuid().ToString("N");pendingAction=JsonUtility.ToJson(action);Retry();
        }
        public void Retry(){if(Busy||!Connected||!HasPending)return;Busy=true;StartCoroutine(Perform());}
        IEnumerator Perform(){
            yield return Send("/v1/action",pendingAction,(response,code)=>{
                if(code==200&&response!=null&&response.ok&&response.state!=null){pendingAction="";ApplySnapshot(response,code);}
                else if(code>=400&&code<500){pendingAction="";ApplySnapshot(response,code);}
                else Message="Result not confirmed. Retry the same request safely.";
            });
            Busy=false;Changed?.Invoke();
        }
        public void Logout(){if(Busy||!Connected)return;Busy=true;StartCoroutine(SignOut());}
        IEnumerator SignOut(){
            string message="Signed out locally.";
            yield return Send("/v1/logout","{}",(r,c)=>{if(c==200&&r!=null&&r.ok)message="Signed out.";});
            ClearSession();Busy=false;Notify(message);
        }
        void ApplySnapshot(RealmResponse r,int code){
            if(code==401){ClearSession();Message=r?.message??"Session ended.";return;}
            if(code==200&&r!=null&&r.ok&&r.state!=null){Snapshot=r;synchronizedAt=Time.realtimeSinceStartup;Message="Realm synchronized.";return;}
            Message=r?.message??"Realm connection failed.";
        }
        void ClearSession(){token="";Snapshot=null;pendingAction="";}
        void Notify(string text){Message=text;Changed?.Invoke();}
        IEnumerator Send(string route,string json,Action<RealmResponse,int> completed){
            // Default Unity certificate trust stays enabled. No custom trust bypass, no redirects.
            using(var req=new UnityWebRequest(endpoint+route,json==null?"GET":"POST")){
                req.downloadHandler=new DownloadHandlerBuffer();
                if(json!=null){req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));req.SetRequestHeader("Content-Type","application/json");}
                if(Connected)req.SetRequestHeader("Authorization","Bearer "+token);
                req.timeout=12;req.redirectLimit=0;
                yield return req.SendWebRequest();
                RealmResponse response=null;
                if(req.downloadedBytes<=1024*1024){
                    try{if(!string.IsNullOrEmpty(req.downloadHandler.text))response=JsonUtility.FromJson<RealmResponse>(req.downloadHandler.text);}catch(Exception){}
                }
                // A transport failure after the server commits is indeterminate; keep the nonce.
                int code=(int)req.responseCode;
                if(req.result==UnityWebRequest.Result.ConnectionError||req.result==UnityWebRequest.Result.DataProcessingError)code=0;
                completed(response,code);
            }
        }
    }
}
