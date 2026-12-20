using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Friend.Editor;

namespace RiseOn.Friend.Tests {
    public sealed class HeadlessFileSafetyTests {
        [Test] public void OccupiedSettingsAndOrphanMetadataAreNeverReplaced() {
            var folder = Path.Combine(Path.GetTempPath(), "riseon-authoring-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, "settings.asset");
            try {
                File.WriteAllText(path, "user settings"); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(path, true));
                Assert.That(File.ReadAllText(path), Is.EqualTo("user settings"));
                File.Delete(path); File.WriteAllText(path + ".meta", "user guid"); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(path, true));
                Assert.That(File.ReadAllText(path + ".meta"), Is.EqualTo("user guid"));
                File.Delete(path + ".meta"); Directory.CreateDirectory(path); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(path, true)); Directory.Delete(path);
                File.WriteAllText(path, "parent file"); Assert.Throws<InvalidOperationException>(() => LocalAuthoringFiles.RequirePath(Path.Combine(path, "child.asset")));
            } finally { if (File.Exists(path)) File.Delete(path); if (File.Exists(path + ".meta")) File.Delete(path + ".meta"); Directory.Delete(folder); }
        }
        [Test] public void ProductionReadbackChecksEveryPredictedHashAndMissingOutput() {
            var path = Path.Combine(Path.GetTempPath(), "riseon-readback-" + Guid.NewGuid().ToString("N") + ".txt");
            try {
                File.WriteAllText(path, "actual output"); var entries = new List<FileChange> { new(path, "before", "", "create") };
                var actual = LocalAuthoringFiles.Readback(entries); Assert.That(actual[0].afterHash, Is.EqualTo(LocalAuthoringFiles.Hash(path))); Assert.That(actual[0].beforeHash, Is.EqualTo("before")); Assert.That(entries[0].afterHash, Is.Empty);
                entries[0].afterHash = new string('0', 64); Assert.Throws<IOException>(() => LocalAuthoringFiles.Readback(entries));
                File.Delete(path); entries[0].afterHash = ""; Assert.Throws<IOException>(() => LocalAuthoringFiles.Readback(entries));
            } finally { if (File.Exists(path)) File.Delete(path); }
        }
        [TestCase(FriendSetupAction.Create)] [TestCase(FriendSetupAction.ApplyCatalog)] [TestCase(FriendSetupAction.Validate)] [TestCase(FriendSetupAction.PreviewCatalog)]
        public void ProductionBackendRequiresCoreMutationScope(string id) => Assert.Throws<InvalidOperationException>(() => new FriendSetupBackend().Apply(id, "a game-specific reason"));
    }
}