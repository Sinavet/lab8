using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuild
{
    [MenuItem("Практикум/ЛР 8/Собрать для Windows")]
    public static void BuildWindows() => Build("Windows", BuildOptions.None);

    [MenuItem("Практикум/ЛР 8/Собрать с подключением Profiler")]
    public static void BuildDevelopment() =>
        Build("Development", BuildOptions.Development | BuildOptions.ConnectWithProfiler);

    private static void Build(string folder, BuildOptions options)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        string[] expected = { "Assets/Scenes/Menu.unity", "Assets/Scenes/Track01.unity", "Assets/Scenes/Track02.unity" };
        if (!scenes.SequenceEqual(expected))
            throw new InvalidOperationException("В список сборки входят Menu, Track01 и Track02 в этом порядке.");

        string path = Path.Combine("Builds", folder, "TrainingTrack8.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = path,
            target = BuildTarget.StandaloneWindows64,
            options = options
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Сборка не завершилась. Ошибок: {report.summary.totalErrors}.");

        Debug.Log($"Сборка Windows x86_64: {path} ({report.summary.totalSize} байт).");
    }
}
