using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuild
{
    [MenuItem("Практикум/ЛР 8/Собрать для Windows")]
    public static void BuildWindows() => Build("Windows", BuildTarget.StandaloneWindows64, BuildOptions.None);

    [MenuItem("Практикум/ЛР 8/Собрать для браузера")]
    public static void BuildWeb()
    {
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        Build("WebGL", BuildTarget.WebGL, BuildOptions.None);
    }

    [MenuItem("Практикум/ЛР 8/Собрать с подключением Profiler")]
    public static void BuildDevelopment() =>
        Build("Development", BuildTarget.StandaloneWindows64, BuildOptions.Development | BuildOptions.ConnectWithProfiler);

    private static void Build(string folder, BuildTarget target, BuildOptions options)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        string[] expected = { "Assets/Scenes/Menu.unity", "Assets/Scenes/Track01.unity", "Assets/Scenes/Track02.unity" };
        if (!scenes.SequenceEqual(expected))
            throw new InvalidOperationException("В список сборки входят Menu, Track01 и Track02 в этом порядке.");

        string directory = Path.Combine("Builds", folder);
        Directory.CreateDirectory(directory);
        string path = target == BuildTarget.WebGL ? directory : Path.Combine(directory, "TrainingTrack8.exe");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = path,
            target = target,
            options = options
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Сборка не завершилась. Ошибок: {report.summary.totalErrors}.");

        Debug.Log($"Сборка {target}: {path} ({report.summary.totalSize} байт).");
    }
}
