using System;
using UnityEditor;
using UnityEngine;
namespace BeastsAndBanners.Editor
{
    public sealed class OriginalModelImporter:AssetPostprocessor
    {
        void OnPreprocessModel(){
            if(!assetPath.StartsWith("Assets/Resources/Models/"))return;
            var model=(ModelImporter)assetImporter;
            model.importAnimation=false;model.importCameras=false;model.importLights=false;
            model.addCollider=false;model.isReadable=false;model.optimizeGameObjects=false;model.preserveHierarchy=true;model.meshCompression=ModelImporterMeshCompression.Low;
        }
    }
    public static class ArtImportChecks
    {
        [MenuItem("Beasts & Banners/Check imported models")]
        public static void Run(){
            for(int rank=0;rank<=5;rank++){
                var high=Validate(rank,false);var low=Validate(rank,true);
                if(low>=high||low>18000||high>48000)throw new Exception("Wolf "+rank+" mesh budget invalid: "+high+" / "+low);
            }
            foreach(var name in new[]{"TownHall","Barracks","Farm","LumberMill","Forge","Academy","Hospital","Quarry","PineA","PineB","MossRock"})ValidateCity(name);
            foreach(var unit in new[]{"Infantry","Cavalry","Archers","Siege"})ValidateTroop(unit);
            foreach(var name in new[]{"RealmKeep","TerritoryOutpost"})ValidateCity(name,"Realm");
            Debug.Log("All six authored Wolf ranks and city LODs, eight buildings, vegetation, four troop classes and realm landmarks imported with required pivots.");
        }
        static void ValidateTroop(string name){
            string path="Assets/Resources/Models/Troops/"+name+".fbx";
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(model==null)throw new Exception("Missing authored troop "+path);
            var nodes=new System.Collections.Generic.HashSet<string>();
            foreach(var node in model.GetComponentsInChildren<Transform>(true))nodes.Add(node.name);
            var required=new System.Collections.Generic.List<string>{"GroundAnchor","UpAnchor","FrontAnchor"};
            if(name=="Siege")required.AddRange(new[]{"LauncherPivot","BoltPivot","FrontLWheelPivot","FrontRWheelPivot","RearLWheelPivot","RearRWheelPivot","ProjectileAnchor"});
            else{
                required.AddRange(new[]{"ChestPivot","HeadPivot","LegLPivot","LegRPivot","KneeLPivot","KneeRPivot","ArmLPivot","ArmRPivot","WeaponPivot"});
                if(name=="Archers")required.AddRange(new[]{"ProjectileAnchor","TailPivot"});
                if(name=="Cavalry")required.AddRange(new[]{"MountPivot","MountHeadPivot","MountFrontLPivot","MountFrontRPivot","MountRearLPivot","MountRearRPivot"});
            }
            foreach(var anchor in required)if(!nodes.Contains(anchor))throw new Exception("Missing troop joint "+anchor+" in "+path);
            long tris=0;bool banner=false;
            foreach(var f in model.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh!=null)
                for(int i=0;i<f.sharedMesh.subMeshCount;i++)tris+=(long)f.sharedMesh.GetIndexCount(i)/3;
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))foreach(var mat in r.sharedMaterials)
                if(mat!=null&&mat.name.Contains("Banner"))banner=true;
            if(tris<500||tris>6500||!banner)throw new Exception("Invalid troop geometry or faction material: "+path+" / "+tris);
        }
        static void ValidateCity(string name,string group="City"){
            string path="Assets/Resources/Models/"+group+"/"+name+".fbx";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null)throw new Exception("Missing authored asset "+path);
            var nodes=asset.GetComponentsInChildren<Transform>(true);
            foreach(string anchor in new[]{"GroundAnchor","UpAnchor","FrontAnchor"}){
                bool found=false;foreach(var node in nodes)if(node.name==anchor){found=true;break;}if(!found)throw new Exception("Missing "+anchor+" in "+path);
            }
            long triangles=0;foreach(var f in asset.GetComponentsInChildren<MeshFilter>(true)){
                if(f.sharedMesh==null)continue;for(int i=0;i<f.sharedMesh.subMeshCount;i++)triangles+=(long)f.sharedMesh.GetIndexCount(i)/3;
            }
            int maximum=group=="Realm"?4500:name=="TownHall"?32000:name.StartsWith("Pine")?1200:name=="MossRock"?400:13000;
            if(triangles<20||triangles>maximum)throw new Exception("City mesh budget invalid: "+name+" / "+triangles);
        }
        static long Validate(int rank,bool lod){
            string path="Assets/Resources/Models/Wolf/Wolf_"+rank+(lod?"_LOD":"")+".fbx";
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(asset==null)throw new Exception("Missing authored model: "+path);
            var nodes=asset.GetComponentsInChildren<Transform>(true);
            foreach(string pivot in new[]{"HeadPivot","ChestPivot","HipsPivot","TailPivot","ArmLPivot","ArmRPivot","SwordPivot"}){
                bool found=false;foreach(var n in nodes)if(n.name==pivot){found=true;break;}if(!found)throw new Exception("Missing "+pivot+" in "+path);
            }
            long triangles=0;bool accent=false;
            foreach(var f in asset.GetComponentsInChildren<MeshFilter>(true)){
                var mesh=f.sharedMesh;if(mesh==null)continue;
                for(int sub=0;sub<mesh.subMeshCount;sub++)triangles+=(long)mesh.GetIndexCount(sub)/3;
            }
            foreach(var renderer in asset.GetComponentsInChildren<Renderer>(true))
                foreach(var material in renderer.sharedMaterials)if(material!=null&&(material.name.Contains("AccentGem")||material.name.Contains("AccentRune")))accent=true;
            if(triangles<1000)throw new Exception("Authored geometry missing from "+path);
            if(rank>0&&!accent)throw new Exception("Element material missing from "+path);
            return triangles;
        }
    }
}
