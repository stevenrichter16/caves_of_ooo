using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Installed only in the disposable export. Based on PlayHarnessBuild.Mac.
public static class SimulatorBuild
{
    public static void Mac()
    {
        string id = Environment.GetEnvironmentVariable("SIM_BUNDLE");
        if (id == null || !id.StartsWith("com.cavesofooo.playersim.")) throw new Exception("Missing identity");
        PlayerSettings.companyName = "CavesPlayerSimulator";
        PlayerSettings.productName = Environment.GetEnvironmentVariable("COO_BUILD_PRODUCT");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, id);
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.runInBackground = true;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = false;
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = Environment.GetEnvironmentVariable("COO_BUILD_OUT"),
            target = BuildTarget.StandaloneOSX, options = BuildOptions.None
        });
        var summary = report.summary;
        Debug.Log($"SIM_RESULT {id} {summary.result} errors={summary.totalErrors} warnings={summary.totalWarnings}");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
