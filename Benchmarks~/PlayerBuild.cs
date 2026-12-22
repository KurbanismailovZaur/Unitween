using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PlayerBuild
{
    public static void Build() => BuildPlayer(false);
    public static void BuildMemory() => BuildPlayer(true);

    private static void BuildPlayer(bool memory)
    {
        if (!Application.isBatchMode || !System.IO.File.Exists("Assets/UnitweenBenchmark.cs"))
            throw new InvalidOperationException("Run the benchmark in a disposable project.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/UnitweenBenchmark.generated.unity");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.runInBackground = true;
        PlayerSettings.productName = "Unitween Bench";
        PlayerSettings.companyName = "Codomaster";
        var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            target = BuildTarget.StandaloneWindows64,
            locationPathName = (memory ? "Memory" : "Build") + "/UnitweenBench.exe",
            scenes = new[] { "Assets/UnitweenBenchmark.generated.unity" },
            options = memory ? BuildOptions.Development : BuildOptions.None
        });
        if (result.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException(result.summary.result.ToString());
    }
}
