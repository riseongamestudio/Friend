using RiseOn.Bootstrap;
using UnityEngine;

namespace RiseOn.Friend {
    internal sealed class FriendSettings : ScriptableObject {
        [SerializeField] internal string appliedReason;
        internal static FriendSettings Load() { return Resources.Load<FriendSettings>("RiseOnFriendsSettings"); }
    }
}