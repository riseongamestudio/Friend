using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEngine.TestTools;

namespace RiseOn.Friend.PlayTests {
    internal sealed class FriendPhotoCompletionTests {
        [UnityTest] public IEnumerator RevocationAfterPhotoCompletionButBeforeAuthValidationMustDropBytes() { return Check(Change.Revoke); }
        [UnityTest] public IEnumerator ReloadAfterPhotoCompletionButBeforeAuthValidationMustDropBytes() { return Check(Change.Reload); }
        [UnityTest] public IEnumerator ShutdownAfterPhotoCompletionButBeforeAuthValidationMustDropBytes() { return Check(Change.Shutdown); }
        [UnityTest] public IEnumerator ExpiryAfterPhotoCompletionButBeforeAuthValidationMustDropBytes() { return Check(Change.Expire); }
        [UnityTest] public IEnumerator NativeFailureAfterPhotoCompletionAndRevocationPreservesVendorError() { return Check(Change.Revoke, true); }
        [UnityTest] public IEnumerator ValidPhotoCompletionRetainsBytes() { return Check(Change.None); }
        private enum Change { None, Revoke, Reload, Shutdown, Expire, Restricted, Consent, Request, Resume, Account, SignOut }
        private static IEnumerator Check(Change change, bool failure = false) {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask();
            while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            if (change is Change.Expire) Assert.That(AuthSdk.State.Platform, Is.EqualTo(AuthPlatform.Android), "The expiry contract applies to Android friend data.");
            var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var native = new PhotoPlatform();
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null), () => now);
            var generation = AuthSdk.State.Generation;
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, generation);
            var page = session.Load(1, null, true).AsTask();
            while (!page.IsCompleted) yield return null;
            Assert.That(page.Result.IsSuccess, Is.True);
            var photo = page.Result.Value.Players[0].LoadPhotoAsync().AsTask();
            while (!native.started) yield return null;
            var bytes = new byte[] { 1, 2, 3 };
            var error = new ResultError("LoadPhoto", "Native photo failure.", "GameKit", "102");
            native.pending.TrySetResult(failure ? Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, error) : Result<AuthPhoto, AuthCode>.Success(new AuthPhoto(bytes), AuthCode.Success));
            Assert.That(photo.IsCompleted, Is.False, "Auth's post-photo validation should still be pending.");
            var before = session.State.InvalidationVersion;
            switch (change) {
                case Change.Revoke:
                    session.PhotoError(generation, FriendCode.Denied, FriendFailure.Error(FriendCode.Denied, "LoadPhoto"));
                    break;
                case Change.Reload:
                    var reload = session.Load(1, null, true).AsTask();
                    while (!reload.IsCompleted) yield return null;
                    Assert.That(reload.Result.IsSuccess, Is.True);
                    break;
                case Change.Shutdown:
                    session.Dispose();
                    break;
                case Change.Expire:
                    now = now.AddDays(30);
                    break;
            }
            if (change is Change.Revoke or Change.Reload or Change.Shutdown) Assert.That(session.State.InvalidationVersion, Is.GreaterThan(before));
            Assert.That(AuthSdk.State.Generation, Is.EqualTo(generation), "Friend invalidation must not imitate an Auth account switch.");
            while (!photo.IsCompleted) yield return null;
            Assert.That(AuthSdk.State.Generation, Is.EqualTo(generation));
            if (change is Change.Revoke) Assert.That(session.State.Access, Is.EqualTo(FriendAccess.Denied));
            if (change is Change.None) {
                Assert.That(photo.Result.IsSuccess, Is.True);
                Assert.That(photo.Result.Value.Png.ToArray(), Is.EqualTo(bytes));
                yield break;
            }
            Assert.That(photo.Result.IsSuccess, Is.False, "Invalid friend photo bytes were delivered after the lease ended.");
            Assert.That(photo.Result.TryGetValue(out var bytesLeft), Is.False); Assert.That(bytesLeft, Is.Null);
            if (failure) {
                Assert.That(photo.Result.Error, Is.SameAs(error));
                Assert.That(photo.Result.Error.VendorDomain, Is.EqualTo("GameKit"));
                Assert.That(photo.Result.Error.VendorCode, Is.EqualTo("102"));
            } else Assert.That(photo.Result.Code, Is.EqualTo(AuthCode.StaleSession));
        }
        [UnityTest] public IEnumerator EveryLeaseInvalidationBeforePhotoStartRejectsWithoutCallingNative() { return Matrix(0); }
        [UnityTest] public IEnumerator EveryLeaseInvalidationDuringNativePhotoDropsSuccessAndPreservesFailure() { return Matrix(1); }
        [UnityTest] public IEnumerator EveryLeaseInvalidationDuringAuthCompletionDropsSuccessAndPreservesFailure() { return Matrix(2); }
        [UnityTest] public IEnumerator MissingPhotoSucceedsWithNullWithoutUsingAuthNativeFallback() {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var native = new PhotoPlatform { noLoader = true };
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null));
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, AuthSdk.State.Generation);
            var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null;
            var player = page.Result.Value.Players[0];
            Assert.That(player.Identity.Id, Is.EqualTo(player.Id));
            Assert.That(player.Identity.Platform, Is.EqualTo(player.Platform));
            Assert.That(player.Identity.Generation, Is.EqualTo(player.Generation));
            Assert.That(player.Identity.DisplayName, Is.EqualTo(player.DisplayName));
            var photo = player.LoadPhotoAsync().AsTask(); while (!photo.IsCompleted) yield return null;
            Assert.That(photo.Result.IsSuccess, Is.True); Assert.That(photo.Result.Value, Is.Null); Assert.That(native.started, Is.False);
            var bypass = player.Identity.LoadPhotoAsync().AsTask(); while (!bypass.IsCompleted) yield return null;
            Assert.That(bypass.Result.IsSuccess, Is.False); Assert.That(bypass.Result.Code, Is.EqualTo(AuthCode.InvalidPlayer));
            Assert.That(native.started, Is.False);
            var shown = session.Show(player.Identity).AsTask(); while (!shown.IsCompleted) yield return null;
            Assert.That(shown.Result.IsSuccess, Is.True); Assert.That(native.target, Is.SameAs(player.Identity));
        }
        [UnityTest] public IEnumerator CancelingOnePhotoWaiterDoesNotCancelAnotherOrTheNativeRequest() {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var native = new PhotoPlatform();
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null));
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, AuthSdk.State.Generation);
            var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null;
            using var canceled = new System.Threading.CancellationTokenSource();
            var first = page.Result.Value.Players[0].LoadPhotoAsync(canceled.Token).AsTask();
            var second = page.Result.Value.Players[0].LoadPhotoAsync().AsTask();
            while (!native.started) yield return null;
            canceled.Cancel(); while (!first.IsCompleted) yield return null;
            Assert.That(first.Exception?.GetBaseException(), Is.InstanceOf<System.OperationCanceledException>());
            Assert.That(native.pending.UnsafeGetStatus(), Is.EqualTo(UniTaskStatus.Pending)); Assert.That(second.IsCompleted, Is.False);
            native.pending.TrySetResult(Result<AuthPhoto, AuthCode>.Success(new AuthPhoto(new byte[] { 4, 5 }), AuthCode.Success));
            while (!second.IsCompleted) yield return null;
            Assert.That(second.Result.IsSuccess, Is.True); Assert.That(second.Result.Value.Png.ToArray(), Is.EqualTo(new byte[] { 4, 5 }));
        }
        [UnityTest] public IEnumerator PreCanceledPhotoDoesNotStartNativeWork() {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var native = new PhotoPlatform();
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null));
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, AuthSdk.State.Generation);
            var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null;
            using var canceled = new System.Threading.CancellationTokenSource(); canceled.Cancel();
            var photo = page.Result.Value.Players[0].LoadPhotoAsync(canceled.Token).AsTask();
            while (!photo.IsCompleted) yield return null;
            Assert.That(photo.Exception?.GetBaseException(), Is.InstanceOf<System.OperationCanceledException>()); Assert.That(native.started, Is.False);
        }
        [UnityTest] public IEnumerator WorkerPhotoCallAndNativeCallbackUseMainThreadValidation() {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var thread = Environment.CurrentManagedThreadId;
            var native = new PhotoPlatform(); var clockThread = thread;
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null), () => { clockThread = Environment.CurrentManagedThreadId; return DateTime.UtcNow; });
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, AuthSdk.State.Generation);
            var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null;
            var player = page.Result.Value.Players[0];
            var photo = Task.Run(async () => await player.LoadPhotoAsync());
            while (!native.started) yield return null;
            var callback = Task.Run(() => native.pending.TrySetResult(Result<AuthPhoto, AuthCode>.Success(new AuthPhoto(new byte[] { 9 }), AuthCode.Success)));
            while (!photo.IsCompleted || !callback.IsCompleted) yield return null;
            Assert.That(photo.Result.IsSuccess, Is.True);
            Assert.That(native.loadThread, Is.EqualTo(thread)); Assert.That(clockThread, Is.EqualTo(thread));
        }
        [UnityTest] public IEnumerator ObservedExpiryIsTerminalEvenIfClockMovesBack() {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var native = new PhotoPlatform();
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null), () => now);
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, AuthSdk.State.Generation);
            var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null;
            now = now.AddDays(30);
            var expired = page.Result.Value.Players[0].LoadPhotoAsync().AsTask(); while (!expired.IsCompleted) yield return null;
            Assert.That(expired.Result.Code, Is.EqualTo(AuthCode.StaleSession));
            now = now.AddDays(-30);
            var retried = page.Result.Value.Players[0].LoadPhotoAsync().AsTask(); while (!retried.IsCompleted) yield return null;
            Assert.That(retried.Result.Code, Is.EqualTo(AuthCode.StaleSession)); Assert.That(native.started, Is.False);
        }
        [UnityTest] public IEnumerator ReloadRejectsOldPlayerButNewPlayerCanStillLoadPhoto() {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            var native = new PhotoPlatform();
            using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null));
            session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, AuthSdk.State.Generation);
            var first = session.Load(1, null, true).AsTask(); while (!first.IsCompleted) yield return null;
            var next = session.Load(1, null, true).AsTask(); while (!next.IsCompleted) yield return null;
            var old = first.Result.Value.Players[0].LoadPhotoAsync().AsTask(); while (!old.IsCompleted) yield return null;
            Assert.That(old.Result.Code, Is.EqualTo(AuthCode.StaleSession)); Assert.That(native.started, Is.False);
            var current = next.Result.Value.Players[0].LoadPhotoAsync().AsTask(); while (!native.started) yield return null;
            native.pending.TrySetResult(Result<AuthPhoto, AuthCode>.Success(new AuthPhoto(new byte[] { 7 }), AuthCode.Success));
            while (!current.IsCompleted) yield return null;
            Assert.That(current.Result.IsSuccess, Is.True); Assert.That(current.Result.Value.Png.ToArray(), Is.EqualTo(new byte[] { 7 }));
        }
        private static IEnumerator Matrix(int stage) {
            var auth = AuthSdk.Boot.ExecuteAsync(null, System.Threading.CancellationToken.None).AsTask(); while (!auth.IsCompleted) yield return null;
            Assert.That((AuthSdk.State.Status is AuthStatus.SignedIn), Is.True);
            Assert.That(AuthSdk.State.Platform, Is.EqualTo(AuthPlatform.Android));
            var changes = new[] { Change.Revoke, Change.Restricted, Change.Consent, Change.Reload, Change.Request, Change.Resume, Change.Account, Change.SignOut, Change.Shutdown, Change.Expire };
            var cases = 0;
            foreach (var change in changes) {
                for (var outcome = 0; outcome < 3; outcome++) {
                    var label = $"stage={stage}, invalidation={change}, outcome={outcome}";
                    TestContext.WriteLine(label);
                    var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
                    var native = new PhotoPlatform();
                    using var session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null), () => now);
                    var generation = AuthSdk.State.Generation;
                    session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, generation);
                    var page = session.Load(1, null, true).AsTask(); while (!page.IsCompleted) yield return null;
                    Assert.That(page.Result.IsSuccess, Is.True, label);
                    var error = new ResultError("LoadPhoto", "Native photo failure.", "Native.Photo", "731");
                    var reply = outcome is 2 ? Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, error)
                        : Result<AuthPhoto, AuthCode>.Success(outcome is 1 ? null : new AuthPhoto(new byte[] { 1, 2, 3 }), AuthCode.Success);
                    Task<Result<AuthPhoto, AuthCode>> photo = null;
                    if (stage > 0) {
                        photo = page.Result.Value.Players[0].LoadPhotoAsync().AsTask();
                        while (!native.started) yield return null;
                        if (stage is 2) {
                            native.pending.TrySetResult(reply);
                            Assert.That(photo.IsCompleted, Is.False, "Auth completion must still be pending: " + label);
                        }
                    }
                    var before = session.State.InvalidationVersion;
                    var invalidation = Invalidate(session, change, generation);
                    if (change is Change.Expire) now = now.AddDays(30);
                    while (!invalidation.IsCompleted) yield return null;
                    Assert.That(invalidation.IsFaulted, Is.False, label);
                    if (change is not Change.Expire) Assert.That(session.State.InvalidationVersion, Is.GreaterThan(before), label);
                    if (stage is 0) photo = page.Result.Value.Players[0].LoadPhotoAsync().AsTask();
                    else if (stage is 1) native.pending.TrySetResult(reply);
                    while (!photo.IsCompleted) yield return null;
                    Assert.That(photo.Result.IsSuccess, Is.False, label);
                    Assert.That(photo.Result.TryGetValue(out var bytesLeft), Is.False, label); Assert.That(bytesLeft, Is.Null, label);
                    if (outcome is 2 && stage > 0) Assert.That(photo.Result.Error, Is.SameAs(error), label);
                    else Assert.That(photo.Result.Code, Is.EqualTo(AuthCode.StaleSession), label);
                    Assert.That(AuthSdk.State.Generation, Is.EqualTo(generation), "No fake Auth account switch: " + label);
                    if (stage is 0) Assert.That(native.started, Is.False, label);
                    ++cases;
                }
            }
            Assert.That(cases, Is.EqualTo(30));

            static Task Invalidate(FriendSession session, Change change, long generation) {
                switch (change) {
                    case Change.Revoke: session.PhotoError(generation, FriendCode.Denied, FriendFailure.Error(FriendCode.Denied, "LoadPhoto")); break;
                    case Change.Restricted: session.PhotoError(generation, FriendCode.Restricted, FriendFailure.Error(FriendCode.Restricted, "LoadPhoto")); break;
                    case Change.Consent: session.PhotoError(generation, FriendCode.ConsentRequired, FriendFailure.Error(FriendCode.ConsentRequired, "LoadPhoto")); break;
                    case Change.Reload: return session.Load(1, null, true).AsTask();
                    case Change.Request: return session.RequestAccess().AsTask();
                    case Change.Resume: return session.Resume().AsTask();
                    case Change.Account: session.SetAuth(AuthStatus.SignedIn, AuthSdk.State.Platform, generation + 1); break;
                    case Change.SignOut: session.SetAuth(AuthStatus.LocalOnly, AuthSdk.State.Platform, generation); break;
                    case Change.Shutdown: session.Dispose(); break;
                }
                return Task.CompletedTask;
            }
        }
        private sealed class PhotoPlatform : IFriendPlatform {
            internal bool started, noLoader;
            internal AuthPlayer target;
            internal int loadThread;
            internal readonly UniTaskCompletionSource<Result<AuthPhoto, AuthCode>> pending = new();
            public AuthPlatform Platform => AuthSdk.State.Platform;
            public UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) { return UniTask.FromResult(Result<FriendAccess, FriendCode>.Success(FriendAccess.Granted, FriendCode.Success)); }
            public UniTask<Result<FriendAccess, FriendCode>> RequestAccess() { return CheckAccess(); }
            public UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) {
                return UniTask.FromResult(Result<NativePage, FriendCode>.Success(new NativePage { fresh = true, players = new[] { new FriendRecord { id = "simulation-photo-completion", photo = noLoader ? null : () => { loadThread = Environment.CurrentManagedThreadId; started = true; return pending.Task; } } } }, FriendCode.Success));
            }
            public UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) { this.target = target; return UniTask.FromResult(Result<FriendPresentation, FriendCode>.Success(FriendPresentation.Presented, FriendCode.Success)); }
            public void Invalidate() { }
            public void Dispose() { }
        }
    }
}