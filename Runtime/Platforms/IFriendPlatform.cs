using System;
using System.Threading.Tasks;
using RiseOn.Auth;

namespace RiseOn.Friend {
    internal interface IFriendPlatform : IDisposable {
        AuthPlatform Platform { get; }
        Task<FriendResult<FriendAccess>> CheckAccess(bool resume = false);
        Task<FriendResult<FriendAccess>> RequestAccess();
        Task<FriendResult<NativePage>> Load(int count, bool first, bool force);
        Task<FriendResult<FriendPresentation>> Show(AuthPlayer target);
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
    internal sealed class UnsupportedPlatform : IFriendPlatform {
        public AuthPlatform Platform => AuthPlatform.Unsupported;
        public Task<FriendResult<FriendAccess>> CheckAccess(bool resume = false) { return Task.FromResult(new FriendResult<FriendAccess>(FriendAccess.Unsupported)); }
        public Task<FriendResult<FriendAccess>> RequestAccess() { return Task.FromResult(new FriendResult<FriendAccess>(new FriendError(FriendCode.Unsupported, "RequestAccess", Platform))); }
        public Task<FriendResult<NativePage>> Load(int count, bool first, bool force) { return Task.FromResult(new FriendResult<NativePage>(new FriendError(FriendCode.Unsupported, "Load", Platform))); }
        public Task<FriendResult<FriendPresentation>> Show(AuthPlayer target) { return Task.FromResult(new FriendResult<FriendPresentation>(new FriendError(FriendCode.Unsupported, "ShowAddFriend", Platform))); }
        public void Invalidate() { }
        public void Dispose() { }
    }
}