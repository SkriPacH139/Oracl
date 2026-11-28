using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class BureauBuild
{
    private const string Scene = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Bureau/Build Windows")]
    public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Windows-0.3.0/Oracle Bureau.exe");

    [MenuItem("Bureau/Build Android APK")]
    public static void Android()
    {
        bool previousBundleSetting = EditorUserBuildSettings.buildAppBundle;
        try
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Android-0.3.0/OracleBureau.apk");
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = previousBundleSetting;
        }
    }

    private static void Build(BuildTarget target, string relativePath)
    {
        string output = Path.GetFullPath(Path.Combine("Builds", relativePath));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        BuildReport report = BuildPipeline.BuildPlayer(new[] { Scene }, output, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException($"{target}: {report.summary.result}, {report.summary.totalErrors} errors.");
        UnityEngine.Debug.Log($"{target}: {output} · {report.summary.totalSize / (1024 * 1024)} MiB");
    }
}
