using RiseOn.Bootstrap;
using UnityEngine;

namespace RiseOn.Friends {
    internal sealed class FriendsSettings : ScriptableObject {
        [SerializeField] internal string appliedReason;
        internal static FriendsSettings Load() { return Resources.Load<FriendsSettings>("RiseOnFriendsSettings"); }
    }
}