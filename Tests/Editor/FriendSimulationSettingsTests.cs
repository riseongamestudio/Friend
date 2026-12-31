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
            var scenario = settings.scenario;
            var previous = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try {
                settings.scenario = FriendScenario.Paged;
                Undo.RecordObject(settings, "Edit Friend simulation");
                settings.scenario = FriendScenario.Restricted;
                Undo.FlushUndoRecordObjects(); settings.Store();
                var fixture = File.ReadAllText(path);
                Assert.That(fixture, Does.Contain("scenario:"));
                Undo.PerformUndo(); settings.Store();
                Assert.That(settings.scenario, Is.EqualTo(FriendScenario.Paged));
                Undo.ClearUndo(settings);
                settings.scenario = FriendScenario.Restricted;
                settings.Store(); Object.DestroyImmediate(settings);
                settings = FriendSimulationSettings.instance;
                Assert.That(settings.scenario, Is.EqualTo(FriendScenario.Restricted));
            } finally {
                Undo.ClearUndo(settings);
                settings.scenario = scenario;
                if (previous == null) File.Delete(path); else File.WriteAllBytes(path, previous);
            }
        }
    }
}