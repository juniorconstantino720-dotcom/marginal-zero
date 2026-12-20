#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MarginalBuildScript
{
    private const string ScenePath = "Assets/Scenes/Main.unity";
    private const string Output = "build/iOS";
    public const string BundleId = "com.junior9yz.marginalzero";

    public static void BuildIos()
    {
        PlayerSettings.companyName = "Junior9yz";
        PlayerSettings.productName = "Marginal Zero";
        PlayerSettings.SetApplicationIdentifier(
            UnityEditor.Build.NamedBuildTarget.iOS, BundleId);
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;

        string runNumber = Environment.GetEnvironmentVariable("GITHUB_RUN_NUMBER");
        int run;
        if (int.TryParse(runNumber, out run) && run > 0)
        {
            PlayerSettings.bundleVersion = "0.1." + run;
            PlayerSettings.iOS.buildNumber = run.ToString();
        }

        if (!File.Exists(ScenePath))
        {
            Directory.CreateDirectory("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject boot = new GameObject("MarginalZero");
            boot.AddComponent<MarginalBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        if (Directory.Exists(Output)) Directory.Delete(Output, true);
        Directory.CreateDirectory(Output);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Output,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Marginal Zero: iOS build failed: " + report.summary.result);
        if (!Directory.Exists(Path.Combine(Output, "Unity-iPhone.xcodeproj")))
            throw new Exception("Marginal Zero: Xcode project was not generated");
        Debug.Log("Build succeeded!");
    }
}
#endif
