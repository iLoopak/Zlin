using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;

public static class MacBuild
{
    [MenuItem("District/Build Mac")]
    public static void Build()
    {
        const string path="Assets/Scenes/Zlin.unity";
        if (!File.Exists(path)) {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("Zlín • district").AddComponent<District>();
            EditorSceneManager.SaveScene(scene,path);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
        PlayerSettings.productName="Zlin";
        PlayerSettings.companyName="Local District";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"cz.localdistrict.zlin");
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;
        PlayerSettings.macRetinaSupport=false;
        PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone,1);
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{path},"../Build/Zlin-Rain.app",BuildTarget.StandaloneOSX,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded) throw new System.Exception("Mac build failed");
    }
}
