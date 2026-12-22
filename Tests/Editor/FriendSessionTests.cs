using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;
using RiseOn.Core;

namespace RiseOn.Friend.Tests {
    internal sealed class FriendSessionTests {
        private Fake native;
        private FriendSession session;
        private DateTime now;
        [SetUp] public void Setup() {
            FriendSdk.Capture(); now = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
            native = new Fake(); session = new FriendSession(native, _ => UniTask.FromResult<Result<FriendCode>>(null), () => now);
            session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 42);
        }
        [TearDown] public void Teardown() { session.Dispose(); }
        [Test] public async Task LocalOnlyNeverCallsNative() {
            session.SetAuth(AuthStatus.LocalOnly, AuthPlatform.Android, 43);
            Assert.That((await session.Load(2, null, false)).Code, Is.EqualTo(FriendCode.NotSignedIn));
            Assert.That((await session.RequestAccess()).Code, Is.EqualTo(FriendCode.NotSignedIn));
            Assert.That((await session.Show(null)).Code, Is.EqualTo(FriendCode.NotSignedIn)); Assert.That(native.calls, Is.Zero);
        }
        [TestCase(0)] [TestCase(-1)] public async Task CountMustBePositive(int count) { Assert.That((await session.Load(count, null, false)).Code, Is.EqualTo(FriendCode.InvalidArgument)); Assert.That(native.calls, Is.Zero); }
        [Test] public async Task ForceReloadIsOnlyForFirstPage() { var first = await session.Load(2, null, false); Assert.That((await session.Load(2, first.Value.Next, true)).Code, Is.EqualTo(FriendCode.InvalidArgument)); }
        [Test] public async Task CopiesOverflowWithoutExtraNativeCall() {
            native.rows = 5; var first = await session.Load(2, null, false); var second = await session.Load(2, first.Value.Next, false); var third = await session.Load(2, second.Value.Next, false);
            Assert.That(first.Value.Players.Count, Is.EqualTo(2)); Assert.That(second.Value.Players[0].Id, Is.EqualTo("native-2")); Assert.That(third.Value.Players.Count, Is.EqualTo(1)); Assert.That(third.Value.Next, Is.Null); Assert.That(native.loads, Is.EqualTo(1));
        }
        [Test] public async Task ReloadMakesOldCursorStale() { var first = await session.Load(1, null, false); await session.Load(1, null, true); Assert.That((await session.Load(1, first.Value.Next, false)).Code, Is.EqualTo(FriendCode.StaleCursor)); }
        [Test] public async Task ConsumedCursorCannotRepeat() { var first = await session.Load(1, null, false); await session.Load(1, first.Value.Next, false); Assert.That((await session.Load(1, first.Value.Next, false)).Code, Is.EqualTo(FriendCode.StaleCursor)); }
        [Test] public async Task EmptyListSucceedsWithoutCursor() { native.rows = 0; var result = await session.Load(2, null, false); Assert.That(result.IsSuccess, Is.True); Assert.That(result.Value.Players, Is.Empty); Assert.That(result.Value.Next, Is.Null); }
        [Test] public async Task HiddenNameStaysNull() { native.hidden = true; var result = await session.Load(2, null, false); Assert.That(result.Value.Players[0].DisplayName, Is.Null); }
        [TestCase(FriendAccess.ConsentRequired, FriendCode.ConsentRequired)]
        [TestCase(FriendAccess.Denied, FriendCode.Denied)]
        [TestCase(FriendAccess.Restricted, FriendCode.Restricted)]
        [TestCase(FriendAccess.Unsupported, FriendCode.Unsupported)]
        public async Task PassiveLoadNeverPrompts(FriendAccess access, FriendCode code) { native.access = access; var result = await session.Load(2, null, false); Assert.That(result.Code, Is.EqualTo(code)); Assert.That(native.loads, Is.Zero); Assert.That(native.prompts, Is.Zero); Assert.That(session.State.Access, Is.EqualTo(access)); }
        [Test] public async Task ExplicitRequestGrantsAccess() { native.access = FriendAccess.ConsentRequired; var result = await session.RequestAccess(); Assert.That(result.IsSuccess, Is.True); Assert.That(result.Value.Access, Is.EqualTo(FriendAccess.Granted)); Assert.That(native.prompts, Is.EqualTo(1)); }
        [Test] public async Task RevocationInvalidatesPreviouslyReturnedCursor() {
            var first = await session.Load(1, null, false); var invalidation = session.State.InvalidationVersion; native.access = FriendAccess.Denied;
            await session.Resume(); Assert.That(session.State.Access, Is.EqualTo(FriendAccess.Denied)); Assert.That(session.State.InvalidationVersion, Is.GreaterThan(invalidation));
            Assert.That((await session.Load(1, first.Value.Next, false)).Code, Is.EqualTo(FriendCode.StaleCursor));
        }
        [Test] public async Task NoDefaultPageCap() { await session.Load(1234, null, false); Assert.That(native.count, Is.EqualTo(1234)); }
        [Test] public async Task AccountSwitchDiscardsLateCallback() {
            native.pending = new(); var task = session.Load(2, null, false); session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 43); var state = session.State;
            native.pending.TrySetResult(native.Page()); Assert.That((await task).Code, Is.EqualTo(FriendCode.StaleSession)); Assert.That(session.State, Is.SameAs(state));
        }
        [Test] public async Task BusyIncludesGuardAndNativeWait() {
            native.pending = new(); var task = session.Load(2, null, false);
            Assert.That((await session.Load(2, null, false)).Code, Is.EqualTo(FriendCode.Busy)); Assert.That((await session.Show(null)).Code, Is.EqualTo(FriendCode.Busy));
            native.pending.TrySetResult(native.Page()); Assert.That((await task).IsSuccess, Is.True);
        }
        [Test] public async Task CancelingWaiterDoesNotReleaseNativeGate() {
            native.pending = new(); using var token = new CancellationTokenSource(); var operation = session.Load(2, null, false).AsTask(); var waiter = FriendThread.Wait(operation, token.Token); token.Cancel();
            try { await waiter; Assert.Fail("A canceled wait must throw."); } catch (OperationCanceledException) { }
            Assert.That((await session.Load(2, null, false)).Code, Is.EqualTo(FriendCode.Busy)); native.pending.TrySetResult(native.Page()); Assert.That((await operation).IsSuccess, Is.True);
        }
        [Test] public async Task CalendarExpiryInvalidatesBeforeFailedRefresh() {
            var first = await session.Load(1, null, false); var invalidation = session.State.InvalidationVersion;
            now = now.Date.AddDays(30); native.error = FriendFailure.Of<NativePage>(FriendCode.Unavailable, "LoadFriends", "Offline", "PGS", "26504");
            var result = await session.Load(1, null, false); Assert.That(result.Error.VendorCode, Is.EqualTo("26504")); Assert.That(session.State.InvalidationVersion, Is.GreaterThan(invalidation));
            Assert.That(native.forced, Is.True); Assert.That((await session.Load(1, first.Value.Next, false)).Code, Is.EqualTo(FriendCode.StaleCursor));
        }
        [Test] public async Task CachedReloadDoesNotExtendCalendarDeadline() {
            await session.Load(1, null, false); now = now.AddDays(29); native.fresh = false; Assert.That((await session.Load(1, null, false)).IsSuccess, Is.True);
            now = now.Date.AddDays(1); var result = await session.Load(1, null, false); Assert.That(result.IsSuccess, Is.False); Assert.That(native.forced, Is.True);
        }
        [Test] public async Task NetworkErrorDoesNotBecomeDenied() { await session.Load(1, null, false); native.checkError = FriendFailure.Of<FriendAccess>(FriendCode.Unavailable, "CheckAccess", "Offline", "Network", "7"); await session.Resume(); Assert.That(session.State.Access, Is.EqualTo(FriendAccess.Granted)); Assert.That(session.State.Error.VendorDomain, Is.EqualTo("Network")); }
        [Test] public async Task AddFriendDoesNotRequestListConsent() { native.access = FriendAccess.Denied; var result = await session.Show(null); Assert.That(result.IsSuccess, Is.True); Assert.That(native.prompts, Is.Zero); Assert.That(native.checks, Is.Zero); Assert.That(native.search, Is.True); }
        [Test] public async Task AndroidTargetIsPassedThrough() { var target = AuthPlayer.FromPlatformId(AuthPlatform.Android, "opaque", 42); await session.Show(target); Assert.That(native.target, Is.SameAs(target)); }
        [Test] public async Task OtherPlatformTargetIsInvalid() { var result = await session.Show(AuthPlayer.FromPlatformId(AuthPlatform.IOS, "opaque", 42)); Assert.That(result.Code, Is.EqualTo(FriendCode.InvalidPlayer)); Assert.That(native.calls, Is.Zero); }
        [Test] public async Task StaleTargetIsRejected() { var result = await session.Show(AuthPlayer.FromPlatformId(AuthPlatform.Android, "opaque", 41)); Assert.That(result.Code, Is.EqualTo(FriendCode.StaleSession)); }
        [Test] public void ObserveReplaysOnceAndDisposeStopsDelivery() { var seen = new List<long>(); var observer = session.Observe(state => seen.Add(state.Version)); Assert.That(seen.Count, Is.EqualTo(1)); session.SetAuth(AuthStatus.LocalOnly, AuthPlatform.Android, 43); observer.Dispose(); session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 44); Assert.That(seen.Count, Is.EqualTo(2)); }
        [Test] public void ReentrantObserversReceiveVersionsInOrder() {
            var first = new List<long>(); var second = new List<long>(); var trigger = false;
            using var a = session.Observe(state => { first.Add(state.Version); if (trigger) { trigger = false; session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 44); } });
            using var b = session.Observe(state => second.Add(state.Version)); trigger = true; session.SetAuth(AuthStatus.LocalOnly, AuthPlatform.Android, 43);
            Assert.That(second, Is.EqualTo(first));
        }
        [Test] public async Task ForcedRefreshNeverReturnsStaleNativeData() {
            await session.Load(1, null, false); native.fresh = false;
            var result = await session.Load(1, null, true); Assert.That(result.Code, Is.EqualTo(FriendCode.Unavailable)); Assert.That(native.forced, Is.True);
        }
        [Test] public async Task AccountSwitchDuringGuardDoesNotPublishOldError() {
            var completion = new UniTaskCompletionSource<Result<FriendCode>>();
            using var waiting = new FriendSession(native, _ => completion.Task); waiting.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 1);
            var load = waiting.Load(2, null, false); waiting.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 2); var state = waiting.State;
            completion.TrySetResult(null); Assert.That((await load).Code, Is.EqualTo(FriendCode.StaleSession)); Assert.That(waiting.State, Is.SameAs(state));
        }
        [Test] public async Task IOSArrayIsPagedInManagedMemory() {
            native.platform = AuthPlatform.IOS; native.rows = 5; session.SetAuth(AuthStatus.SignedIn, AuthPlatform.IOS, 43);
            var a = await session.Load(2, null, false); var b = await session.Load(2, a.Value.Next, false); var c = await session.Load(2, b.Value.Next, false);
            Assert.That(a.Value.Players[0].Platform, Is.EqualTo(AuthPlatform.IOS)); Assert.That(c.Value.Players.Count, Is.EqualTo(1)); Assert.That(native.loads, Is.EqualTo(1));
        }
        [Test] public async Task PhotoRevocationInvalidatesOnlyItsOwningSession() {
            await session.Load(1, null, false); var version = session.State.InvalidationVersion;
            session.PhotoError(41, FriendCode.Denied, FriendFailure.Error(FriendCode.Denied, "LoadPhoto")); Assert.That(session.State.InvalidationVersion, Is.EqualTo(version));
            session.PhotoError(42, FriendCode.Denied, FriendFailure.Error(FriendCode.Denied, "LoadPhoto")); Assert.That(session.State.Access, Is.EqualTo(FriendAccess.Denied)); Assert.That(session.State.InvalidationVersion, Is.GreaterThan(version));
        }
        [Test] public async Task PendingSimulationPreservesRequestedCountAndContinuation() {
            var fixture = RiseOn.Friend.Editor.FriendSimulationSettings.instance; var previous = fixture.scenario;
            using var platform = new RiseOn.Friend.Editor.SimulationPlatform(AuthPlatform.Android);
            try {
                fixture.scenario = RiseOn.Friend.Editor.FriendScenario.Paged;
                var first = await platform.Load(2, true, true); Assert.That(first.Value.players.Length, Is.EqualTo(2));
                fixture.scenario = RiseOn.Friend.Editor.FriendScenario.Pending;
                var waiting = platform.Load(1, false, false).AsTask(); Assert.That(waiting.IsCompleted, Is.False); platform.Complete();
                var next = await waiting; Assert.That(next.Value.players.Length, Is.EqualTo(1)); Assert.That(next.Value.players[0].id, Is.EqualTo("simulation-friend-2"));
            } finally { fixture.scenario = previous; }
        }
        private sealed class Fake : IFriendPlatform {
            internal AuthPlatform platform = AuthPlatform.Android;
            public AuthPlatform Platform => platform;
            internal FriendAccess access = FriendAccess.Granted;
            internal int calls, loads, checks, prompts, count, rows = 3;
            internal bool hidden, search, forced, fresh = true;
            internal AuthPlayer target;
            internal Result<NativePage, FriendCode> error;
            internal Result<FriendAccess, FriendCode> checkError;
            internal UniTaskCompletionSource<Result<NativePage, FriendCode>> pending;
            public UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) { calls++; checks++; return UniTask.FromResult(checkError ?? Result<FriendAccess, FriendCode>.Success(access, FriendCode.Success)); }
            public UniTask<Result<FriendAccess, FriendCode>> RequestAccess() { calls++; prompts++; access = FriendAccess.Granted; return UniTask.FromResult(Result<FriendAccess, FriendCode>.Success(access, FriendCode.Success)); }
            internal Result<NativePage, FriendCode> Page() { var data = new FriendRecord[rows]; for (var i = 0; i < rows; i++) data[i] = new FriendRecord { id = "native-" + i, name = hidden ? null : "Friend " + i }; return error ?? Result<NativePage, FriendCode>.Success(new NativePage { players = data, fresh = fresh }, FriendCode.Success); }
            public UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) { calls++; loads++; this.count = count; forced = force; return pending?.Task ?? UniTask.FromResult(Page()); }
            public UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) { calls++; this.target = target; search = target == null; return UniTask.FromResult(Result<FriendPresentation, FriendCode>.Success(FriendPresentation.Closed, FriendCode.Success)); }
            public void Invalidate() { }
            public void Dispose() { }
        }
    }
}