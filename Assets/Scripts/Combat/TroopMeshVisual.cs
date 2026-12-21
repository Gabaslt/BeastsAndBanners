using System.Collections.Generic;
using UnityEngine;
using BeastsAndBanners.World;
using BeastsAndBanners.Heroes;
namespace BeastsAndBanners.Combat
{
    /// <summary>Compact authored troop models; articulation works on named FBX transforms.
    /// Shared mesh/material instances and a bounded force display keep replay costs predictable.</summary>
    public sealed class TroopMeshVisual
    {
        struct Joint {public Transform transform;public Quaternion rest;}
        static readonly string[] Wheels={"FrontLWheelPivot","FrontRWheelPivot","RearLWheelPivot","RearRWheelPivot"};
        static readonly string[] Names={"Infantry","Cavalry","Archers","Siege"};
        static readonly float[] Heights={1.03f,1.18f,1.04f,.95f};
        static readonly Dictionary<string,Color> ExtraColors=new Dictionary<string,Color>{
            {"FurFox",new Color(.52f,.21f,.055f)},{"FurFoxShade",new Color(.29f,.095f,.025f)},
            {"FurBadger",new Color(.24f,.27f,.27f)},{"FurInk",new Color(.048f,.05f,.054f)},
            {"FurBoar",new Color(.26f,.168f,.10f)},{"FurBoarDark",new Color(.11f,.074f,.05f)},
            {"Oak",new Color(.24f,.115f,.043f)},{"OakLight",new Color(.46f,.26f,.105f)},
            {"Rope",new Color(.66f,.49f,.26f)},{"Ivory",new Color(.81f,.70f,.45f)},
            {"ClothHood",new Color(.12f,.17f,.095f)},{"SteelRim",new Color(.41f,.46f,.48f)},{"BannerEdge",new Color(.74f,.46f,.12f)},
            {"Banner",new Color(.036f,.15f,.30f)}
        };
        static readonly string[] WolfMaterials={"FurSlate","FurShadow","FurTip","FurCream","EarInside","Nose","EyeWhite","Amber","Pupil","Leather","LeatherEdge","Steel","SteelDark","Silver","Bronze","Gold","Cloth","ClothLight"};
        static readonly Dictionary<string,Material> Materials=new Dictionary<string,Material>();
        static readonly Dictionary<int,GameObject> Prefabs=new Dictionary<int,GameObject>();
        readonly Transform root;
        readonly Dictionary<string,Joint> joints=new Dictionary<string,Joint>();
        readonly Transform release;
        readonly int type;
        readonly Vector3 modelRest;
        readonly Transform model;
        TroopMeshVisual(Transform root,Transform model,int type){
            this.root=root;this.model=model;this.type=type;modelRest=model.localPosition;
            foreach(var t in model.GetComponentsInChildren<Transform>(true)){
                if(t.name.EndsWith("Pivot"))joints[t.name]=new Joint{transform=t,rest=t.localRotation};
                if(t.name=="ProjectileAnchor")release=t;
            }
        }
        public Vector3 ReleasePoint=>release!=null?release.position:root.position+root.up*.66f+root.forward*.35f;
        public static bool TryAttach(Transform parent,int type,int team,out TroopMeshVisual visual)
        {
            visual=null;if(type<0||type>=Names.Length)return false;
            if(!Prefabs.TryGetValue(type,out var prefab)||prefab==null){prefab=Resources.Load<GameObject>("Models/Troops/"+Names[type]);if(prefab!=null)Prefabs[type]=prefab;}
            if(prefab==null)return false;
            var model=Object.Instantiate(prefab,parent,false);model.name="Authored "+Names[type];
            Transform ground=Find(model.transform,"GroundAnchor"),up=Find(model.transform,"UpAnchor"),front=Find(model.transform,"FrontAnchor");
            if(ground==null||up==null||front==null){Object.Destroy(model);return false;}
            var t=model.transform;Vector3 u=parent.InverseTransformPoint(up.position)-parent.InverseTransformPoint(ground.position);
            if(u.sqrMagnitude<1e-8f){Object.Destroy(model);return false;}
            t.localRotation=Quaternion.FromToRotation(u.normalized,Vector3.up)*t.localRotation;
            Vector3 f=Vector3.ProjectOnPlane(parent.InverseTransformPoint(front.position)-parent.InverseTransformPoint(ground.position),Vector3.up);
            if(f.sqrMagnitude<1e-8f){Object.Destroy(model);return false;}
            t.localRotation=Quaternion.FromToRotation(f.normalized,Vector3.forward)*t.localRotation;
            if(!CityMeshVisual.BoundsLocal(t,parent,out var bounds)||bounds.size.y<.0001f){Object.Destroy(model);return false;}
            float factor=Heights[type]/bounds.size.y;t.localScale*=factor;t.localPosition-=Vector3.up*bounds.min.y*factor;
            foreach(var renderer in t.GetComponentsInChildren<Renderer>(true)){
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++){
                    if(materials[i]==null)continue;string key=Match(materials[i].name);
                    if(key!=null)materials[i]=Surface(key,team);
                }
                renderer.sharedMaterials=materials;
            }
            visual=new TroopMeshVisual(parent,t,type);return true;
        }
        static Transform Find(Transform root,string name){foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;return null;}
        static string Match(string name){
            string result=null;
            foreach(var k in ExtraColors.Keys)if((name.Contains("BNB_"+k)||name==k)&&(result==null||k.Length>result.Length))result=k;
            foreach(var k in WolfMaterials)if((name.Contains("BNB_"+k)||name==k)&&(result==null||k.Length>result.Length))result=k;
            return result;
        }
        static Material Surface(string key,int team){
            string id=key+(key=="Banner"?":"+team:"");
            if(Materials.TryGetValue(id,out var material)&&material!=null)return material;
            if(!ExtraColors.TryGetValue(key,out Color c)){
                material=new Material(WolfMeshVisual.MaterialFor(key,-1));
            }else{
                var template=Resources.Load<Material>("RuntimeVillageMaterial");
                material=template!=null?new Material(template):new Material(Shader.Find("Standard"));
                material.color=(key=="Banner"?(team==0?new Color(.025f,.16f,.36f):new Color(.36f,.048f,.027f)):c).gamma;
                bool metal=key=="SteelRim"||key=="BannerEdge";
                if(material.HasProperty("_Metallic"))material.SetFloat("_Metallic",metal ? .65f : 0);
                if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",metal ? .57f : .23f);
            }
            material.name="Troop "+id;material.enableInstancing=true;Materials[id]=material;return material;
        }
        void Rotate(string name,Vector3 worldAxis,float angle){
            if(!joints.TryGetValue(name,out Joint joint)||joint.transform==null)return;
            Vector3 axis=joint.transform.parent.InverseTransformDirection(worldAxis);
            joint.transform.localRotation=Quaternion.AngleAxis(angle,axis)*joint.rest;
        }
        public void Rest(){
            foreach(var j in joints.Values)if(j.transform!=null)j.transform.localRotation=j.rest;
            model.localPosition=modelRest;
        }
        public void MarchPose(float cycle,float offset){
            var right=root.right;var up=root.up;float a=(cycle+offset)*Mathf.PI*2;
            float stride=Mathf.Sin(a),opposite=Mathf.Cos(a);
            model.localPosition=modelRest+Vector3.up*(type==3?0:Mathf.Abs(stride)*.026f);
            if(type==3){
                foreach(var wheel in Wheels)Rotate(wheel,right,-cycle*360);
                Rotate("FlagPivot",root.forward,stride*6);return;
            }
            Rotate("ChestPivot",right,-3+stride*2);
            if(type==1){
                Rotate("MountFrontLPivot",right,stride*25);Rotate("MountFrontRPivot",right,-stride*25);
                Rotate("MountRearLPivot",right,-opposite*23);Rotate("MountRearRPivot",right,opposite*23);
                Rotate("MountHeadPivot",right,opposite*6);Rotate("MountTailPivot",up,stride*10);
            }else{
                Rotate("LegLPivot",right,stride*22);Rotate("LegRPivot",right,-stride*22);
                Rotate("KneeLPivot",right,Mathf.Max(0,-stride)*16);Rotate("KneeRPivot",right,Mathf.Max(0,stride)*16);
                Rotate("ArmLPivot",right,-stride*10);Rotate("ArmRPivot",right,stride*10);
                Rotate("TailPivot",up,stride*8);
            }
        }
        public void Pose(float t,float offset){
            // Use axes from the normalized model root, not the FBX coordinate-system guesses.
            Vector3 right=root.right,up=root.up,forward=root.forward;
            float walk=Mathf.Sin((t*3+offset)*Mathf.PI*2),advance=Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
            float stripe=Mathf.Sin((t*3+offset+.25f)*Mathf.PI*2);
            float strike=Mathf.Sin(Mathf.InverseLerp(.27f,.72f,t)*Mathf.PI);
            float draw=t<.48f?Mathf.SmoothStep(0,1,t/.48f):Mathf.SmoothStep(1,0,(t-.48f)/.52f);
            model.localPosition=modelRest+Vector3.up*(type==0||type==1?Mathf.Abs(walk)*advance*.023f:advance*.008f);
            if(type==3){
                Rotate("LauncherPivot",right,-3+strike*10);
                Rotate("FlagPivot",forward,Mathf.Sin(t*8+offset*7)*7);
                foreach(var wheel in Wheels)Rotate(wheel,right,advance*17);
                return;
            }
            Rotate("ChestPivot",right,type==2?-draw*5:advance*-7);
            Rotate("HeadPivot",up,Mathf.Sin(t*6+offset*5)*4);
            if(type==0){
                Rotate("LegLPivot",right,walk*20*advance);Rotate("LegRPivot",right,-walk*20*advance);
                Rotate("KneeLPivot",right,Mathf.Max(0,-walk)*17*advance);Rotate("KneeRPivot",right,Mathf.Max(0,walk)*17*advance);
                Rotate("ArmRPivot",right,-strike*76+walk*9);Rotate("ArmLPivot",right,-advance*19);
                Rotate("WeaponPivot",up,strike*36);Rotate("ShieldPivot",up,-strike*15);
            }else if(type==1){
                Rotate("MountFrontLPivot",right,walk*27*advance);Rotate("MountFrontRPivot",right,-walk*27*advance);
                Rotate("MountRearLPivot",right,-stripe*24*advance);Rotate("MountRearRPivot",right,stripe*24*advance);
                Rotate("MountHeadPivot",right,stripe*7*advance);Rotate("MountTailPivot",up,walk*12);
                Rotate("ArmRPivot",right,strike*-27);Rotate("WeaponPivot",right,advance*19);
            }else{
                Rotate("ArmLPivot",right,-draw*59);Rotate("ArmRPivot",up,draw*25);Rotate("HandRPivot",right,-draw*49);
                Rotate("WeaponPivot",up,draw*10);Rotate("TailPivot",up,Mathf.Sin(t*6+offset*5)*9);
            }
        }
    }
}
