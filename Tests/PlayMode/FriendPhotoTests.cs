using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEngine.TestTools;

namespace RiseOn.Friend.PlayTests {
    internal sealed class FriendPhotoTests {
        [UnityTest] public IEnumerator RevocationDropsLatePhotoBytes() { return Photo(false); }
        [UnityTest] public IEnumerator RevocationPreservesNativePhotoFailure() { return Photo(true); }
        private static IEnumerator Photo(bool failure) {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null; Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var native = new PhotoPlatform(); using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null));
            var owner = AuthSdk.State.Generation; session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, owner);
            var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null; Assert.That(page.Result.IsSuccess, Is.True);
            var photo = page.Result.Value.Players[0].LoadPhotoAsync().AsTask(); yield return null; Assert.That(photo.IsCompleted, Is.False);
            session.PhotoError(owner, FriendCode.Denied, FriendFailure.Error(FriendCode.Denied, "LoadPhoto", "Revoked", "GameKit", "102"));
            native.pending.TrySetResult(failure ? Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, new("LoadPhoto", "Revoked", "GameKit", "102")) : Result<AuthPhoto, AuthCode>.Success(new AuthPhoto(Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVv8AAAAASUVORK5CYII=")), AuthCode.Success));
            while (!photo.IsCompleted) yield return null;
            Assert.That(photo.Result.IsSuccess, Is.False); Assert.That(photo.Result.TryGetValue(out var bytesLeft), Is.False); Assert.That(bytesLeft, Is.Null); Assert.That(session.State.Access, Is.EqualTo(FriendAccess.Denied)); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            if (failure) { Assert.That(photo.Result.Error.VendorDomain, Is.EqualTo("GameKit")); Assert.That(photo.Result.Error.VendorCode, Is.EqualTo("102")); }
            else Assert.That(photo.Result.Code, Is.EqualTo(AuthCode.StaleSession));
        }
        private sealed class PhotoPlatform : IFriendPlatform {
            internal readonly UniTaskCompletionSource<Result<AuthPhoto, AuthCode>> pending = new();
            public AuthPlatform Platform => AuthSdk.State.Platform;
            public UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) { return UniTask.FromResult(Result<FriendAccess, FriendCode>.Success(FriendAccess.Granted, FriendCode.Success)); }
            public UniTask<Result<FriendAccess, FriendCode>> RequestAccess() { return CheckAccess(); }
            public UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) { return UniTask.FromResult(Result<NativePage, FriendCode>.Success(new NativePage { fresh = true, players = new[] { new FriendRecord { id = "simulation-photo-friend", photo = () => pending.Task } } }, FriendCode.Success)); }
            public UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) { return UniTask.FromResult(Result<FriendPresentation, FriendCode>.Success(FriendPresentation.Presented, FriendCode.Success)); }
            public void Invalidate() { }
            public void Dispose() { }
        }
    }
}