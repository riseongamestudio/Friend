using RiseOn.Auth;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Editor {
    internal enum FriendScenario { Paged, Empty, HiddenName, PhotoError, ConsentRequired, Denied, Restricted, Revoked, RefreshError, Expired, Pending, OldOS, MessagesError }
    [FilePath("Library/RiseOn/FriendSimulation", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class FriendSimulationSettings : ScriptableSingleton<FriendSimulationSettings> {
        [SerializeField] internal AuthPlatform platform = AuthPlatform.Android;
        [SerializeField] internal FriendScenario scenario;
        [SerializeField] internal int count = 2;
        [SerializeField] internal int sortingOrder = 30010;
        internal void Store() { Save(true); }
    }
}