namespace RiseOn.Friend {
    public sealed class FriendsState {
        public FriendsAccess Access { get; }
        public long Generation { get; }
        public long Version { get; }
        /// <summary>Discard every retained friend, photo, and derived value when this number changes.</summary>
        public long InvalidationVersion { get; }
        public FriendsInvalidation Invalidation { get; }
        public FriendsError Error { get; }
        internal FriendsState(FriendsAccess access, long generation, long version, long invalidationVersion, FriendsInvalidation invalidation, FriendsError error) {
            Access = access; Generation = generation; Version = version; InvalidationVersion = invalidationVersion; Invalidation = invalidation; Error = error;
        }
    }
}