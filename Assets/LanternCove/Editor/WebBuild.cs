using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LanternCove.EditorTools
{
    /// Lantern Cove ▸ Build for CrazyGames: a compressed WebGL release build of the Cove scene into
    /// <project>/Builds/CrazyGames (upload every file in that folder), with a size report beside it
    /// checked against the portal's limits (initial download ≤ 50 MB, ≤ 1500 files).
    public static class WebBuild
    {
        public const string OutDir = "Builds/CrazyGames";
        public const string ReportPath = "Builds/CrazyGames_report.txt";

        [MenuItem("Lantern Cove/Build for CrazyGames")]
        public static void Build()
        {
            Directory.CreateDirectory("Builds");
            File.WriteAllText(ReportPath, "building…\n");
            PlayerSettings.WebGL.template = "PROJECT:LanternCove";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = false;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/LanternCove/Scenes/Cove.unity" },
                locationPathName = OutDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,      // release: development builds are not compressed and won't run there
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            var sb = new StringBuilder();
            sb.AppendLine($"result: {s.result}");
            sb.AppendLine($"time: {s.totalTime}");
            sb.AppendLine($"errors: {s.totalErrors}  warnings: {s.totalWarnings}");
            if (s.result == BuildResult.Succeeded && Directory.Exists(OutDir))
            {
                var files = Directory.GetFiles(OutDir, "*", SearchOption.AllDirectories);
                long total = files.Sum(f => new FileInfo(f).Length);
                sb.AppendLine($"files: {files.Length} (limit 1500)");
                sb.AppendLine($"total: {total / 1048576.0:0.0} MB (limit 50 MB initial download)");
                foreach (var f in files.OrderByDescending(f => new FileInfo(f).Length))
                    sb.AppendLine($"  {new FileInfo(f).Length / 1048576.0,7:0.00} MB  {f.Substring(OutDir.Length + 1)}");
            }
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception) sb.AppendLine("ERROR: " + m.content.Split('\n')[0]);
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log("Lantern Cove web build: " + s.result);
        }
    }
}
