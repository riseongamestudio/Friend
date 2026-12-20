using System;
using System.Collections.Generic;

namespace RiseOn.Friend {
    public sealed class FriendPage {
        public IReadOnlyList<FriendPlayer> Players { get; }
        public FriendCursor Next { get; }
        internal FriendPage(FriendPlayer[] players, FriendCursor next) { Players = Array.AsReadOnly(players); Next = next; }
    }
    public sealed class FriendCursor {
        internal readonly object query;
        internal FriendCursor(object query) { this.query = query; }
    }
}