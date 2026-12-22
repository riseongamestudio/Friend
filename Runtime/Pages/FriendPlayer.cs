using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;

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
        private Func<UniTask<Result<AuthPhoto, AuthCode>>> loader;
        private bool cleared;
        internal FriendPlayer(AuthPlatform platform, string id, long generation, string name, Func<UniTask<Result<AuthPhoto, AuthCode>>> loader, Func<DateTime> now, DateTime? refreshed) {
            Identity = AuthPlayer.FromPlatformId(platform, id, generation, name, () => UniTask.FromResult(
                Result<AuthPhoto, AuthCode>.Failure(AuthCode.InvalidPlayer, new("LoadPhoto", "Use FriendPlayer.LoadPhotoAsync to load friend photos."))));
            photoPlayer = AuthPlayer.FromPlatformId(platform, id, generation, name, () => LoadNative(this));
            this.loader = loader; this.now = now; this.refreshed = refreshed;

            static UniTask<Result<AuthPhoto, AuthCode>> LoadNative(FriendPlayer owner) {
                var error = owner.Validate();
                return error != null ? UniTask.FromResult(Result<AuthPhoto, AuthCode>.Failure(AuthCode.StaleSession, error))
                    : owner.loader?.Invoke() ?? UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success));
            }
        }
        /// <summary>Validate the friend lease after Auth completes. Canceling a waiter leaves the native request running.</summary>
        public UniTask<Result<AuthPhoto, AuthCode>> LoadPhotoAsync(CancellationToken token = default) {
            return Load(this, token);

            static async UniTask<Result<AuthPhoto, AuthCode>> Load(FriendPlayer owner, CancellationToken token) {
                await UniTask.SwitchToMainThread(token);
                var error = owner.Validate();
                if (error != null) return Result<AuthPhoto, AuthCode>.Failure(AuthCode.StaleSession, error);
                var result = await owner.photoPlayer.LoadPhotoAsync(token);
                // This is the public completion boundary, after Auth's validation and cancellation waits.
                if (!result.IsSuccess) return result;
                error = owner.Validate();
                return error == null ? result : Result<AuthPhoto, AuthCode>.Failure(AuthCode.StaleSession, error);
            }
        }
        private ResultError Validate() {
            if (cleared || AuthSdk.State.Generation != Generation || (Platform is AuthPlatform.Android && (!refreshed.HasValue || now().Date >= refreshed.Value.Date.AddDays(30)))) {
                ClearPhoto();
                return new("LoadPhoto", "Friend data has been invalidated. Load the friends again.");
            }
            return null;
        }
        internal void ClearPhoto() { cleared = true; loader = null; }
    }
}