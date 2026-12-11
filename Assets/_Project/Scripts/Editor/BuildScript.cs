using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Roguelite.EditorTools
{
    /// <summary>
    /// Reproducible player builds. Menu: Roguelite > Build. CLI: ./build.sh webgl | mac
    /// </summary>
    public static class BuildScript
    {
        const string ProductName = "Arena";
        public const string WebGLPath = "Builds/WebGL";
        public const string MacPath = "Builds/macOS/" + ProductName + ".app";

        [MenuItem("Roguelite/Build/WebGL (itch.io)")]
        public static void BuildWebGL() => Build(BuildTarget.WebGL, WebGLPath);

        [MenuItem("Roguelite/Build/macOS")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, MacPath);

        public static void BuildWebGLFromCommandLine() => RunAndExit(BuildWebGL);
        public static void BuildMacFromCommandLine() => RunAndExit(BuildMac);

        static void RunAndExit(Action build)
        {
            try { build(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.productName = ProductName;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = false;

            // itch.io serves files without Content-Encoding headers, so let the loader decompress in JS.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
        }

        static void Build(BuildTarget target, string path)
        {
            ConfigurePlayer();
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("No scenes in Build Settings. Run Roguelite > Build Arena Scene first.");

            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            Debug.Log($"[BuildScript] {target}: {summary.result} in {summary.totalTime:mm\\:ss}, " +
                      $"{summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalErrors} errors, {summary.totalWarnings} warnings -> {path}");
            if (summary.result != BuildResult.Succeeded)
                throw new Exception($"Build failed: {summary.result}");
        }
    }
}
