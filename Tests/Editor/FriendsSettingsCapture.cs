using System;
using System.IO;
using System.Reflection;
using RiseOn.Friend.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Tests {
    internal sealed class FriendsSettingsCapture : EditorWindow {
        private FriendsSettingsProvider provider;
        private static FriendsSettingsCapture window;
        private static double next;
        private static int index;
        private static readonly int[] widths = { 300, 360 };
        public static void Run() {
            try {
                Directory.CreateDirectory(FriendsEvidence.Output); window = CreateInstance<FriendsSettingsCapture>(); window.provider = new FriendsSettingsProvider(); window.titleContent = new GUIContent("Friend settings evidence");
                window.position = new Rect(-20000, -20000, widths[0], 1400); window.ShowUtility(); window.Repaint(); next = EditorApplication.timeSinceStartup + 3; index = 0; EditorApplication.update += Tick;
            } catch (Exception error) { UnityEngine.Debug.LogException(error); EditorApplication.Exit(1); }
        }
        private void OnGUI() { GUILayout.BeginArea(new Rect(0, 0, widths[index], 1400)); try { provider?.OnGUI(""); } finally { GUILayout.EndArea(); } }
        private static void Tick() {
            if (EditorApplication.timeSinceStartup < next) return;
            try {
                // Editor-only capture of Unity's backing view; hidden-desktop screen reads have no compositor.
                var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var parent = typeof(EditorWindow).GetField("m_Parent", flags).GetValue(window);
                var view = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIView"); view.GetMethod("RepaintImmediately", flags).Invoke(parent, null);
                var rect = (Rect)parent.GetType().GetProperty("position", flags).GetValue(parent);
                var width = widths[index]; var height = 1400;
                var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32); var old = RenderTexture.active; var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try {
                    view.GetMethod("GrabPixels", flags).Invoke(parent, new object[] { target, new Rect(0, 0, width, height) }); RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
                    var pixels = texture.GetPixels32(); var flipped = new Color32[pixels.Length]; for (var row = 0; row < height; row++) Array.Copy(pixels, row * width, flipped, (height - row - 1) * width, width);
                    texture.SetPixels32(flipped); texture.Apply(); File.WriteAllBytes(Path.Combine(FriendsEvidence.Output, "settings-" + widths[index] + ".png"), texture.EncodeToPNG());
                } finally { RenderTexture.active = old; RenderTexture.ReleaseTemporary(target); DestroyImmediate(texture); }
                index++;
                if (index == widths.Length) { EditorApplication.update -= Tick; window.provider.OnDeactivate(); window.Close(); EditorApplication.Exit(0); return; }
                window.position = new Rect(-20000, -20000, widths[index], 1400); window.Repaint(); next = EditorApplication.timeSinceStartup + 2;
            } catch (Exception error) { EditorApplication.update -= Tick; UnityEngine.Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}