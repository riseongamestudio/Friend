using System;
using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;
namespace RiseOn.Friend.Editor {
    [InitializeOnLoad]
    internal static class FriendIssueProviderRegistration {
        static FriendIssueProviderRegistration() { ProviderRegistry.Register(new FriendIssueProvider()); }
    }
    internal sealed class FriendIssueProvider : IIssueProvider {
        public string Id => "friend";
        public string DisplayName => "RiseOn Friend";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) {
            try { return Describe(FriendsValidation.Issues(), context.Target); }
            catch { throw new InvalidOperationException("Friend setup diagnostics could not be collected. Review Friend settings locally."); }
        }
        internal static IssueDescriptor[] Describe(IEnumerable<SettingsIssue> issues, BuildTarget target) {
            return SettingsIssueProjection.Merge(issues.Where(issue => issue.Identity != null)
                .Select(issue => SettingsIssueProjection.Describe("friend", issue))
                .Where(issue => target == BuildTarget.NoTarget || issue.Concerns(target)));
        }
    }
}