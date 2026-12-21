using System.Collections.Generic;
using UnityEngine;
namespace BeastsAndBanners.World
{
    /// <summary>Original authored city FBX models. Structural interaction remains on the building root,
    /// independent of its renderer; the runtime primitive builder is only a missing-asset fallback.</summary>
    public static class CityMeshVisual
    {
        static readonly Dictionary<string,Color> Colors=new Dictionary<string,Color>{
            {"StoneWarm",new Color(.49f,.43f,.34f)},{"StonePale",new Color(.60f,.54f,.43f)},{"StoneMid",new Color(.39f,.36f,.30f)},{"StoneDark",new Color(.28f,.27f,.24f)},
            {"Oak",new Color(.22f,.102f,.045f)},{"OakLight",new Color(.40f,.205f,.075f)},{"Plaster",new Color(.67f,.53f,.35f)},
            {"SlateBlue",new Color(.055f,.12f,.19f)},{"SlateBlueLight",new Color(.095f,.18f,.25f)},{"SlateBlueDark",new Color(.035f,.06f,.105f)},
            {"RoofRust",new Color(.30f,.12f,.046f)},{"RoofRustLight",new Color(.42f,.18f,.07f)},{"RoofForest",new Color(.10f,.20f,.12f)},{"RoofForestLight",new Color(.18f,.29f,.17f)},
            {"RoofWine",new Color(.21f,.06f,.055f)},{"RoofWineLight",new Color(.35f,.11f,.085f)},{"WindowGlow",new Color(.9f,.44f,.065f)},{"DoorShadow",new Color(.055f,.035f,.022f)},
            {"Moss",new Color(.13f,.24f,.09f)},{"PineDeep",new Color(.045f,.115f,.082f)},{"PineGreen",new Color(.082f,.19f,.115f)},{"PineTip",new Color(.17f,.29f,.13f)},{"Iron",new Color(.19f,.23f,.24f)},{"BannerBlue",new Color(.047f,.14f,.29f)},{"Wheat",new Color(.61f,.40f,.11f)},
            {"Bronze",new Color(.53f,.28f,.095f)},{"Gold",new Color(.72f,.45f,.135f)},{"AccentGem",new Color(.05f,.61f,.86f)},{"LeatherEdge",new Color(.26f,.13f,.055f)}
        };
        static readonly Dictionary<string,Material> Materials=new Dictionary<string,Material>();
        static Material template;
        public static bool TryAttach(Transform building,string name,float height,string group="City"){
            string id=name.Replace(" ","");
            var prefab=Resources.Load<GameObject>("Models/"+group+"/"+id);if(prefab==null)return false;
            var o=Object.Instantiate(prefab,building,false);o.name="Authored "+name+" geometry";
            var t=o.transform;Transform ground=Find(t,"GroundAnchor"),up=Find(t,"UpAnchor"),front=Find(t,"FrontAnchor");
            if(ground==null||up==null||front==null){Object.Destroy(o);return false;}
            Vector3 upVector=building.InverseTransformPoint(up.position)-building.InverseTransformPoint(ground.position);
            if(upVector.sqrMagnitude<1e-8f){Object.Destroy(o);return false;}
            t.localRotation=Quaternion.FromToRotation(upVector.normalized,Vector3.up)*t.localRotation;
            Vector3 f=building.InverseTransformPoint(front.position)-building.InverseTransformPoint(ground.position);
            f=Vector3.ProjectOnPlane(f,Vector3.up);
            if(f.sqrMagnitude>1e-8f)t.localRotation=Quaternion.FromToRotation(f.normalized,Vector3.back)*t.localRotation;
            if(!BoundsLocal(t,building,out var bounds)||bounds.size.y<.00001f){Object.Destroy(o);return false;}
            float factor=height/bounds.size.y;t.localScale*=factor;t.localPosition-=Vector3.up*bounds.min.y*factor;
            foreach(var renderer in t.GetComponentsInChildren<Renderer>(true)){
                var mats=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<mats.Length;i++){
                    if(mats[i]==null)continue;string key=Match(mats[i].name);
                    if(key==null)continue;mats[i]=MaterialFor(key);changed=true;
                }
                if(changed)renderer.sharedMaterials=mats;
            }
            return true;
        }
        static Transform Find(Transform root,string name){foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;return null;}
        static string Match(string source){
            string match=null;
            foreach(var k in Colors.Keys)if((source.Contains("BNB_"+k)||source==k)&&(match==null||k.Length>match.Length))match=k;return match;
        }
        public static Material MaterialFor(string key){
            if(Materials.TryGetValue(key,out var m)&&m!=null)return m;
            if(template==null)template=Resources.Load<Material>("RuntimeVillageMaterial");
            m=template!=null?new Material(template):new Material(Shader.Find("Standard"));m.name="City "+key;m.color=Colors[key].gamma;
            bool metal=key=="Gold"||key=="Bronze"||key=="Iron";bool emissive=key=="WindowGlow"||key=="AccentGem";
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metal?.62f:0);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",metal?.64f:key.StartsWith("Slate")?.28f:.18f);
            if(emissive&&m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",m.color*(key=="WindowGlow"?.42f:.68f));}
            m.enableInstancing=true;Materials[key]=m;return m;
        }
        public static bool BoundsLocal(Transform model,Transform relative,out Bounds bounds){
            bool any=false;bounds=new Bounds();
            foreach(var mesh in model.GetComponentsInChildren<MeshFilter>(true)){
                if(mesh.sharedMesh==null)continue;var b=mesh.sharedMesh.bounds;
                for(int i=0;i<8;i++){
                    var v=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    v=relative.InverseTransformPoint(mesh.transform.TransformPoint(v));
                    if(!any){bounds=new Bounds(v,Vector3.zero);any=true;}else bounds.Encapsulate(v);
                }
            }
            return any;
        }
    }
}
