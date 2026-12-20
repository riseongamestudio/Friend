using RiseOn.Auth;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Friend.Editor {
    internal enum FriendsScenario { Paged, Empty, HiddenName, PhotoError, ConsentRequired, Denied, Restricted, Revoked, RefreshError, Expired, Pending, OldOS, MessagesError }
    [FilePath("Library/RiseOn/FriendsSimulation", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class FriendsSimulationSettings : ScriptableSingleton<FriendsSimulationSettings> {
        [SerializeField] internal AuthPlatform platform = AuthPlatform.Android;
        [SerializeField] internal FriendsScenario scenario;
        [SerializeField] internal int count = 2;
        [SerializeField] internal int sortingOrder = 30010;
        internal void Store() { Save(true); }
    }
}