using System;
using System.Threading.Tasks;
using RiseOn.Auth;

namespace RiseOn.Friend {
    internal interface IFriendsPlatform : IDisposable {
        AuthPlatform Platform { get; }
        Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false);
        Task<FriendsResult<FriendsAccess>> RequestAccess();
        Task<FriendsResult<NativePage>> Load(int count, bool first, bool force);
        Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target);
        void Invalidate();
    }
    internal sealed class NativePage {
        internal FriendRecord[] players = Array.Empty<FriendRecord>();
        internal bool more;
        internal bool fresh;
    }
    internal sealed class FriendRecord {
        internal string id;
        internal string name;
        internal Func<Task<RiseOn.Auth.AuthResult<AuthPhoto>>> photo;
    }
    internal sealed class UnsupportedPlatform : IFriendsPlatform {
        public AuthPlatform Platform => AuthPlatform.Unsupported;
        public Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false) { return Task.FromResult(new FriendsResult<FriendsAccess>(FriendsAccess.Unsupported)); }
        public Task<FriendsResult<FriendsAccess>> RequestAccess() { return Task.FromResult(new FriendsResult<FriendsAccess>(new FriendsError(FriendsCode.Unsupported, "RequestAccess", Platform))); }
        public Task<FriendsResult<NativePage>> Load(int count, bool first, bool force) { return Task.FromResult(new FriendsResult<NativePage>(new FriendsError(FriendsCode.Unsupported, "Load", Platform))); }
        public Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) { return Task.FromResult(new FriendsResult<FriendPresentation>(new FriendsError(FriendsCode.Unsupported, "ShowAddFriend", Platform))); }
        public void Invalidate() { }
        public void Dispose() { }
    }
}