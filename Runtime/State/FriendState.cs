using RiseOn.Core;

namespace RiseOn.Friend {
    public sealed class FriendState {
        public FriendAccess Access { get; }
        public long Generation { get; }
        public long Version { get; }
        /// <summary>Discard every retained friend, photo, and derived value when this number changes.</summary>
        public long InvalidationVersion { get; }
        public FriendInvalidation Invalidation { get; }
        /// <summary>Success unless <see cref="Error"/> is set.</summary>
        public FriendCode Code { get; }
        public ResultError Error { get; }
        internal FriendState(FriendAccess access, long generation, long version, long invalidationVersion, FriendInvalidation invalidation, FriendCode code, ResultError error) {
            Access = access; Generation = generation; Version = version; InvalidationVersion = invalidationVersion; Invalidation = invalidation; Code = code; Error = error;
        }
    }
}