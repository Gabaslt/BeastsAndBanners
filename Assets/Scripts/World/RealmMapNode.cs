using UnityEngine;

namespace BeastsAndBanners.World
{
    public sealed class RealmMapNode:MonoBehaviour
    {
        public string Key{get;private set;}
        Renderer pad;
        TextMesh label;
        Transform shield;
        Color faction;
        static readonly Color Selected=new Color(.95f,.68f,.22f);
        public void Initialize(string key,bool fort){
            Key=key;
            float height=fort?1.12f:1.42f;
            pad=WorldMapView.Shape(transform,PrimitiveType.Cylinder,"Faction platform",new Vector3(0,.045f,0),new Vector3(1.65f,.05f,1.65f),Color.gray).GetComponent<Renderer>();
            if(!CityMeshVisual.TryAttach(transform,fort?"TerritoryOutpost":"RealmKeep",height,"Realm")){
                WorldMapView.Shape(transform,PrimitiveType.Cube,"Keep",new Vector3(0,.55f,0),new Vector3(.9f,1,.9f),new Color(.55f,.49f,.39f));
                WorldMapView.Shape(transform,PrimitiveType.Cube,"Roof",new Vector3(0,1.05f,0),new Vector3(1.05f,.16f,1.05f),new Color(.12f,.23f,.26f));
            }
            // Clearly distinguish protected targets without obstructing their silhouette.
            shield=WorldMapView.Shape(transform,PrimitiveType.Sphere,"Protection light",new Vector3(.68f,1.05f,.05f),Vector3.one*.22f,new Color(.35f,.78f,.95f)).transform;
            var g=WorldMapView.Group(transform,"Map label",new Vector3(0,height+.30f,0));
            label=g.gameObject.AddComponent<TextMesh>();label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=42;label.characterSize=.042f;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=Color.white;
            g.GetComponent<Renderer>().sharedMaterial=label.font.material;g.gameObject.AddComponent<WorldBillboard>();
            var hit=gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(0,.75f,0);hit.size=new Vector3(1.7f,1.6f,1.7f);
        }
        public void SetData(string text,Color color,bool selected,bool protectedNow){
            faction=color;label.text=text;shield.gameObject.SetActive(protectedNow);SetSelected(selected);
        }
        public void SetSelected(bool selected){pad.sharedMaterial=WorldBuilder.MaterialFor(selected?Selected:faction);}
    }
}
