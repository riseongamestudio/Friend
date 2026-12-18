using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace RiseOn.Friends.Tests {
    internal static class FriendsEvidence {
        internal static string Output => Environment.GetCommandLineArgs().SkipWhile(value => value != "-friendsOutput").Skip(1).FirstOrDefault() ?? "Library/FriendsEvidence";
        public static void Compile() {
            try {
                Directory.CreateDirectory(Output);
                foreach (var target in new[] { BuildTarget.Android, BuildTarget.iOS }) {
                    foreach (var debug in new[] { false, true }) {
                        var path = Path.Combine(Output, target.ToString(), debug ? "Tester" : "Final"); Directory.CreateDirectory(path);
                        // Use the Tester symbols emitted by DebugBuild for compile-only evidence.
                        var defines = debug ? new[] { "ODIN_INSPECTOR_4_1", "DEBUG_BUILD_TESTER", "DEBUG_TOOLS", "DEBUG_REQUEST_ADAPTER" } : new[] { "ODIN_INSPECTOR_4_1" };
                        var result = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings { target = target, group = BuildPipeline.GetBuildTargetGroup(target), extraScriptingDefines = defines }, path);
                        var assemblies = result.assemblies?.ToArray() ?? Array.Empty<string>(); File.WriteAllLines(Path.Combine(path, "assemblies.txt"), assemblies);
                        if (!assemblies.Any(value => Path.GetFileName(value) is "RiseOn.Friends.dll")) throw new InvalidOperationException("Missing Friends player assembly for " + target);
                        if (debug && !assemblies.Any(value => Path.GetFileName(value) is "RiseOn.Friends.Debug.dll")) throw new InvalidOperationException("Missing Friends Debug player assembly for " + target);
                        UnityEngine.Debug.Log("FRIENDS_COMPILE_OK " + target + (debug ? " Tester" : " Final"));
                    }
                }
            } catch (Exception error) { UnityEngine.Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}