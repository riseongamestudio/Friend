using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Friend.Editor {
    internal static class LocalAuthoringFiles {
        internal static string Hash(string path) => File.Exists(path) ? Digest(File.ReadAllBytes(path)) : "";
        internal static string Digest(byte[] bytes) { using var sha = SHA256.Create(); return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        internal static FileChange Change(string path, string after = "") => new(path, Hash(path), after, File.Exists(path) ? "update" : "create");
        internal static string State(IEnumerable<string> paths, string authored) => Digest(Encoding.UTF8.GetBytes(authored + "\n" + string.Join("\n", paths.Distinct().OrderBy(path => path, StringComparer.Ordinal).Select(path => path + ":" + Hash(path) + ":" + Hash(path + ".meta") + ":" + Directory.Exists(path)))));
        internal static void RequirePath(string path, bool free = false) {
            if (Directory.Exists(path) || Directory.Exists(path + ".meta") || free && (File.Exists(path) || File.Exists(path + ".meta") || AssetDatabase.LoadMainAssetAtPath(path) != null)) throw new InvalidOperationException("An authoring output path is occupied. Resolve it in the editor.");
            var parent = Path.GetDirectoryName(path);
            while (!string.IsNullOrEmpty(parent)) { if (File.Exists(parent) || Directory.Exists(parent + ".meta")) throw new InvalidOperationException("An authoring parent directory or its metadata is occupied."); parent = Path.GetDirectoryName(parent); }
        }
        internal static List<FileChange> WithMetadata(List<FileChange> changes) {
            foreach (var output in changes.Select(change => change.path).ToArray()) {
                var path = output;
                while (path.StartsWith("Assets/", StringComparison.Ordinal)) {
                    if (!File.Exists(path + ".meta") && !changes.Any(change => change.path == path + ".meta")) changes.Add(Change(path + ".meta"));
                    path = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
                }
            }
            return changes.OrderBy(change => change.path, StringComparer.Ordinal).ToList();
        }
        internal static List<FileChange> Readback(List<FileChange> changes) {
            if (changes.Any(change => !File.Exists(change.path) || !string.IsNullOrEmpty(change.afterHash) && Hash(change.path) != change.afterHash)) throw new IOException("An authoring output was not written as previewed.");
            return changes.Select(change => new FileChange(change.path, change.beforeHash, Hash(change.path), change.operation)).ToList();
        }
    }
}