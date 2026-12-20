using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Friend.Editor {
    internal sealed class FriendSetupBackend : IFriendSetupBackend {
        internal const string SettingsPath = "Assets/RiseOn/Friend/Resources/RiseOnFriendsSettings.asset";
        public string Revision => RiseOn.Core.Editor.Revision.Current();
        public string State => AuthoringState();
        public bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
        internal static string AuthoringState() {
            var settings = Find(); var path = settings ? AssetDatabase.GetAssetPath(settings) : SettingsPath;
            return LocalAuthoringFiles.State(new[] { SettingsPath, path }, EditorApplication.isPlayingOrWillChangePlaymode + "\n" + (settings ? EditorJsonUtility.ToJson(settings) + ":" + EditorUtility.IsDirty(settings) : "absent"));
        }
        internal static FriendsSettings Find() {
            var paths = AssetFindUtility.Paths("t:FriendsSettings").Distinct().ToArray();
            if (paths.Length > 1) throw new InvalidOperationException("Keep one project-owned Friend settings asset.");
            var settings = FriendsSettings.Load();
            if (paths.Length == 0 && !settings) return null;
            if (paths.Length != 1 || !settings || AssetDatabase.GetAssetPath(settings) != paths[0] || !paths[0].StartsWith("Assets/", StringComparison.Ordinal)
                || !paths[0].Contains("/Resources/") || Path.GetFileName(paths[0]) != "RiseOnFriendsSettings.asset" || !File.Exists(paths[0]) || !File.Exists(paths[0] + ".meta"))
                throw new InvalidOperationException("Restore one persistent project-owned Resources Friend settings asset before using headless authoring.");
            return settings;
        }
        public List<FileChange> Preview(string id, string reason) {
            if (id is not (FriendSetupAction.Create or FriendSetupAction.Validate or FriendSetupAction.PreviewCatalog or FriendSetupAction.ApplyCatalog)) throw new InvalidOperationException("Unknown Friend authoring action.");
            var settings = Find();
            if (id == FriendSetupAction.Validate) {
                if (!settings || string.IsNullOrWhiteSpace(settings.appliedReason)) throw new InvalidOperationException("Use " + FriendsActions.ApplyReason + " with a game-specific reason before validating it.");
                return new List<FileChange>();
            }
            ValidateReason(reason);
            if (id == FriendSetupAction.Create && settings) return new List<FileChange>();
            var path = settings ? AssetDatabase.GetAssetPath(settings) : SettingsPath;
            LocalAuthoringFiles.RequirePath(path, !settings);
            if (settings && settings.appliedReason == reason && !EditorUtility.IsDirty(settings)) return new List<FileChange>();
            return LocalAuthoringFiles.WithMetadata(new List<FileChange> { LocalAuthoringFiles.Change(path) });
        }
        public void Apply(string id, string reason) {
            IssueService.RequireMutation();
            if (Playing || id is not (FriendSetupAction.Create or FriendSetupAction.ApplyCatalog)) throw new InvalidOperationException("Only explicit Friend mutation actions outside Play mode can write.");
            ValidateReason(reason); var settings = Find();
            if (id == FriendSetupAction.Create && settings) return;
            var path = settings ? AssetDatabase.GetAssetPath(settings) : SettingsPath;
            LocalAuthoringFiles.RequirePath(path, !settings);
            if (settings && settings.appliedReason == reason && !EditorUtility.IsDirty(settings)) return;
            FriendsSettingsProvider.Apply(reason);
            settings = Find() ?? throw new IOException("The Friend settings were not created.");
            EditorUtility.SetDirty(settings); AssetDatabase.SaveAssetIfDirty(settings);
        }
        internal static void ValidateReason(string reason) {
            try { FriendsValidation.ValidateReason(reason); }
            catch (UnityEditor.Build.BuildFailedException) { throw new InvalidOperationException("A nonempty game-specific Friend access reason is required."); }
        }
        public List<FileChange> Readback(List<FileChange> changes) => LocalAuthoringFiles.Readback(changes);
    }
}