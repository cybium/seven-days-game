using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace SevenDays.Editor
{
    public static class BuildTools
    {
        private const string SceneFolder = "Assets/SevenDays/Scenes";
        private const string ScenePath = SceneFolder + "/Greybox.unity";
        private const string DefaultApk = "Builds/Android/SevenDays-debug.apk";

        private const string FlatSpikeScenePath = "Assets/Ridehli/Scenes/FlatSpike.unity";
        private const string M1ScenePath = "Assets/Ridehli/Scenes/Flat.unity";
        private const string M1Apk = "Builds/Android/RIDEHLI-m1.apk";
        private const string FlatSpikeApk = "Builds/Android/RIDEHLI-look-spike.apk";

        [MenuItem("Seven Days/Open or Create Greybox")]
        public static void OpenOrCreateGreybox()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            bool existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets/SevenDays", "Scenes");
            Scene scene = existing ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single) :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (UnityEngine.Object.FindFirstObjectByType<global::SevenDays.GameEntry>() != null) return;
            var legacy = UnityEngine.Object.FindFirstObjectByType<global::SevenDays.RoomSlice>();
            GameObject root = legacy == null ? new GameObject("Seven Days") : legacy.gameObject;
            if (legacy != null) UnityEngine.Object.DestroyImmediate(legacy);
            root.AddComponent<global::SevenDays.GameEntry>();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Could not save the greybox at " + ScenePath);
        }

        /// <summary>Default build: the Milestone 1 First Night flat.</summary>
        public static void BuildAndroid()
        {
            RunBuild(() => BuildAndroidOrThrow(M1ScenePath, M1Apk, "com.cybium.ridehli.m1", "RIDEHLI First Night", false));
        }

        /// <summary>
        /// Windows standalone of the same scene, Mono backend, for the in-game smoke run and for
        /// screenshots without a phone. Output: Builds/Windows/RIDEHLI-m2a/RIDEHLI-m2a.exe.
        /// </summary>
        public static void BuildWindows()
        {
            RunBuild(() => BuildWindowsOrThrow(M1ScenePath,
                "Builds/Windows/RIDEHLI-m2a/RIDEHLI-m2a.exe"));
        }

        /// <summary>Legacy greybox build kept for comparison.</summary>
        public static void BuildAndroidGreybox()
        {
            RunBuild(() => BuildAndroidOrThrow(ScenePath, DefaultApk, "com.cybium.sevendays", null, true));
        }

        /// <summary>
        /// Builds only the URP look-spike scene to Builds/Android/RIDEHLI-look-spike.apk under a
        /// separate package id so it can coexist with the greybox diagnostic APK on the test phone.
        /// </summary>
        public static void BuildFlatSpikeAndroid()
        {
            RunBuild(() => BuildAndroidOrThrow(FlatSpikeScenePath, FlatSpikeApk, "com.cybium.ridehli.spike", "RIDEHLI look spike", false));
        }

        static void RunBuild(Action build)
        {
            try
            {
                build();
            }
            catch (Exception failure)
            {
                Debug.LogException(failure);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                    return;
                }
                throw;
            }

            if (Application.isBatchMode)
                EditorApplication.Exit(0);
        }

        private static void BuildAndroidOrThrow(string scenePath, string defaultApkPath, string packageId,
            string productName, bool requireGameEntry)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Install Unity Android Build Support, SDK/NDK Tools and OpenJDK.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Launch Unity batch mode with -buildTarget Android.");

            string apk = ResolveApkPath(defaultApkPath);
            Directory.CreateDirectory(Path.GetDirectoryName(apk));
            if (requireGameEntry)
            {
                OpenOrCreateGreybox();
                if (UnityEngine.Object.FindFirstObjectByType<global::SevenDays.GameEntry>() == null)
                    throw new InvalidOperationException(ScenePath + " must contain an active GameEntry.");
            }
            else if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                throw new InvalidOperationException(scenePath + " is missing. Run Ridehli/FlatSpikeBuilder first.");
            }

            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            bool oldExportProject = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool oldCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            var oldArchitectures = PlayerSettings.Android.targetArchitectures;
            var oldBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            string oldIdentifier = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            bool oldDefaultGraphics = PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android);
            var oldGraphics = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            string oldProductName = PlayerSettings.productName;
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-sevenDaysIncludeEmulatorAbi") >= 0)
                    PlayerSettings.Android.targetArchitectures |= AndroidArchitecture.X86_64;
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, packageId);
                if (!string.IsNullOrEmpty(productName)) PlayerSettings.productName = productName;

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.Android,
                    scenes = new[] { scenePath },
                    locationPathName = apk,
                    options = BuildOptions.Development | BuildOptions.CompressWithLz4
                });
                if (report.summary.result != BuildResult.Succeeded ||
                    !File.Exists(apk) || new FileInfo(apk).Length == 0)
                    throw new InvalidOperationException("Android build " + report.summary.result +
                        "; reported errors: " + report.summary.totalErrors + ". See the Unity build log.");

                Debug.Log("RIDEHLI debug APK: " + apk + " (" + new FileInfo(apk).Length + " bytes)");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = oldExportProject;
                PlayerSettings.Android.useCustomKeystore = oldCustomKeystore;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, oldBackend);
                PlayerSettings.Android.targetArchitectures = oldArchitectures;
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, oldIdentifier);
                PlayerSettings.productName = oldProductName;
                if (oldGraphics.Length > 0) PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, oldGraphics);
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, oldDefaultGraphics);
            }
        }

        private static void BuildWindowsOrThrow(string scenePath, string defaultOutputPath)
        {
            if (BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64) == false)
                throw new InvalidOperationException("Install Windows Build Support (Mono) for this editor.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("Launch Unity batch mode with -buildTarget Win64.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                throw new InvalidOperationException(scenePath + " is missing.");

            string exe = ResolveOutputPath(defaultOutputPath, "-sevenDaysWindowsPath", ".exe");
            Directory.CreateDirectory(Path.GetDirectoryName(exe));
            var oldBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            try
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    target = BuildTarget.StandaloneWindows64,
                    scenes = new[] { scenePath },
                    locationPathName = exe,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded ||
                    !File.Exists(exe) || new FileInfo(exe).Length == 0)
                    throw new InvalidOperationException("Windows build " + report.summary.result +
                        "; reported errors: " + report.summary.totalErrors + ". See the Unity build log.");
                Debug.Log("RIDEHLI Windows player: " + exe + " (" + new FileInfo(exe).Length + " bytes)");
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, oldBackend);
            }
        }

        private static string ResolveApkPath(string defaultApkPath)
        {
            return ResolveOutputPath(defaultApkPath, "-sevenDaysApkPath", ".apk");
        }

        private static string ResolveOutputPath(string defaultPath, string argument, string extension)
        {
            string[] args = Environment.GetCommandLineArgs();
            string value = defaultPath;
            int index = Array.IndexOf(args, argument);
            if (index >= 0)
            {
                if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
                    throw new ArgumentException(argument + " requires an output path.");
                value = args[index + 1];
            }
            if (!string.Equals(Path.GetExtension(value), extension, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Seven Days build output must end in " + extension + ".");
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Application.dataPath), value));
        }
    }
}
