using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class CodexCandidateBuild
{
    [Serializable] public class Message { public string type; public string content; }
    [Serializable] public class Report
    {
        public string project, commit, result, output;
        public int errors, warnings;
        public long bytes;
        public double seconds;
        public Message[] messages;
    }
    public static void Run()
    {
        const string expected = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
        const string output = "/Users/steven/coo-verification/builds/mac-loaded-sled-audit-20261201/CavesOfOoo.app";
        const string receipt = "/Users/steven/coo-verification/builds/mac-loaded-sled-audit-20261201/build-report.json";
        if (Application.dataPath != expected || !Application.isBatchMode || Directory.Exists(output))
            throw new InvalidOperationException("Refusing wrong build project, mode or existing package");
        CodexSledFixture.Run();
        PlayerSettings.SetArchitecture(BuildTargetGroup.Standalone, 2);
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/Main/SampleScene.unity" },
            target = BuildTarget.StandaloneOSX,
            locationPathName = output,
            options = BuildOptions.DetailedBuildReport
        });
        var summary = result.summary;
        var report = new Report {
            project = Application.dataPath,
            commit = "da5bb15ca51bea00df90662a5152646aa8cbe8f6",
            result = summary.result.ToString(), output = output,
            errors = (int)summary.totalErrors, warnings = (int)summary.totalWarnings,
            bytes = (long)summary.totalSize, seconds = summary.totalTime.TotalSeconds,
            messages = result.steps.SelectMany(s => s.messages).Select(m => new Message { type = m.type.ToString(), content = m.content }).ToArray()
        };
        File.WriteAllText(receipt, JsonUtility.ToJson(report, true));
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 2);
    }



}
