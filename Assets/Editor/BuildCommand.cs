using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using BeastsAndBanners.UI;
namespace BeastsAndBanners.Editor
{
    public static class BuildCommand
    {
        const string ScenePath="Assets/Scenes/Main.unity";
        const string ApkPath="Builds/Android/BeastsAndBanners.apk";
        [MenuItem("Beasts & Banners/Prepare playable scene")]
        public static void PrepareScene(){
            Directory.CreateDirectory("Assets/Scenes");Directory.CreateDirectory("Assets/Resources");AssetDatabase.Refresh();
            // Referenced material keeps the built-in shader in the player even though meshes are generated at runtime.
            const string materialPath="Assets/Resources/RuntimeVillageMaterial.mat";
            if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null){
                Shader shader=Shader.Find("Standard");if(shader==null)throw new InvalidOperationException("Built-in Standard shader missing; use the built-in renderer.");
                AssetDatabase.CreateAsset(new Material(shader),materialPath);
            }
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("BeastsAndBanners").AddComponent<MainGame>();EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        }
        // CI must fail with a non-zero Unity exit if any preflight or player build fails.
        public static void BuildAndroidCI(){
            try{BuildAndroid();}
            catch(Exception error){Debug.LogException(error);EditorApplication.Exit(1);return;}
            EditorApplication.Exit(0);
        }
        // Unity Build Automation pre-export hook: run the same checks and create the
        // same scene/player settings, but leave packaging and signing to Unity Cloud.
        // Do not call BuildPipeline.BuildPlayer or EditorApplication.Exit from this hook.
        public static void PrepareCloudAndroid(){
            CombatRegressionChecks.Run();ArtImportChecks.Run();OnlineContractChecks.Run();PrepareScene();
            ConfigureAndroidPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("Beasts & Banners Android pre-export checks complete.");
        }
        static void ConfigureAndroidPlayer(){
            PlayerSettings.productName="Beasts & Banners";PlayerSettings.companyName="BeastsAndBannersStudio";
            PlayerSettings.applicationIdentifier="com.beastsandbanners.game";PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.Android.forceInternetPermission=true;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel35;
            PlayerSettings.bundleVersion="0.0.1";PlayerSettings.Android.bundleVersionCode=8;EditorUserBuildSettings.buildAppBundle=false;
        }
        [MenuItem("Beasts & Banners/Build Android APK")]
        public static void BuildAndroid(){
            PrepareCloudAndroid();
            Directory.CreateDirectory("Builds/Android");
            if(File.Exists(ApkPath))File.Delete(ApkPath); // Avoid validating a stale artifact after a failed build.
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=ApkPath,target=BuildTarget.Android,options=BuildOptions.None});
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded||!File.Exists(ApkPath)||new FileInfo(ApkPath).Length==0)
                throw new Exception("Android build failed: "+report.summary.result+" / "+report.summary.totalErrors+" errors");
            Debug.Log("APK created: "+ApkPath+" ("+report.summary.totalSize+" bytes)");
        }
    }
}
