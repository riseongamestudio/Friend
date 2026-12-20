using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;

namespace RiseOn.Friend {
    public sealed class FriendPlayer {
        /// <summary>Platform identity for service targets. Load friend photos through this FriendPlayer.</summary>
        public AuthPlayer Identity { get; }
        public AuthPlatform Platform => Identity.Platform;
        public string Id => Identity.Id;
        public string DisplayName => Identity.DisplayName;
        public long Generation => Identity.Generation;
        private readonly AuthPlayer photoPlayer;
        private readonly Func<DateTime> now;
        private readonly DateTime? refreshed;
        private Func<Task<RiseOn.Auth.AuthResult<AuthPhoto>>> loader;
        private bool cleared;
        internal FriendPlayer(AuthPlatform platform, string id, long generation, string name, Func<Task<RiseOn.Auth.AuthResult<AuthPhoto>>> loader, Func<DateTime> now, DateTime? refreshed) {
            Identity = AuthPlayer.FromPlatformId(platform, id, generation, name, () => Task.FromResult(
                RiseOn.Auth.AuthResult<AuthPhoto>.Failure(new(AuthCode.InvalidPlayer, "LoadPhoto", platform, "Use FriendPlayer.LoadPhotoAsync to load friend photos."))));
            photoPlayer = AuthPlayer.FromPlatformId(platform, id, generation, name, () => LoadNative(this));
            this.loader = loader; this.now = now; this.refreshed = refreshed;

            static Task<RiseOn.Auth.AuthResult<AuthPhoto>> LoadNative(FriendPlayer owner) {
                var error = owner.Validate();
                return error != null ? Task.FromResult(RiseOn.Auth.AuthResult<AuthPhoto>.Failure(error))
                    : owner.loader?.Invoke() ?? Task.FromResult(RiseOn.Auth.AuthResult<AuthPhoto>.Success(null));
            }
        }
        /// <summary>Validate the friend lease after Auth completes. Canceling a waiter leaves the native request running.</summary>
        public Task<RiseOn.Auth.AuthResult<AuthPhoto>> LoadPhotoAsync(CancellationToken token = default) {
            return FriendsThread.Run(() => Load(this, token));

            static async Task<RiseOn.Auth.AuthResult<AuthPhoto>> Load(FriendPlayer owner, CancellationToken token) {
                if (token.IsCancellationRequested) return RiseOn.Auth.AuthResult<AuthPhoto>.Failure(new(AuthCode.Canceled, "LoadPhoto", owner.Platform, "The waiter was canceled."));
                var error = owner.Validate();
                if (error != null) return RiseOn.Auth.AuthResult<AuthPhoto>.Failure(error);
                var result = await owner.photoPlayer.LoadPhotoAsync(token);
                // This is the public completion boundary, after Auth's validation and cancellation waits.
                if (!result.Succeeded) return result;
                error = owner.Validate();
                return error == null ? result : RiseOn.Auth.AuthResult<AuthPhoto>.Failure(error);
            }
        }
        private AuthError Validate() {
            if (cleared || AuthSdk.State.Generation != Generation || (Platform is AuthPlatform.Android && (!refreshed.HasValue || now().Date >= refreshed.Value.Date.AddDays(30)))) {
                ClearPhoto();
                return new(AuthCode.StaleSession, "LoadPhoto", Platform, "Friend data has been invalidated.");
            }
            return null;
        }
        internal void ClearPhoto() { cleared = true; loader = null; }
    }
}