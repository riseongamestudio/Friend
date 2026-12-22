namespace RiseOn.Friend {
    public sealed class FriendState {
        public FriendAccess Access { get; }
        public long Generation { get; }
        public long Version { get; }
        /// <summary>Discard every retained friend, photo, and derived value when this number changes.</summary>
        public long InvalidationVersion { get; }
        public FriendInvalidation Invalidation { get; }
        public FriendError Error { get; }
        internal FriendState(FriendAccess access, long generation, long version, long invalidationVersion, FriendInvalidation invalidation, FriendError error) {
            Access = access; Generation = generation; Version = version; InvalidationVersion = invalidationVersion; Invalidation = invalidation; Error = error;
        }
    }
}