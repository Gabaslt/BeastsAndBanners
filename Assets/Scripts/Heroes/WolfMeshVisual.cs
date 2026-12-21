using System.Collections.Generic;
using UnityEngine;
namespace BeastsAndBanners.Heroes
{
    /// <summary>Loads the original authored FBX mesh family; city uses the optimized LOD model.
    /// Imported pivot transforms animate locally. Material colors mirror the Blender art palette.</summary>
    public static class WolfMeshVisual
    {
        struct Surface{
            public Color color;public float metal,rough;
            public Surface(float r,float g,float b,float metal,float rough){color=new Color(r,g,b);this.metal=metal;this.rough=rough;}
        }
        static readonly Dictionary<string,Surface> Palette=new Dictionary<string,Surface>{
            {"FurSlate",new Surface(.115f,.132f,.15f,0,.76f)},{"FurShadow",new Surface(.064f,.077f,.091f,0,.79f)},
            {"FurTip",new Surface(.24f,.23f,.22f,0,.77f)},{"FurCream",new Surface(.47f,.405f,.33f,0,.82f)},
            {"EarInside",new Surface(.38f,.22f,.20f,0,.85f)},{"Nose",new Surface(.052f,.043f,.039f,0,.34f)},
            {"EyeWhite",new Surface(.9f,.85f,.65f,0,.44f)},{"Amber",new Surface(.9f,.43f,.055f,.1f,.38f)},
            {"Pupil",new Surface(.025f,.02f,.016f,0,.25f)},{"Leather",new Surface(.125f,.063f,.033f,0,.84f)},
            {"LeatherEdge",new Surface(.26f,.13f,.055f,0,.71f)},{"Steel",new Surface(.35f,.41f,.46f,.8f,.32f)},
            {"SteelDark",new Surface(.12f,.18f,.23f,.75f,.38f)},{"Silver",new Surface(.64f,.72f,.76f,.78f,.24f)},
            {"Bronze",new Surface(.53f,.28f,.095f,.72f,.33f)},{"Gold",new Surface(.72f,.45f,.135f,.72f,.27f)},
            {"Cloth",new Surface(.058f,.19f,.34f,0,.83f)},{"ClothLight",new Surface(.09f,.28f,.48f,0,.75f)},
            {"AccentGem",new Surface(.05f,.61f,.86f,.38f,.24f)},{"AccentRune",new Surface(.03f,.63f,.87f,.25f,.3f)},
            {"AccentInlay",new Surface(.1f,.34f,.43f,.35f,.38f)}
        };
        static readonly Dictionary<string,Material> Cache=new Dictionary<string,Material>();
        static Material template;
        public static bool TryCreate(int stars,int element,Transform parent,Vector3 position,float scale,out GameObject result)
        {
            result=null;stars=Mathf.Clamp(stars,0,5);
            string path="Models/Wolf/Wolf_"+stars;
            GameObject asset=scale<=.85f?Resources.Load<GameObject>(path+"_LOD"):null;
            if(asset==null)asset=Resources.Load<GameObject>(path);
            if(asset==null)return false;
            var root=new GameObject("Wolf_"+stars+"_Authored");
            root.transform.SetParent(parent,false);root.transform.localPosition=position;
            var model=Object.Instantiate(asset,root.transform,false);model.name="Authored model";
            Transform chest=Find(model.transform,"ChestPivot"),head=Find(model.transform,"HeadPivot"),tail=Find(model.transform,"TailPivot"),
                hips=Find(model.transform,"HipsPivot"),cape=Find(model.transform,"CapePivot"),a=Find(model.transform,"ArmLPivot"),b=Find(model.transform,"ArmRPivot"),
                sword=Find(model.transform,"SwordPivot"),eyeL=Find(model.transform,"Eye-1"),eyeR=Find(model.transform,"Eye1");
            if(chest==null||head==null||tail==null||hips==null||a==null||b==null){
                Object.Destroy(root);return false;
            }
            var rt=root.transform;
            // FBX import unit scale and up-axis can differ; use named anatomical reference points
            // and mesh bounds, instead of guessing a hard-coded 100x conversion.
            Vector3 up=rt.InverseTransformPoint(head.position)-rt.InverseTransformPoint(hips.position);
            Vector3 primary=DominantAxis(up);
            model.transform.localRotation=Quaternion.FromToRotation(primary,Vector3.up)*model.transform.localRotation;
            if(eyeL!=null&&eyeR!=null){
                Vector3 face=rt.InverseTransformPoint((eyeL.position+eyeR.position)*.5f)-rt.InverseTransformPoint(head.position);
                face=Vector3.ProjectOnPlane(face,Vector3.up);
                if(face.sqrMagnitude>1e-8f)model.transform.localRotation=Quaternion.FromToRotation(face.normalized,Vector3.forward)*model.transform.localRotation;
            }
            if(!TryBounds(model.transform,rt,out var bounds)||bounds.size.y<.0001f){
                Object.Destroy(root);return false;
            }
            float factor=2.36f/bounds.size.y;
            model.transform.localScale*=factor;model.transform.localPosition+=Vector3.up*(-bounds.min.y*factor);
            // Set appearance without duplicating material instances for every city/showcase render.
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
                var materials=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<materials.Length;i++){
                    if(materials[i]==null)continue;string key=MatchPalette(materials[i].name);
                    if(key==null)continue;materials[i]=MaterialFor(key,element);changed=true;
                }
                if(changed)renderer.sharedMaterials=materials;
            }
            root.transform.localScale=Vector3.one*scale;root.transform.localRotation=Quaternion.Euler(0,165,0);
            var idle=root.AddComponent<WolfIdleAnimation>();idle.Initialize(chest,head,tail,cape,new[]{a,b});
            if(stars>0&&element>=0){var effects=root.AddComponent<HeroElementEffects>();effects.Initialize(stars,element,sword);}
            result=root;return true;
        }
        static Vector3 DominantAxis(Vector3 v){
            float x=Mathf.Abs(v.x),y=Mathf.Abs(v.y),z=Mathf.Abs(v.z);
            return y>=x&&y>=z?(v.y>=0?Vector3.up:Vector3.down):x>=z?(v.x>=0?Vector3.right:Vector3.left):(v.z>=0?Vector3.forward:Vector3.back);
        }
        internal static Transform Find(Transform root,string name){
            foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;return null;
        }
        static bool TryBounds(Transform model,Transform relative,out Bounds bounds){
            bounds=new Bounds();bool any=false;
            foreach(var f in model.GetComponentsInChildren<MeshFilter>(true)){
                if(f.sharedMesh==null)continue;var b=f.sharedMesh.bounds;
                for(int i=0;i<8;i++){
                    var p=b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                    p=relative.InverseTransformPoint(f.transform.TransformPoint(p));if(!any){bounds=new Bounds(p,Vector3.zero);any=true;}else bounds.Encapsulate(p);
                }
            }return any;
        }
        static string MatchPalette(string original){
            // Longest keys first ensures FurCream/ClothLight/SteelDark are not confused with their shorter names.
            string matched=null;foreach(var pair in Palette)if(original.Contains("BNB_"+pair.Key)&&(matched==null||pair.Key.Length>matched.Length))matched=pair.Key;
            if(matched!=null)return matched;foreach(var pair in Palette)if(original==pair.Key)return pair.Key;return null;
        }
        public static Color ElementColor(int element){
            switch(element){
                case 0:return new Color(.15f,.72f,.95f);
                case 1:return new Color(1,.34f,.075f);
                case 2:return new Color(.37f,.72f,.25f);
                case 3:return new Color(.64f,.62f,1f);
                default:return new Color(.55f,.64f,.67f);
            }
        }
        public static Material MaterialFor(string key,int element){
            var spec=Palette[key];bool elementMat=key.StartsWith("Accent");string cacheKey=key+(elementMat?":"+element:"");
            if(Cache.TryGetValue(cacheKey,out var m)&&m!=null)return m;
            if(template==null)template=Resources.Load<Material>("RuntimeVillageMaterial");
            if(template!=null)m=new Material(template);else{var shader=Shader.Find("Standard");if(shader==null)shader=Shader.Find("Diffuse");m=new Material(shader);}
            Color c=elementMat?ElementColor(element):spec.color.gamma; // Blender RGB values are linear; Unity material color is authored as sRGB.
            if(key=="AccentInlay")c=Color.Lerp(c,Color.black,.56f);
            m.color=c;m.name="Hero "+cacheKey;
            if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",spec.metal);
            if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",1-spec.rough);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",1-spec.rough);
            if(elementMat&&element>=0&&m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*(key=="AccentRune"?.8f:.5f));}
            Cache[cacheKey]=m;return m;
        }
        public static Material EffectMaterial(int element,bool pale){
            string key="Element FX "+element+":"+pale;
            if(Cache.TryGetValue(key,out var m)&&m!=null)return m;
            Color c=ElementColor(element);if(pale)c=Color.Lerp(c,Color.white,.45f);
            m=new Material(MaterialFor("AccentGem",element));m.name=key;m.color=c;
            if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*1.5f);}
            Cache[key]=m;return m;
        }
    }
}
