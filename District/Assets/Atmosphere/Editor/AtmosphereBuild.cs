using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Zlin.Atmosphere.Lab;

namespace Zlin.Atmosphere.Editor
{
    /// <summary>
    /// Lab scene and stand-alone macOS players for checking the atmosphere module.
    /// Scenes are passed explicitly, so EditorBuildSettings, PlayerSettings and the game's own MacBuild
    /// stay untouched.
    /// </summary>
    public static class AtmosphereBuild
    {
        public const string LabScene = "Assets/Atmosphere/Lab/AtmosphereLab.unity";
        public const string GameScene = "Assets/Scenes/Zlin.unity";

        /// <summary>
        /// The lab: an unmodified District component (the same script as the main scene builds the same city)
        /// plus the atmosphere director, an example listener and the lab runner. The main scene is not opened.
        /// </summary>
        [MenuItem("Zlín/Atmosphere/Create lab scene")]
        public static void CreateLabScene()
        {
            var district = Type.GetType("District, Assembly-CSharp")
                ?? throw new InvalidOperationException("District component not found in Assembly-CSharp");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Zlín • district (lab)").AddComponent(district);
            var atmosphere = new GameObject("Atmosphere");
            atmosphere.AddComponent<AtmosphereDirector>().developerControls = AtmosphereDirector.DeveloperControls.Always;
            atmosphere.AddComponent<AtmosphereListenerExample>();
            new GameObject("Atmosphere lab runner").AddComponent<AtmosphereLabRunner>();
            if (!EditorSceneManager.SaveScene(scene, LabScene)) throw new IOException("Could not save " + LabScene);
            Debug.Log("ATMOSPHERE lab scene written to " + LabScene);
        }

        [MenuItem("Zlín/Atmosphere/Build lab player")]
        public static void BuildLab()
        {
            CreateLabScene();
            Build(new[] { LabScene }, Argument("-atmoOut", "../Build/Zlin-Atmosphere-Lab.app"));
        }

        /// <summary>The main scene with its normal clock. Pass -atmoOff to the player to disable weather.</summary>
        [MenuItem("Zlín/Atmosphere/Build main-scene reference player")]
        public static void BuildReference() =>
            Build(new[] { GameScene }, Argument("-atmoOut", "../Build/Zlin-Atmosphere-Reference.app"));

        static void Build(string[] scenes, string output)
        {
            foreach (var scene in scenes)
                if (!File.Exists(scene)) throw new FileNotFoundException("Missing scene", scene);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception($"Atmosphere build failed: {report.summary.result}, {report.summary.totalErrors} errors");
            Debug.Log($"ATMOSPHERE BUILD {output} {report.summary.totalSize / (1024 * 1024)} MB in {report.summary.totalTime.TotalSeconds:F0} s");
        }

        static string Argument(string name, string fallback)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
        }
    }
}
