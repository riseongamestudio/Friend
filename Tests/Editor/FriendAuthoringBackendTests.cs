using System;
using System.IO;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Core.TestSupport;
using RiseOn.Friend.Editor;
using UnityEditor;

namespace RiseOn.Friend.Tests {
    [Category("UnityRequired")]
    public sealed class FriendAuthoringBackendTests {
        [Test] public void OfficialWriterPersistsExactReasonAndCreateRetainsExistingSettings() {
            var original = FriendSetupBackend.Find();
            if (original && EditorUtility.IsDirty(original)) Assert.Ignore("Keep the user's pending draft untouched; use saved settings for the production-writer fixture.");
            var path = original ? AssetDatabase.GetAssetPath(original) : FriendSetupBackend.SettingsPath;
            var before = original ? EditorJsonUtility.ToJson(original) : null;
            var file = new FileGuard(path);
            var exported = Path.Combine(Path.GetTempPath(), "friend-export-" + Guid.NewGuid().ToString("N") + ".plist");
            File.WriteAllText(exported, "export owned by the game");
            var priorExport = FriendsValidation.Export; SessionState.SetString("RiseOn.Friend.Export", exported);
            try {
                var reason = "Bạn bè 友達 " + Guid.NewGuid().ToString("N");
                var input = ActionInput.Serialize(new FriendReasonInput { reason = reason });
                var plan = IssueService.Preview(FriendSetupAction.ApplyCatalog, input);
                Assert.That(plan.changes.Exists(change => change.path == path), Is.True);
                var result = IssueService.ApplyPlan(plan, plan.revision); Assert.That(result.status, Is.EqualTo("applied"), result.message);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
                var settings = FriendSetupBackend.Find(); Assert.That(settings.appliedReason, Is.EqualTo(reason)); Assert.That(EditorUtility.IsDirty(settings), Is.False);
                foreach (var change in result.changes) Assert.That(change.afterHash, Is.EqualTo(LocalAuthoringFiles.Hash(change.path)), change.path);
                var unchanged = File.ReadAllBytes(path);
                var create = IssueService.Preview(FriendSetupAction.Create, ActionInput.Serialize(new FriendReasonInput { reason = "Do not replace the existing reason" }));
                Assert.That(IssueService.ApplyPlan(create, create.revision).status, Is.EqualTo("noOp")); Assert.That(File.ReadAllBytes(path), Is.EqualTo(unchanged));
                var current = IssueService.Preview(FriendSetupAction.ApplyCatalog, input); Assert.That(IssueService.ApplyPlan(current, current.revision).status, Is.EqualTo("noOp"));
                Assert.That(File.ReadAllText(exported), Is.EqualTo("export owned by the game"));
            } finally {
                SessionState.SetString("RiseOn.Friend.Export", priorExport); File.Delete(exported);
                try { file.Dispose(); }
                finally { if (original) { AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate); var restored = AssetDatabase.LoadAssetAtPath<FriendsSettings>(path); EditorJsonUtility.FromJsonOverwrite(before, restored); EditorUtility.ClearDirty(restored); } }
            }
        }
    }
}