using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RiseOn.Core.Editor;
using RiseOn.Friend.Editor;

namespace RiseOn.Friend.Tests {
    public sealed class FriendSetupActionTests {
        sealed class Backend : IFriendSetupBackend {
            internal string revision = "project-before", state = "authoring-before";
            internal bool playing, changeDuringPreview;
            internal int writes;
            internal Exception failure;
            internal List<FileChange> changes = new() { new FileChange("Assets/RiseOn/Friend/Generated/Friend.g.cs", "old", "new", "update") };
            public string Revision => revision;
            public string State => state;
            public bool Playing => playing;
            public List<FileChange> Preview(string id, string reason) { if (changeDuringPreview) state += "changed"; return changes.Select(change => new FileChange(change.path, change.beforeHash, change.afterHash, change.operation)).ToList(); }
            public void Apply(string id, string reason) { writes++; if (failure != null) throw failure; }
            public List<FileChange> Readback(List<FileChange> entries) => entries;
        }

        [TestCase(FriendSetupAction.Create)] [TestCase(FriendSetupAction.Validate)] [TestCase(FriendSetupAction.PreviewCatalog)] [TestCase(FriendSetupAction.ApplyCatalog)]
        public void DiscoveryRegistersTypedHeadlessActions(string id) {
            Assert.That(ProviderRegistry.TryGetAction(id, out var action), Is.True);
            Assert.That(action, Is.InstanceOf<ITypedCoreAction>());
            Assert.That(action.Descriptor.headless, Is.True);
            Assert.That(action.Descriptor.requiresRequestId, Is.EqualTo(id is FriendSetupAction.Create or FriendSetupAction.ApplyCatalog));
        }

        [Test] public void PreviewIsReadOnlyAndApplyDelegatesOnce() {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}");
            var result = action.Apply(plan, plan.revision);
            Assert.That(result.status, Is.EqualTo("applied")); Assert.That(result.changed, Is.True); Assert.That(backend.writes, Is.EqualTo(1));
        }
        [Test] public void ValidateDoesNotWrite() {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.Validate, backend); var result = action.Apply(action.Preview("{}"), backend.revision);
            Assert.That(result.status, Is.EqualTo("previewed")); Assert.That(result.changed, Is.False); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void CurrentOutputsReturnNoOp() {
            var backend = new Backend { changes = new List<FileChange>() }; var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}");
            var result = action.Apply(plan, plan.revision); Assert.That(result.status, Is.EqualTo("noOp")); Assert.That(backend.writes, Is.Zero);
        }
        [TestCase("revision")] [TestCase("state")] [TestCase("output")]
        public void StalePlansCannotWrite(string edit) {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}");
            if (edit == "revision") backend.revision = "changed"; if (edit == "state") backend.state = "changed"; if (edit == "output") backend.changes[0].beforeHash = "edited";
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan")); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void SafetyErrorsAreSanitized() {
            var backend = new Backend { failure = new InvalidOperationException("PRIVATE") }; var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend);
            var result = action.Apply(action.Preview("{\"reason\":\"Test reason\"}"), backend.revision); Assert.That(result.status, Is.EqualTo("needsInput")); StringAssert.DoesNotContain("PRIVATE", result.message);
            backend.failure = new IOException("PRIVATE PATH"); result = action.Apply(action.Preview("{\"reason\":\"Test reason\"}"), backend.revision); Assert.That(result.status, Is.EqualTo("writeFailed")); StringAssert.DoesNotContain("PRIVATE", result.message);
        }

        [TestCase(FriendSetupAction.Create)] [TestCase(FriendSetupAction.ApplyCatalog)]
        public void PlayModeCannotWrite(string id) {
            var backend = new Backend { playing = true }; var action = new FriendSetupAction(id, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}");
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("unsupportedMode")); Assert.That(backend.writes, Is.Zero);
        }
        [TestCase("[]")] [TestCase("null")] [TestCase("{\"extra\":1}")] [TestCase("{} trailing")]
        public void InvalidInputCannotPreview(string input) {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend);
            Assert.Throws<ArgumentException>(() => action.Preview(input)); Assert.That(backend.writes, Is.Zero);
        }
        [TestCase("reason")] [TestCase("action")] [TestCase("input")] [TestCase("changes")] [TestCase("hash")] [TestCase("operation")] [TestCase("preparation")]
        public void ForgedPlansCannotWrite(string edit) {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}");
            if (edit == "reason") plan.inputJson = "{\"reason\":\"A different valid reason\"}";
            if (edit == "action") plan.actionId = FriendSetupAction.Create;
            if (edit == "input") plan.inputJson = "{\"extra\":true}";
            if (edit == "changes") plan.changes.Clear();
            if (edit == "hash") plan.changes[0].afterHash = "forged";
            if (edit == "operation") plan.changes[0].operation = "delete";
            if (edit == "preparation") plan.preparationJson = "";
            Assert.That(action.Apply(plan, plan.revision).changed, Is.False); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void PreviewRejectsConcurrentAuthoringChanges() {
            var backend = new Backend { changeDuringPreview = true }; var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend);
            Assert.Throws<InvalidOperationException>(() => action.Preview("{\"reason\":\"Test reason\"}")); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void RevalidationRejectsConcurrentAuthoringChanges() {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}"); backend.changeDuringPreview = true;
            Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("stalePlan")); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void ReasonAssetDoesNotRequireRecompile() {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend); var plan = action.Preview("{\"reason\":\"Test reason\"}");
            Assert.That(plan.requiresRecompile, Is.False); Assert.That(action.Apply(plan, plan.revision).requiresRecompile, Is.False);
        }
        [Test] public void JsonRoundTripKeepsUnknownHashEmptyAndPlanApplicable() {
            var backend = new Backend(); backend.changes[0].afterHash = "";
            var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend);
            var plan = UnityEngine.JsonUtility.FromJson<ActionPlan>(UnityEngine.JsonUtility.ToJson(action.Preview("{\"reason\":\"Test reason\"}")));
            Assert.That(plan.changes[0].afterHash, Is.EqualTo("")); Assert.That(action.Apply(plan, plan.revision).status, Is.EqualTo("applied"));
        }

        [TestCase("{}")] [TestCase("{\"reason\":5}")] [TestCase("{\"reason\":null}")] [TestCase("{\"reason\":\"\"}")] [TestCase("{\"reason\":\"  \"}")]
        [TestCase("{\"reason\":\"one\",\"reason\":\"two\"}")] [TestCase("{\"Reason\":\"game reason\"}")]
        public void MissingInvalidDuplicateOrCoercedReasonCannotPreview(string input) {
            var backend = new Backend(); var action = new FriendSetupAction(FriendSetupAction.ApplyCatalog, backend);
            Assert.Throws<ArgumentException>(() => action.Preview(input)); Assert.That(backend.writes, Is.Zero);
        }
        [Test] public void TypedReasonPreservesExactLocalizedText() {
            Assert.That(FriendSetupAction.ReadReason(FriendSetupAction.ApplyCatalog, "{\"reason\":\"Bạn bè\\n友達\"}"), Is.EqualTo("Bạn bè\n友達"));
        }
        [Test] public void TypedSchemaMarksReasonRequired() {
            StringAssert.Contains("\"required\":true", ActionInput.Schema<FriendReasonInput>());
        }
    }
}