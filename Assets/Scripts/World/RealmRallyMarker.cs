using System;
using UnityEngine;
using BeastsAndBanners.Online;

namespace BeastsAndBanners.World
{
    /// <summary>Alliance-visible assembly beacon / travelling rally; no game action executed locally.</summary>
    public sealed class RealmRallyMarker:MonoBehaviour
    {
        RealmRally data;
        Transform globe;
        TextMesh label;
        Vector3 leader,destination;
        public string TargetFort=>data?.targetFort??"";
        static readonly Color Gold=new Color(.94f,.69f,.23f),Green=new Color(.16f,.57f,.37f),Dark=new Color(.14f,.19f,.18f);
        public void Initialize(){
            WorldMapView.Shape(transform,PrimitiveType.Cylinder,"Rally mast",new Vector3(0,.68f,0),new Vector3(.065f,.67f,.065f),Dark);
            WorldMapView.Shape(transform,PrimitiveType.Cube,"Alliance pennant",new Vector3(.21f,1.13f,0),new Vector3(.46f,.32f,.06f),Green);
            WorldMapView.Shape(transform,PrimitiveType.Cube,"Pennant stripe",new Vector3(.20f,1.18f,-.041f),new Vector3(.46f,.07f,.035f),Gold);
            globe=WorldMapView.Shape(transform,PrimitiveType.Sphere,"Signal light",new Vector3(0,1.40f,0),Vector3.one*.16f,Gold).transform;
            var g=WorldMapView.Group(transform,"Rally count",new Vector3(0,1.72f,0));label=g.gameObject.AddComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=42;label.characterSize=.046f;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;
            label.color=new Color(1,.92f,.51f);g.GetComponent<Renderer>().sharedMaterial=label.font.material;g.gameObject.AddComponent<WorldBillboard>();
            var hit=gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(.12f,1.12f,0);hit.size=new Vector3(.65f,1.1f,.55f);
        }
        public void Configure(RealmRally rally,Vector3 a,Vector3 b){
            data=rally;leader=a;destination=b;
        }
        public void Animate(long now){
            if(data==null)return;
            float fraction=0;
            if(data.phase=="outbound"){
                double dx=(double)data.x-data.leaderX,dz=(double)data.z-data.leaderZ;
                long travel=30+(long)Math.Ceiling(Math.Sqrt(dx*dx+dz*dz)*3);
                fraction=Mathf.Clamp01((float)((double)(now-(data.due-travel))/Math.Max(1,travel)));
            }
            // Lift and offset the flag from the leader's miniature castle and personal troop marker.
            transform.localPosition=Vector3.Lerp(leader,destination,fraction)+new Vector3(.75f,.38f,.25f);
            Vector3 direction=destination-leader;if(direction.sqrMagnitude>.01f)transform.localRotation=Quaternion.LookRotation(direction);
            globe.localScale=Vector3.one*(.14f+.04f*Mathf.Sin(Time.unscaledTime*3.2f));
            string text=data.phase=="assembling"?"Rally "+data.members+"/"+data.maxMembers:"Rally "+data.army;
            string display=text+" • "+Math.Max(0,data.due-now)+"s";if(label.text!=display)label.text=display;
        }
    }
}
