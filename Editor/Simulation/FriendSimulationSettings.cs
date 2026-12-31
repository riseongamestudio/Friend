using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Editor {
    internal enum FriendScenario { Paged, Empty, HiddenName, PhotoError, ConsentRequired, Denied, Restricted, Revoked, RefreshError, Expired, Pending, OldOS, MessagesError }
    [FilePath("UserSettings/RiseOn/FriendSimulation", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class FriendSimulationSettings : ScriptableSingleton<FriendSimulationSettings> {
        [SerializeField] internal FriendScenario scenario;
        internal void Store() { Save(true); }
    }
}