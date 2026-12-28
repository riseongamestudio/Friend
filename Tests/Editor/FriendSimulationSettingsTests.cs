using System.IO;
using NUnit.Framework;
using RiseOn.Friend.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Tests {
    internal sealed class FriendSimulationSettingsTests {
        [Test] public void InternalFieldsPersistAndUndoWithoutChangingFixtureNames() {
            const string path = "UserSettings/RiseOn/FriendSimulation";
            var settings = FriendSimulationSettings.instance;
            var scenario = settings.scenario; var count = settings.count; var sortingOrder = settings.sortingOrder;
            var previous = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try {
                settings.scenario = FriendScenario.Paged; settings.count = 2; settings.sortingOrder = 30000;
                Undo.RecordObject(settings, "Edit Friend simulation");
                settings.scenario = FriendScenario.Restricted; settings.count = 7; settings.sortingOrder = 31000;
                Undo.FlushUndoRecordObjects(); settings.Store();
                var fixture = File.ReadAllText(path);
                foreach (var field in new[] { "scenario:", "count:", "sortingOrder:" }) Assert.That(fixture, Does.Contain(field));
                Undo.PerformUndo(); settings.Store();
                Assert.That(settings.scenario, Is.EqualTo(FriendScenario.Paged));
                Assert.That(settings.count, Is.EqualTo(2)); Assert.That(settings.sortingOrder, Is.EqualTo(30000));
                Undo.ClearUndo(settings);
                settings.scenario = FriendScenario.Restricted; settings.count = 7; settings.sortingOrder = 31000;
                settings.Store(); Object.DestroyImmediate(settings);
                settings = FriendSimulationSettings.instance;
                Assert.That(settings.scenario, Is.EqualTo(FriendScenario.Restricted));
                Assert.That(settings.count, Is.EqualTo(7)); Assert.That(settings.sortingOrder, Is.EqualTo(31000));
            } finally {
                Undo.ClearUndo(settings);
                settings.scenario = scenario; settings.count = count; settings.sortingOrder = sortingOrder;
                if (previous == null) File.Delete(path); else File.WriteAllBytes(path, previous);
            }
        }
    }
}