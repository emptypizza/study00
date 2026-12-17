using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightOrchard.Editor
{
    public static class BuildOrchard
    {
        public const string Folder="Assets/TheOrange/";
        public const string Scene=Folder+"Scenes/Orchard.unity";
        const string App="com.gghf.theorange";
        public static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));

        [MenuItem("Tools/The Orange/Play Orchard")]
        public static void Open()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!File.Exists(Scene))Setup();
            else EditorSceneManager.OpenScene(Scene);
            EditorApplication.isPlaying=true;
        }

        static Texture2D Import(string file)
        {
            var path=Folder+"Art/"+file+".png";
            var source=(TextureImporter)AssetImporter.GetAtPath(path);
            if(!source)throw new FileNotFoundException("Run node OrangeKit/art.cjs before setup",path);
            source.textureType=TextureImporterType.Default;
            source.npotScale=TextureImporterNPOTScale.None;
            source.maxTextureSize=4096;
            source.mipmapEnabled=false;
            source.textureCompression=TextureImporterCompression.Uncompressed;
            source.wrapMode=TextureWrapMode.Clamp;
            source.filterMode=FilterMode.Bilinear;
            source.alphaIsTransparency=true;
            source.sRGBTexture=true;
            source.isReadable=false;
            source.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void Setup()
        {
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(Folder+"Scenes");
            var atlas=Import("Orchard");
            var icon=Import("AppIcon");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var lens=new GameObject("Orchard Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
            lens.tag="MainCamera";
            lens.transform.position=new Vector3(0,0,-10);
            lens.orthographic=true;
            lens.orthographicSize=7;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color32(247,202,108,255);
            lens.allowMSAA=lens.allowHDR=false;
            var canvas=new GameObject("Orchard",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;
            canvas.worldCamera=lens;
            canvas.planeDistance=3;
            var view=new GameObject("Brick field and fruit basket",typeof(RectTransform),typeof(CanvasRenderer),typeof(OrchardView)).GetComponent<OrchardView>();
            view.transform.SetParent(canvas.transform,false);
            view.rectTransform.anchorMin=Vector2.zero;
            view.rectTransform.anchorMax=Vector2.one;
            view.rectTransform.offsetMin=view.rectTransform.offsetMax=Vector2.zero;
            var game=new GameObject("The Orange",typeof(ChordBox)).AddComponent<OrangeGame>();
            game.lens=lens;
            game.view=view;
            game.soundBox=game.GetComponent<ChordBox>();
            view.atlas=atlas;
            view.catalog=AssetDatabase.LoadAssetAtPath<TextAsset>(Folder+"Art/Sprites.json");
            view.raycastTarget=false;
            view.app=game;
            if(!view.catalog||!EditorSceneManager.SaveScene(scene,Scene))throw new IOException("Incomplete Orchard scene");
            var build=EditorBuildSettings.scenes.Where(x=>x.path!=Scene&&x.path!="Assets/Scenes/SampleScene.unity").ToList();
            build.Insert(0,new EditorBuildSettingsScene(Scene,true));
            EditorBuildSettings.scenes=build.ToArray();
            PlayerSettings.companyName="GGHF";
            PlayerSettings.productName="The Orange";
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{icon},IconKind.Any);
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=450;
            PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.resizableWindow=true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,App);
            UnityEditor.EngineDiagnostics.EngineDiagnosticsSettings.enabled=false;
            PlayerSettings.SplashScreen.show=false;
            AndroidOptions();
            AssetDatabase.SaveAssets();
            Debug.Log($"ORCHARD_SETUP {Application.unityVersion} {QualitySettings.renderPipeline} {Scene} {atlas.width}x{atlas.height}");
        }
        static void AndroidOptions()
        {
            PlayerSettings.bundleVersion="1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,App);
            PlayerSettings.Android.bundleVersionCode=1;
            PlayerSettings.Android.useCustomKeystore=false;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64|AndroidArchitecture.ARMv7;
            PlayerSettings.Android.forceInternetPermission=false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android,Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,ManagedStrippingLevel.Minimal);
        }

        [MenuItem("Tools/The Orange/Build Android APK")]
        public static void Android()
        {
            AndroidOptions();
            EditorUserBuildSettings.buildAppBundle=false;
            Make(BuildTarget.Android,"Artifacts/Candidate/TheOrange.apk");
        }
        [MenuItem("Tools/The Orange/Build Mac")]
        public static void Mac()=>Make(BuildTarget.StandaloneOSX,"Builds/Mac/TheOrange.app");
        [MenuItem("Tools/The Orange/Build Web")]
        public static void Web()
        {
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.dataCaching=false;
            Make(BuildTarget.WebGL,"Builds/Web/TheOrange");
        }
        static void Make(BuildTarget target,string location)
        {
            if(EditorUserBuildSettings.activeBuildTarget!=target)
                throw new InvalidOperationException("Select "+target+" as the active build target.");
            var path=Path.Combine(Root,location);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.SaveAssets();
            var summary=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                target=target,scenes=new[]{Scene},locationPathName=path,options=BuildOptions.None}).summary;
            Debug.Log($"ORCHARD_BUILD {target} {summary.result} bytes={summary.totalSize} errors={summary.totalErrors} warnings={summary.totalWarnings} time={summary.totalTime}");
            if(summary.result!=BuildResult.Succeeded || summary.totalErrors>0)throw new Exception("Failed to build "+target);
        }
    }
}
