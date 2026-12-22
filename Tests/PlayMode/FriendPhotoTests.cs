using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;
using UnityEngine.TestTools;

namespace RiseOn.Friend.PlayTests {
    internal sealed class FriendPhotoTests {
        [UnityTest] public IEnumerator RevocationDropsLatePhotoBytes() { return Photo(false); }
        [UnityTest] public IEnumerator RevocationPreservesNativePhotoFailure() { return Photo(true); }
        private static IEnumerator Photo(bool failure) {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null; Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var native = new PhotoPlatform(); using var session = new FriendSession(native, _ => Task.FromResult<FriendError>(null));
            var owner = AuthSdk.State.Generation; session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, owner);
            var page = session.Load(1, null, true); while (!page.IsCompleted) yield return null; Assert.That(page.Result.Succeeded, Is.True);
            var photo = page.Result.Value.Players[0].LoadPhotoAsync(); yield return null; Assert.That(photo.IsCompleted, Is.False);
            session.PhotoError(owner, new FriendError(FriendCode.Denied, "LoadPhoto", AuthSdk.State.Platform, "Revoked", "GameKit", "102"));
            native.pending.SetResult(failure ? RiseOn.Auth.AuthResult<AuthPhoto>.Failure(new(AuthCode.PhotoFailed, "LoadPhoto", AuthSdk.State.Platform, "Revoked", "GameKit", "102")) : RiseOn.Auth.AuthResult<AuthPhoto>.Success(new AuthPhoto(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVv8AAAAASUVORK5CYII="))));
            while (!photo.IsCompleted) yield return null;
            Assert.That(photo.Result.Succeeded, Is.False); Assert.That(photo.Result.Value, Is.Null); Assert.That(session.State.Access, Is.EqualTo(FriendAccess.Denied)); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            if (failure) { Assert.That(photo.Result.Error.VendorDomain, Is.EqualTo("GameKit")); Assert.That(photo.Result.Error.VendorCode, Is.EqualTo("102")); }
            else Assert.That(photo.Result.Error.Code, Is.EqualTo(AuthCode.StaleSession));
        }
        private sealed class PhotoPlatform : IFriendPlatform {
            internal readonly TaskCompletionSource<RiseOn.Auth.AuthResult<AuthPhoto>> pending = new();
            public AuthPlatform Platform => AuthSdk.State.Platform;
            public Task<FriendResult<FriendAccess>> CheckAccess(bool resume = false) { return Task.FromResult(new FriendResult<FriendAccess>(FriendAccess.Granted)); }
            public Task<FriendResult<FriendAccess>> RequestAccess() { return CheckAccess(); }
            public Task<FriendResult<NativePage>> Load(int count, bool first, bool force) { return Task.FromResult(new FriendResult<NativePage>(new NativePage { fresh = true, players = new[] { new FriendRecord { id = "simulation-photo-friend", photo = () => pending.Task } } })); }
            public Task<FriendResult<FriendPresentation>> Show(AuthPlayer target) { return Task.FromResult(new FriendResult<FriendPresentation>(FriendPresentation.Presented)); }
            public void Invalidate() { }
            public void Dispose() { }
        }
    }
}