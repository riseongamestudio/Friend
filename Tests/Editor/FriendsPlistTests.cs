using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Friend.Editor;
using UnityEditor.Build;

namespace RiseOn.Friend.Tests {
    internal sealed class FriendsPlistTests {
        private string path;
        [SetUp] public void Setup() { path = Path.Combine(Path.GetTempPath(), "friends-" + Guid.NewGuid() + ".plist"); File.WriteAllText(path, "<?xml version=\"1.0\"?><plist version=\"1.0\"><dict><key>Other</key><string>Keep</string></dict></plist>"); }
        [TearDown] public void Teardown() { File.Delete(path); }
        [TestCase(null)] [TestCase("")] [TestCase("  ")] public void MissingReasonBlocksBuild(string reason) { Assert.Throws<BuildFailedException>(() => FriendsValidation.Write(path, reason, false)); }
        [TestCase(null)] [TestCase("")] [TestCase(" \t\r\n")]
        public void InvalidApplyPreservesSettingsAndReportsReason(string reason) {
            var before = FriendsSettings.Load()?.appliedReason;
            var error = Assert.Throws<BuildFailedException>(() => FriendsSettingsProvider.Apply(reason));
            Assert.That(error.Message, Does.Contain("friends access reason"));
            Assert.That(FriendsSettings.Load()?.appliedReason, Is.EqualTo(before));
        }
        [Test] public void FailedApplyRetainsDraftAndErrorWhenPageIsReactivated() {
            var provider = new FriendsSettingsProvider();
            const string reason = "Find friends in this game."; provider.Draft = reason;
            provider.Run(() => throw new IOException("The settings asset is read-only."));
            provider.OnActivate("", new UnityEngine.UIElements.VisualElement());
            try {
                Assert.That(provider.Draft, Is.EqualTo(reason));
                Assert.That(provider.Error, Is.EqualTo("The settings asset is read-only."));
                provider.Draft = "Corrected reason"; Assert.That(provider.Error, Is.Null);
            } finally { provider.ClearDraft(); provider.OnDeactivate(); }
        }
        [Test] public void EmptyInitialReasonIsNeutralUntilEditedOrApplyIsAttempted() {
            WithSettings(settings => {
                settings.appliedReason = "";
                var provider = new FriendsSettingsProvider(); provider.OnActivate("", new UnityEngine.UIElements.VisualElement());
                try {
                    Assert.That(provider.Draft, Is.Empty); Assert.That(provider.ShowReasonError, Is.False); Assert.That(provider.Error, Is.Null);
                    Assert.That(FriendsValidation.Issues().Single(issue => issue.Message.Contains("NSGKFriendListUsageDescription")).IsInfo, Is.True);
                    Assert.Throws<BuildFailedException>(() => FriendsValidation.ValidateReason(settings.appliedReason));
                    provider.Draft = "  "; Assert.That(provider.ShowReasonError, Is.True);
                    provider.ClearDraft(); provider.ApplyDraft("");
                    Assert.That(provider.ShowReasonError, Is.True); Assert.That(provider.Error, Does.Contain("friends access reason"));
                } finally { provider.ClearDraft(); provider.OnDeactivate(); }
            });
        }
        [Test] public void SuccessfulApplyReloadsExternalChangesWithoutReportingUnappliedDraft() {
            WithSettings(settings => {
                var provider = new FriendsSettingsProvider(); provider.OnActivate("", new UnityEngine.UIElements.VisualElement());
                try {
                    settings.appliedReason = "Original reason before editing.";
                    provider.Draft = "Find friends in this game."; UnityEditor.Undo.IncrementCurrentGroup(); provider.ApplyDraft(provider.Draft);
                    UnityEditor.Undo.FlushUndoRecordObjects();
                    Assert.That(UnityEditor.Undo.GetCurrentGroupName(), Is.EqualTo(FriendsActions.ApplyReason));
                    Assert.That(provider.Error, Is.Null); Assert.That(provider.Draft, Is.Null); Assert.That(provider.HasUnapplied, Is.False);
                    provider.OnDeactivate();
                    settings.appliedReason = "Changed outside the settings page.";
                    provider.OnActivate("", new UnityEngine.UIElements.VisualElement());
                    Assert.That(provider.Draft, Is.EqualTo(settings.appliedReason)); Assert.That(provider.HasUnapplied, Is.False);
                } finally { provider.ClearDraft(); provider.OnDeactivate(); }
            });
        }
        [Test] public void FailedApplyKeepsEditedReasonUntilRetrySucceeds() {
            WithSettings(settings => {
                var provider = new FriendsSettingsProvider(); provider.Draft = "Find friends in this game.";
                using (File.Open(UnityEditor.AssetDatabase.GetAssetPath(settings), FileMode.Open, FileAccess.Read, FileShare.Read)) {
                    provider.ApplyDraft(provider.Draft);
                    Assert.That(provider.Error, Is.Not.Null); Assert.That(provider.Draft, Is.EqualTo("Find friends in this game."));
                }
                provider.ApplyDraft(provider.Draft);
                Assert.That(provider.Error, Is.Null); Assert.That(provider.Draft, Is.Null); Assert.That(provider.HasUnapplied, Is.False);
            });
        }
        [Test] public void ReasonUndoAndRedoUseTheActionShownOnTheSettingsPage() {
            WithSettings(settings => {
                const string before = "Original reason for Undo.";
                const string after = "Find friends after editing.";
                settings.appliedReason = before;
                UnityEditor.Undo.IncrementCurrentGroup();
                try {
                    FriendsSettingsProvider.Apply(after); UnityEditor.Undo.FlushUndoRecordObjects();
                    Assert.That(UnityEditor.Undo.GetCurrentGroupName(), Is.EqualTo(FriendsActions.ApplyReason));
                    UnityEditor.Undo.PerformUndo(); Assert.That(settings.appliedReason, Is.EqualTo(before));
                    UnityEditor.Undo.PerformRedo(); Assert.That(settings.appliedReason, Is.EqualTo(after));
                } finally { UnityEditor.Undo.ClearUndo(settings); }
            });
        }
        private static void WithSettings(Action<FriendsSettings> action) {
            var settings = FriendsSettings.Load(); var created = settings == null; var before = settings?.appliedReason;
            if (created) { FriendsSettingsProvider.Apply("Original test reason."); settings = FriendsSettings.Load(); }
            try { action(settings); }
            finally {
                if (created) UnityEditor.AssetDatabase.DeleteAsset(UnityEditor.AssetDatabase.GetAssetPath(settings));
                else { settings.appliedReason = before; UnityEditor.EditorUtility.SetDirty(settings); UnityEditor.AssetDatabase.SaveAssetIfDirty(settings); }
            }
        }
        [Test] public void ExactAppliedUnicodeReasonIsExported() { const string reason = "Bạn bè & <team>"; FriendsValidation.Write(path, reason, false); Assert.That(FriendsValidation.Read(path), Is.EqualTo(reason)); Assert.That(File.ReadAllText(path), Does.Contain("Keep")); }
        [Test] public void AppleDoctypeWithoutSubsetStaysValidAcrossRepeatedWrites() {
            const string doctype = "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">";
            File.WriteAllText(path, doctype + "<plist version=\"1.0\"><dict><key>Other</key><string>Keep</string></dict></plist>");
            FriendsValidation.Write(path, "First & friends", false); FriendsValidation.Write(path, "Second", true);
            Assert.That(File.ReadAllText(path), Does.Contain(doctype));
            Assert.That(File.ReadAllText(path), Does.Not.Contain("[]"));
            Assert.That(FriendsValidation.Read(path), Is.EqualTo("Second"));
            Assert.That(File.ReadAllText(path), Does.Contain("Keep"));
        }
        [Test] public void ConflictingKeyBlocksWithoutWriting() { FriendsValidation.Write(path, "External", false); var bytes = File.ReadAllBytes(path); Assert.Throws<BuildFailedException>(() => FriendsValidation.Write(path, "Applied", false)); Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes)); }
        [Test] public void ExplicitSourceSelectionReplacesOnlyFriendsKey() { FriendsValidation.Write(path, "External", false); FriendsValidation.Write(path, "Applied", true); Assert.That(FriendsValidation.Read(path), Is.EqualTo("Applied")); Assert.That(File.ReadAllText(path), Does.Contain("Keep")); }
        [Test] public void FailedExportWritePreservesTheOriginalAndRemovesTemporaryFile() {
            FriendsValidation.Write(path, "Before", false); var bytes = File.ReadAllBytes(path); File.SetAttributes(path, FileAttributes.ReadOnly);
            try { var error = Assert.Catch<Exception>(() => FriendsValidation.Write(path, "After", true)); Assert.That(error, Is.InstanceOf<UnauthorizedAccessException>().Or.InstanceOf<IOException>()); Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes)); Assert.That(Directory.GetFiles(Path.GetDirectoryName(path), Path.GetFileName(path) + ".friends-*"), Is.Empty); }
            finally { File.SetAttributes(path, FileAttributes.Normal); }
        }
        [Test] public void DuplicateKeyIsRejected() { FriendsValidation.Write(path, "A", false); var text = File.ReadAllText(path).Replace("</dict>", "<key>NSGKFriendListUsageDescription</key><string>B</string></dict>"); File.WriteAllText(path, text); Assert.Throws<InvalidOperationException>(() => FriendsValidation.Read(path)); }
    }
}