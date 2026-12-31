using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Friend.Editor {
    [InitializeOnLoad]
    internal sealed class FriendIssueProvider : IIssueProvider {
        static FriendIssueProvider() {
            Revision.RegisterContext("friend.authoring", FriendSetupBackend.AuthoringState);
            var actions = new List<ICoreAction>();
            FriendSimulationAction.Register(actions);
            ProviderRegistry.Register<EmptyActionInput>(new FriendSetupAction(FriendSetupAction.Validate), actions);
            foreach (var id in new[] { FriendSetupAction.Create, FriendSetupAction.PreviewCatalog, FriendSetupAction.ApplyCatalog })
                ProviderRegistry.Register<FriendReasonInput>(new FriendSetupAction(id), actions);
            ProviderRegistry.Register(new FriendIssueProvider(), actions.ToArray());
        }
        public string Id => "friend";
        public string DisplayName => "RiseOn Friend";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) {
            FriendSettings settings;
            try { settings = FriendSetupBackend.Find(); }
            catch (System.InvalidOperationException) {
                return new[] { new IssueDescriptor("friend/settings/invalid", "friend.settings-invalid", IssueSeverity.Error, true, "all", "Friend settings are ambiguous or not project-owned. Review the local settings asset.") };
            }
            if (settings && !string.IsNullOrWhiteSpace(settings.appliedReason)) return System.Array.Empty<IssueDescriptor>();
            return new[] { new IssueDescriptor("friend/reason/missing", "friend.reason-missing", context.Target == BuildTarget.iOS ? IssueSeverity.Error : IssueSeverity.Info,
                context.Target == BuildTarget.iOS, "ios", "Use " + FriendActions.ApplyReason + " with a game-specific reason before building iOS.") };
        }
    }
}