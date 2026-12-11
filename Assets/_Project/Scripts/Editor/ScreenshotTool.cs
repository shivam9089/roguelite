using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Roguelite.EditorTools
{
    /// <summary>Renders the main camera of the arena scene to Screenshots/arena.png (works in batch mode).</summary>
    public static class ScreenshotTool
    {
        [MenuItem("Roguelite/Capture Arena Screenshot")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ArenaBuilder.ScenePath);
            var cam = Camera.main;
            bool previousAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false; // otherwise batch-mode renders use placeholder shaders
            const int width = 1280, height = 720;
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;
            cam.Render(); // first render triggers shader compilation
            cam.Render();
            ShaderUtil.allowAsyncCompilation = previousAsync;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;

            Directory.CreateDirectory("Screenshots");
            File.WriteAllBytes("Screenshots/arena.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Debug.Log("[ScreenshotTool] Saved Screenshots/arena.png");
        }

        public static void CaptureFromCommandLine()
        {
            Capture();
            EditorApplication.Exit(0);
        }
    }
}
