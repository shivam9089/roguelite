using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Roguelite.Tests
{
    /// <summary>Renders camera + UI Toolkit into one RenderTexture and saves PNGs. Works in batch mode.</summary>
    public static class CaptureUtil
    {
        static RenderTexture target;
        static Texture2D readback;

        /// <summary>Call right after a scene loads: switching panels mid-game, with labels changing, scrambles text.</summary>
        public static void RouteToTexture(int width, int height)
        {
#if UNITY_EDITOR
            UnityEditor.ShaderUtil.allowAsyncCompilation = false; // avoid placeholder shaders in captures
#endif
            target = new RenderTexture(width, height, 24);
            readback = new Texture2D(width, height, TextureFormat.RGB24, false);
            Camera.main.targetTexture = target;
            foreach (var doc in Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None))
            {
                var settings = Object.Instantiate(doc.panelSettings); // copy so the asset isn't modified
                settings.targetTexture = target;
                settings.clearColor = false;
                doc.panelSettings = settings;
            }
        }

        /// <summary>Saves what is currently in the texture. Batch mode never fires WaitForEndOfFrame, so call after a yield.</summary>
        public static void Save(string path)
        {
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, readback.EncodeToPNG());
        }
    }
}
