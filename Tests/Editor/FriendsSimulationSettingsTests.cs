using System.IO;
using NUnit.Framework;
using RiseOn.Auth;
using RiseOn.Friend.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Tests {
    internal sealed class FriendsSimulationSettingsTests {
        [Test] public void InternalFieldsPersistAndUndoWithoutChangingFixtureNames() {
            const string path = "Library/RiseOn/FriendsSimulation";
            var settings = FriendsSimulationSettings.instance;
            var platform = settings.platform; var scenario = settings.scenario; var count = settings.count; var sortingOrder = settings.sortingOrder;
            var previous = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try {
                settings.platform = AuthPlatform.Android; settings.scenario = FriendsScenario.Paged; settings.count = 2; settings.sortingOrder = 30000;
                Undo.RecordObject(settings, "Edit Friend simulation");
                settings.platform = AuthPlatform.IOS; settings.scenario = FriendsScenario.Restricted; settings.count = 7; settings.sortingOrder = 31000;
                Undo.FlushUndoRecordObjects(); settings.Store();
                var fixture = File.ReadAllText(path);
                foreach (var field in new[] { "platform:", "scenario:", "count:", "sortingOrder:" }) Assert.That(fixture, Does.Contain(field));
                Undo.PerformUndo(); settings.Store();
                Assert.That(settings.platform, Is.EqualTo(AuthPlatform.Android)); Assert.That(settings.scenario, Is.EqualTo(FriendsScenario.Paged));
                Assert.That(settings.count, Is.EqualTo(2)); Assert.That(settings.sortingOrder, Is.EqualTo(30000));
                Undo.ClearUndo(settings);
                settings.platform = AuthPlatform.IOS; settings.scenario = FriendsScenario.Restricted; settings.count = 7; settings.sortingOrder = 31000;
                settings.Store(); Object.DestroyImmediate(settings);
                settings = FriendsSimulationSettings.instance;
                Assert.That(settings.platform, Is.EqualTo(AuthPlatform.IOS)); Assert.That(settings.scenario, Is.EqualTo(FriendsScenario.Restricted));
                Assert.That(settings.count, Is.EqualTo(7)); Assert.That(settings.sortingOrder, Is.EqualTo(31000));
            } finally {
                Undo.ClearUndo(settings);
                settings.platform = platform; settings.scenario = scenario; settings.count = count; settings.sortingOrder = sortingOrder;
                if (previous == null) File.Delete(path); else File.WriteAllBytes(path, previous);
            }
        }
    }
}