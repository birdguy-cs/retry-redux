// re-RETRY-64: project settings + builds. Written for the port (contains no Rovio code).
//
// In the editor:  menu "RETRY Port" > Apply Settings / Build APK / Build Linux (PC) / Build Windows (PC)
// Headless (what build.sh uses):
//   Unity -batchmode -nographics -projectPath <project> -executeMethod RetryPortCli.Setup
//   Unity -batchmode -nographics -projectPath <project> -executeMethod RetryPortCli.Build -retryTarget android|linux|windows
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class RetryPortBuild
{
    [MenuItem("RETRY Port/Apply Settings")]
    public static void ApplySettings()
    {
        // re-RETRY patch 0001: own package + name so it installs alongside the original.
        PlayerSettings.companyName = "Rovio";
        PlayerSettings.productName = "re-RETRY";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.rovio.retry_mod");
        PlayerSettings.bundleVersion = "1.5.0";
        PlayerSettings.Android.bundleVersionCode = 11;

        // 64-bit: IL2CPP + ARM64 (ARMv7 kept for old 32-bit phones).
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

        // Original game: landscape only (the game itself sets 30/60 fps in code, as before).
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true);

        // PC builds: windowed 1280x720, resizable.
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;

        // No telemetry: no hardware stats, crash reports, analytics or performance reporting.
        // (Android builds additionally lose the INTERNET permission, see RetryPortAndroidManifest.)
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        ps.FindProperty("submitAnalytics").boolValue = false;   // "Disable HW Statistics" (no public API)
        ps.ApplyModifiedPropertiesWithoutUndo();
        PlayerSettings.enableCrashReportAPI = false;
        PlayerSettings.Android.forceInternetPermission = false;
        UnityEditor.Analytics.AnalyticsSettings.enabled = false;
        UnityEditor.Analytics.PerformanceReportingSettings.enabled = false;
        UnityEditor.CrashReporting.CrashReportingSettings.enabled = false;

        // Physics: pin options that did not exist in Unity 4 to Unity 4's behaviour, so play feels the same.
        Physics2D.queriesStartInColliders = true;   // Unity 4 raycasts hit the collider they start in
        Physics2D.autoSyncTransforms = true;        // Unity 4 synced moved transforms immediately
        Physics2D.reuseCollisionCallbacks = false;  // Unity 4 made a fresh Collision2D per callback
        Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
        Physics.autoSyncTransforms = true;
        Physics.reuseCollisionCallbacks = false;

        AssetDatabase.SaveAssets();
        Debug.Log("[RetryPort] Settings applied");
    }

    internal static void Build(BuildTarget target, BuildTargetGroup group, string path)
    {
        ApplySettings();
        if (EditorUserBuildSettings.activeBuildTarget != target)
            EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
        EditorUserBuildSettings.buildAppBundle = false;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = scenes, locationPathName = path, target = target, options = BuildOptions.None });
        Debug.Log("[RetryPort] Build result: " + report.summary.result + " -> " + report.summary.outputPath);
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    [MenuItem("RETRY Port/Build APK (Android)")]
    public static void BuildApk() { Build(BuildTarget.Android, BuildTargetGroup.Android, "Build/Android/re-RETRY-arm64.apk"); }
}

public static class RetryPortPcBuild
{
    [MenuItem("RETRY Port/Build Linux (PC)")]
    public static void BuildLinux() { RetryPortBuild.Build(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, "Build/Linux/re-RETRY.x86_64"); }

    [MenuItem("RETRY Port/Build Windows (PC)")]
    public static void BuildWindows() { RetryPortBuild.Build(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, "Build/Windows/re-RETRY.exe"); }
}

// Entry points for build.sh (batch mode).
public static class RetryPortCli
{
    // First import is done by Unity on startup (with -accept-apiupdate); this just stores the settings.
    public static void Setup()
    {
        RetryPortBuild.ApplySettings();
        EditorApplication.Exit(0);
    }

    public static void Build()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-retryTarget");
        string t = i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        switch (t)
        {
            case "android": RetryPortBuild.BuildApk(); break;
            case "linux": RetryPortPcBuild.BuildLinux(); break;
            case "windows": RetryPortPcBuild.BuildWindows(); break;
            default: Debug.LogError("[RetryPort] -retryTarget must be android, linux or windows"); EditorApplication.Exit(2); break;
        }
    }
}

// Android: re-RETRY patch 0002 (debuggable) + remove the INTERNET permission (no network = no telemetry).
class RetryPortAndroidManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 0;
    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string launcher = Path.Combine(Path.GetDirectoryName(unityLibraryPath), "launcher");

        var gradle = Path.Combine(launcher, "build.gradle");
        if (File.Exists(gradle))
        {
            var g = File.ReadAllText(gradle);
            if (!g.Contains("debuggable true")) g = g.Replace("release {", "release {\n            debuggable true");
            File.WriteAllText(gradle, g);
        }

        var manifest = Path.Combine(launcher, "src", "main", "AndroidManifest.xml");
        if (File.Exists(manifest))
        {
            var m = File.ReadAllText(manifest);
            if (!m.Contains("xmlns:tools")) m = m.Replace("<manifest ", "<manifest xmlns:tools=\"http://schemas.android.com/tools\" ");
            const string remove = "<uses-permission android:name=\"android.permission.INTERNET\" tools:node=\"remove\" />";
            if (!m.Contains(remove)) m = m.Replace("</manifest>", "  " + remove + "\n</manifest>");
            File.WriteAllText(manifest, m);
        }
    }
}
