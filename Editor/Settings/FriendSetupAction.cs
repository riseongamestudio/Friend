using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RiseOn.Core.Editor;

namespace RiseOn.Friend.Editor {
    /// <summary>Headless Friend authoring actions. They inspect or write project assets only and never load friends, prompt consent or access accounts.</summary>
    internal sealed class FriendSetupAction : ICoreAction {
        internal const string Create = "friend.settings.create";
        internal const string Validate = "friend.settings.validate";
        internal const string PreviewCatalog = "friend.settings.preview";
        internal const string ApplyCatalog = "friend.settings.apply";

        readonly IFriendSetupBackend backend;
        public ActionDescriptor Descriptor { get; }

        internal FriendSetupAction(string id) : this(id, new FriendSetupBackend()) { }
        internal FriendSetupAction(string id, IFriendSetupBackend backend) {
            if (id is not (Create or Validate or PreviewCatalog or ApplyCatalog)) throw new ArgumentException("Unknown Friend setup action.", nameof(id));
            this.backend = backend ?? throw new ArgumentNullException(nameof(backend));
            Descriptor = new ActionDescriptor {
                id = id,
                kind = id is Validate or PreviewCatalog ? ActionKind.Edit : ActionKind.Mutation,
                headless = true,
                requiresRequestId = id is Create or ApplyCatalog,
                requiresRecompile = false,
                description = id == Create ? "Create Friend access-reason settings without replacing an existing asset" : id == Validate ? "Validate the applied Friend access reason without writing" : id == PreviewCatalog ? FriendsActions.PreviewReason + ": inspect the explicit access reason without writing" : FriendsActions.ApplyReason + ": save the explicit reason through the official editor writer",
                sideEffects = id == Create ? "Creates access-reason settings and Unity metadata; never accesses accounts or prompts consent" : id is Validate or PreviewCatalog ? "None" : "Writes the project-owned access-reason asset; never edits an exported plist or accesses accounts, consent or a device"
            };
        }

        internal static string ReadReason(string id, string json) {
            if (id == Validate) { ActionInput.Parse<EmptyActionInput>(json); return null; }
            var input = ActionInput.Parse<FriendReasonInput>(json);
            ActionInput.Require(!string.IsNullOrWhiteSpace(input.reason), "A nonempty game-specific reason is required.");
            return input.reason;
        }
        public ActionPlan Preview(string inputJson) {
            var reason = ReadReason(Descriptor.id, inputJson);
            var revision = backend.Revision;
            var state = backend.State;
            var changes = backend.Preview(Descriptor.id, reason);
            if (revision != backend.Revision || state != backend.State) throw new InvalidOperationException("Friend authoring changed during preview. Run " + PreviewCatalog + " again.");
            return new ActionPlan {
                actionId = Descriptor.id, inputJson = inputJson ?? "{}", revision = revision, preparationJson = Preparation(state, reason),
                changes = changes, requiresRecompile = false,
                warnings = changes.Any(change => change.operation != "delete" && string.IsNullOrEmpty(change.afterHash)) ? new[] { "Unity serializes Friend assets and metadata on execution; paths with no predicted after-hash are included for review." } : Array.Empty<string>()
            };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || string.IsNullOrEmpty(expectedRevision) || plan.revision != expectedRevision || expectedRevision != backend.Revision) return Error("stalePlan", "Friend project revision changed. Run " + PreviewCatalog + " again.");
            if (plan.actionId != Descriptor.id) return Error("invalidInput", "The plan belongs to another action.");
            string reason;
            try { reason = ReadReason(Descriptor.id, plan.inputJson); } catch (ArgumentException) { return Error("invalidInput", "Friend settings require a valid reason input; validate uses an empty JSON object."); }
            try {
                if (string.IsNullOrEmpty(plan.preparationJson) || plan.preparationJson != Preparation(backend.State, reason)) return Error("stalePlan", "Friend authoring or settings outputs changed. Run " + PreviewCatalog + " again.");
                if (Descriptor.id is Create or ApplyCatalog && backend.Playing) return Error("unsupportedMode", "Change Friend authoring outside Play mode.");
                var changes = backend.Preview(Descriptor.id, reason);
                if (expectedRevision != backend.Revision || plan.preparationJson != Preparation(backend.State, reason) || !SameChanges(plan.changes, changes)) return Error("stalePlan", "Friend outputs changed after preview. Run " + PreviewCatalog + " again.");
                if (Descriptor.id is Validate or PreviewCatalog) return new ActionResult { status = "previewed", changes = changes };
                if (changes.Count == 0) return new ActionResult { status = "noOp" };
                backend.Apply(Descriptor.id, reason);
                return new ActionResult { status = "applied", changed = true, changes = backend.Readback(changes), requiresRecompile = false };
            } catch (InvalidOperationException) { return Error("needsInput", "Friend setup needs valid authored settings. Review the local settings and preview again."); }
            catch (IOException) { return Error("writeFailed", "Friend setup could not write its project files. Check file access and preview again."); }
            catch (UnauthorizedAccessException) { return Error("writeFailed", "Friend setup files are not writable. Check file access and preview again."); }
        }

        static string Preparation(string state, string reason) => LocalAuthoringFiles.Digest(System.Text.Encoding.UTF8.GetBytes(state + "\n" + (reason ?? "")));
        static bool SameChanges(List<FileChange> first, List<FileChange> second) => first != null && second != null && first.Count == second.Count && first.Zip(second, (a, b) => a != null && b != null && a.path == b.path && a.beforeHash == b.beforeHash && a.afterHash == b.afterHash && a.operation == b.operation).All(equal => equal);
        static ActionResult Error(string code, string message) => new() { status = code, errorCode = code, message = message };
    }

    [Serializable]
    internal sealed class FriendReasonInput { [Newtonsoft.Json.JsonProperty(Required = Newtonsoft.Json.Required.Always)] public string reason; }

    internal interface IFriendSetupBackend {
        string Revision { get; }
        string State { get; }
        bool Playing { get; }
        List<FileChange> Preview(string id, string reason);
        void Apply(string id, string reason);
        List<FileChange> Readback(List<FileChange> changes);
    }
}