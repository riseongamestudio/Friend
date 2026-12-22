using System;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;

namespace RiseOn.Friend {
    internal interface IFriendPlatform : IDisposable {
        AuthPlatform Platform { get; }
        UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false);
        UniTask<Result<FriendAccess, FriendCode>> RequestAccess();
        UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force);
        UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target);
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
        internal Func<UniTask<Result<AuthPhoto, AuthCode>>> photo;
    }
    internal sealed class UnsupportedPlatform : IFriendPlatform {
        public AuthPlatform Platform => AuthPlatform.Unsupported;
        public UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) { return UniTask.FromResult(Result<FriendAccess, FriendCode>.Success(FriendAccess.Unsupported, FriendCode.Success)); }
        public UniTask<Result<FriendAccess, FriendCode>> RequestAccess() { return UniTask.FromResult(FriendFailure.Of<FriendAccess>(FriendCode.Unsupported, "RequestAccess")); }
        public UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) { return UniTask.FromResult(FriendFailure.Of<NativePage>(FriendCode.Unsupported, "Load")); }
        public UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) { return UniTask.FromResult(FriendFailure.Of<FriendPresentation>(FriendCode.Unsupported, "ShowAddFriend")); }
        public void Invalidate() { }
        public void Dispose() { }
    }
}