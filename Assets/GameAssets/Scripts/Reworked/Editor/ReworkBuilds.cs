using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LittleLich.Reworked.Editor
{
    public static class ReworkBuilds
    {
        [MenuItem("Little Lich/Reworked/Build Windows x64")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, Environment.GetEnvironmentVariable("LITTLE_LICH_BUILD_PATH") ?? "Build/Windows/LittleLich.exe");

        [MenuItem("Little Lich/Reworked/Build Web")]
        public static void Web()
            => WebAt(Environment.GetEnvironmentVariable("LITTLE_LICH_BUILD_PATH") ?? "Build/Web");

        public static void WebAt(string path)
        {
            var compression = PlayerSettings.WebGL.compressionFormat;
            bool fallback = PlayerSettings.WebGL.decompressionFallback;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                File.WriteAllText("Temp/rework-web-build.json", JsonUtility.ToJson(new WebStatus { state="building", target="WebGL", path=Path.GetFullPath(path), started=DateTime.UtcNow.ToString("o") },true));
                var report = Build(BuildTarget.WebGL, path);
                if (report.summary.platform != BuildTarget.WebGL) throw new InvalidOperationException("Unexpected build platform: " + report.summary.platform);
                File.WriteAllText("Temp/rework-web-build.json", JsonUtility.ToJson(new WebStatus { state="succeeded", target=report.summary.platform.ToString(), path=Path.GetFullPath(path), errors=(int)report.summary.totalErrors, warnings=(int)report.summary.totalWarnings, bytes=report.summary.totalSize.ToString(), seconds=report.summary.totalTime.TotalSeconds, finished=DateTime.UtcNow.ToString("o") },true));
            }
            catch(Exception error)
            {
                File.WriteAllText("Temp/rework-web-build.json",JsonUtility.ToJson(new WebStatus {state="failed",target="WebGL",path=Path.GetFullPath(path),message=error.ToString()},true));
                throw;
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
            }
        }

        [Serializable]
        sealed class WebStatus
        {
            public string state, target, path, started, finished, bytes, message;
            public int errors, warnings;
            public double seconds;
        }

        static BuildReport Build(BuildTarget target, string defaultPath)
        {
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new InvalidOperationException("The Unity build module is missing for " + target);
            var path = defaultPath;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { RemakeSetup.MenuScene, RemakeSetup.ArenaScene },
                locationPathName = path,
                target = target
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Build {result.summary.result} with {result.summary.totalErrors} errors.");
            return result;
        }
    }
}
