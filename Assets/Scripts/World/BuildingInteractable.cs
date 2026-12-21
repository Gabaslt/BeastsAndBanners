using UnityEngine;
namespace BeastsAndBanners.World
{
    public sealed class BuildingInteractable:MonoBehaviour
    {
        public string Id{get;private set;}
        GameObject highlight;
        public void Initialize(string id,Vector3 bounds)
        {
            Id=id;var hit=gameObject.AddComponent<BoxCollider>();
            if(CityMeshVisual.BoundsLocal(transform,transform,out var computed)){
                bounds=Vector3.Max(computed.size,new Vector3(.4f,.5f,.4f));hit.center=computed.center;hit.size=bounds;
            }else{hit.center=new Vector3(0,bounds.y*.5f,0);hit.size=bounds;}
            highlight=GameObject.CreatePrimitive(PrimitiveType.Cylinder);highlight.name="Selected building";
            highlight.transform.SetParent(transform,false);highlight.transform.localPosition=new Vector3(0,.035f,0);
            highlight.transform.localScale=new Vector3(bounds.x*1.07f,.013f,bounds.z*1.05f);
            highlight.GetComponent<Renderer>().sharedMaterial=WorldBuilder.MaterialFor(new Color(.83f,.66f,.24f));
            var c=highlight.GetComponent<Collider>();if(c!=null)Destroy(c);highlight.SetActive(false);
        }
        public void Select(bool selected){if(highlight!=null)highlight.SetActive(selected);}
        public static void AttachToCity(Transform root,string[] names)
        {
            foreach(var name in names){var t=root.Find(name);if(t==null)continue;
                var item=t.gameObject.AddComponent<BuildingInteractable>();
                item.Initialize(name,name=="Town Hall"?new Vector3(3.12f,3.2f,2.7f):new Vector3(2.15f,2.5f,2.0f));
                t.gameObject.AddComponent<BuildingEvolutionVisual>().Initialize(name);
            }
        }
        public static void Highlight(Transform root,string id)
        {foreach(var b in root.GetComponentsInChildren<BuildingInteractable>(true))b.Select(b.Id==id);}
    }
}
