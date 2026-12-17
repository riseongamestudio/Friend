using System;
using System.Linq;
using NUnit.Framework;
using RiseOn.Friend.Editor;
using RiseOn.Core.Editor;
using UnityEditor;
namespace RiseOn.Friend.Tests {
    public class AiProviderTests {
        [Test] public void ProjectionDoesNotExecuteOrExportCallbacks() {
            int called = 0; Action callback = () => called++;
            var issue = new SettingsIssue(BuildTarget.iOS, true, "private reason exception profile", "Review", callback)
                .WithIdentity("export-reason-conflict", "last-export", "Review Friend settings locally.");
            var result = FriendIssueProvider.Describe(new[] { issue }, BuildTarget.NoTarget).Single();
            Assert.That(called, Is.Zero); Assert.That(issue.Fix, Is.SameAs(callback));
            Assert.That(issue.Message, Is.EqualTo("private reason exception profile"));
            Assert.That(result.message, Is.EqualTo("Review Friend settings locally."));
            Assert.That(result.edit, Is.Null); Assert.That(result.fixes, Is.Empty);
        }
        [Test] public void IosInformationDoesNotBleedIntoAndroidOrBecomeBlocking() {
            var issue = SettingsIssue.Info("private", "Edit", () => Assert.Fail("Callback executed"))
                .WithIdentity("access-reason-missing", "settings", "Apply Friend reason before iOS build.", BuildTarget.iOS);
            Assert.That(FriendIssueProvider.Describe(new[] { issue }, BuildTarget.Android), Is.Empty);
            var result = FriendIssueProvider.Describe(new[] { issue }, BuildTarget.iOS).Single();
            Assert.That(result.target, Is.EqualTo("iOS")); Assert.That(result.scope, Is.EqualTo("settings"));
            Assert.That(result.blocking, Is.False); Assert.That(issue.Target, Is.EqualTo(BuildTarget.NoTarget));
        }
        [Test] public void AllTargetsCoalesceRepeatedIdentityButKeepGlobalIssue() {
            var global = SettingsIssue.Info("private").WithIdentity("settings-location", "settings", "Move Friend settings locally.");
            var ios = new SettingsIssue(BuildTarget.iOS, true, "private").WithIdentity("export-unreadable", "last-export", "Review export locally.");
            Assert.That(FriendIssueProvider.Describe(new[] { global, ios, ios }, BuildTarget.NoTarget).Length, Is.EqualTo(2));
            Assert.That(FriendIssueProvider.Describe(new[] { global, ios }, BuildTarget.Android).Single().target, Is.EqualTo("all"));
        }
        [Test] public void NoActionableIssuesProducesNoInventedValidation() {
            Assert.That(FriendIssueProvider.Describe(Array.Empty<SettingsIssue>(), BuildTarget.NoTarget), Is.Empty);
        }
    }
}