using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;

namespace RiseOn.Friend.Tests {
    internal sealed class FriendsSessionTests {
        private Fake native;
        private FriendsSession session;
        private DateTime now;
        [SetUp] public void Setup() {
            FriendSdk.Capture(); now = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
            native = new Fake(); session = new FriendsSession(native, _ => Task.FromResult<FriendsError>(null), () => now);
            session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 42);
        }
        [TearDown] public void Teardown() { session.Dispose(); }
        [Test] public async Task LocalOnlyNeverCallsNative() {
            session.SetAuth(AuthStatus.LocalOnly, AuthPlatform.Android, 43);
            Assert.That((await session.Load(2, null, false)).Error.Code, Is.EqualTo(FriendsCode.NotSignedIn));
            Assert.That((await session.RequestAccess()).Error.Code, Is.EqualTo(FriendsCode.NotSignedIn));
            Assert.That((await session.Show(null)).Error.Code, Is.EqualTo(FriendsCode.NotSignedIn)); Assert.That(native.calls, Is.Zero);
        }
        [TestCase(0)] [TestCase(-1)] public async Task CountMustBePositive(int count) { Assert.That((await session.Load(count, null, false)).Error.Code, Is.EqualTo(FriendsCode.InvalidArgument)); Assert.That(native.calls, Is.Zero); }
        [Test] public async Task ForceReloadIsOnlyForFirstPage() { var first = await session.Load(2, null, false); Assert.That((await session.Load(2, first.Value.Next, true)).Error.Code, Is.EqualTo(FriendsCode.InvalidArgument)); }
        [Test] public async Task CopiesOverflowWithoutExtraNativeCall() {
            native.rows = 5; var first = await session.Load(2, null, false); var second = await session.Load(2, first.Value.Next, false); var third = await session.Load(2, second.Value.Next, false);
            Assert.That(first.Value.Players.Count, Is.EqualTo(2)); Assert.That(second.Value.Players[0].Id, Is.EqualTo("native-2")); Assert.That(third.Value.Players.Count, Is.EqualTo(1)); Assert.That(third.Value.Next, Is.Null); Assert.That(native.loads, Is.EqualTo(1));
        }
        [Test] public async Task ReloadMakesOldCursorStale() { var first = await session.Load(1, null, false); await session.Load(1, null, true); Assert.That((await session.Load(1, first.Value.Next, false)).Error.Code, Is.EqualTo(FriendsCode.StaleCursor)); }
        [Test] public async Task ConsumedCursorCannotRepeat() { var first = await session.Load(1, null, false); await session.Load(1, first.Value.Next, false); Assert.That((await session.Load(1, first.Value.Next, false)).Error.Code, Is.EqualTo(FriendsCode.StaleCursor)); }
        [Test] public async Task EmptyListSucceedsWithoutCursor() { native.rows = 0; var result = await session.Load(2, null, false); Assert.That(result.Succeeded, Is.True); Assert.That(result.Value.Players, Is.Empty); Assert.That(result.Value.Next, Is.Null); }
        [Test] public async Task HiddenNameStaysNull() { native.hidden = true; var result = await session.Load(2, null, false); Assert.That(result.Value.Players[0].DisplayName, Is.Null); }
        [TestCase(FriendsAccess.ConsentRequired, FriendsCode.ConsentRequired)]
        [TestCase(FriendsAccess.Denied, FriendsCode.Denied)]
        [TestCase(FriendsAccess.Restricted, FriendsCode.Restricted)]
        [TestCase(FriendsAccess.Unsupported, FriendsCode.Unsupported)]
        public async Task PassiveLoadNeverPrompts(FriendsAccess access, FriendsCode code) { native.access = access; var result = await session.Load(2, null, false); Assert.That(result.Error.Code, Is.EqualTo(code)); Assert.That(native.loads, Is.Zero); Assert.That(native.prompts, Is.Zero); Assert.That(session.State.Access, Is.EqualTo(access)); }
        [Test] public async Task ExplicitRequestGrantsAccess() { native.access = FriendsAccess.ConsentRequired; var result = await session.RequestAccess(); Assert.That(result.Succeeded, Is.True); Assert.That(result.Value.Access, Is.EqualTo(FriendsAccess.Granted)); Assert.That(native.prompts, Is.EqualTo(1)); }
        [Test] public async Task RevocationInvalidatesPreviouslyReturnedCursor() {
            var first = await session.Load(1, null, false); var invalidation = session.State.InvalidationVersion; native.access = FriendsAccess.Denied;
            await session.Resume(); Assert.That(session.State.Access, Is.EqualTo(FriendsAccess.Denied)); Assert.That(session.State.InvalidationVersion, Is.GreaterThan(invalidation));
            Assert.That((await session.Load(1, first.Value.Next, false)).Error.Code, Is.EqualTo(FriendsCode.StaleCursor));
        }
        [Test] public async Task NoDefaultPageCap() { await session.Load(1234, null, false); Assert.That(native.count, Is.EqualTo(1234)); }
        [Test] public async Task AccountSwitchDiscardsLateCallback() {
            native.pending = new(); var task = session.Load(2, null, false); session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 43); var state = session.State;
            native.pending.SetResult(native.Page()); Assert.That((await task).Error.Code, Is.EqualTo(FriendsCode.StaleSession)); Assert.That(session.State, Is.SameAs(state));
        }
        [Test] public async Task BusyIncludesGuardAndNativeWait() {
            native.pending = new(); var task = session.Load(2, null, false);
            Assert.That((await session.Load(2, null, false)).Error.Code, Is.EqualTo(FriendsCode.Busy)); Assert.That((await session.Show(null)).Error.Code, Is.EqualTo(FriendsCode.Busy));
            native.pending.SetResult(native.Page()); Assert.That((await task).Succeeded, Is.True);
        }
        [Test] public async Task CancelingWaiterDoesNotReleaseNativeGate() {
            native.pending = new(); using var token = new CancellationTokenSource(); var operation = session.Load(2, null, false); var waiter = FriendsThread.Wait(operation, token.Token, AuthPlatform.Android, "LoadFriends"); token.Cancel();
            Assert.That((await waiter).Error.Code, Is.EqualTo(FriendsCode.Canceled)); Assert.That((await session.Load(2, null, false)).Error.Code, Is.EqualTo(FriendsCode.Busy)); native.pending.SetResult(native.Page()); Assert.That((await operation).Succeeded, Is.True);
        }
        [Test] public async Task CalendarExpiryInvalidatesBeforeFailedRefresh() {
            var first = await session.Load(1, null, false); var invalidation = session.State.InvalidationVersion;
            now = now.Date.AddDays(30); native.error = new(FriendsCode.Unavailable, "LoadFriends", AuthPlatform.Android, "Offline", "PGS", "26504");
            var result = await session.Load(1, null, false); Assert.That(result.Error.VendorCode, Is.EqualTo("26504")); Assert.That(session.State.InvalidationVersion, Is.GreaterThan(invalidation));
            Assert.That(native.forced, Is.True); Assert.That((await session.Load(1, first.Value.Next, false)).Error.Code, Is.EqualTo(FriendsCode.StaleCursor));
        }
        [Test] public async Task CachedReloadDoesNotExtendCalendarDeadline() {
            await session.Load(1, null, false); now = now.AddDays(29); native.fresh = false; Assert.That((await session.Load(1, null, false)).Succeeded, Is.True);
            now = now.Date.AddDays(1); var result = await session.Load(1, null, false); Assert.That(result.Succeeded, Is.False); Assert.That(native.forced, Is.True);
        }
        [Test] public async Task NetworkErrorDoesNotBecomeDenied() { await session.Load(1, null, false); native.checkError = new(FriendsCode.Unavailable, "CheckAccess", AuthPlatform.Android, "Offline", "Network", "7"); await session.Resume(); Assert.That(session.State.Access, Is.EqualTo(FriendsAccess.Granted)); Assert.That(session.State.Error.VendorDomain, Is.EqualTo("Network")); }
        [Test] public async Task AddFriendDoesNotRequestListConsent() { native.access = FriendsAccess.Denied; var result = await session.Show(null); Assert.That(result.Succeeded, Is.True); Assert.That(native.prompts, Is.Zero); Assert.That(native.checks, Is.Zero); Assert.That(native.search, Is.True); }
        [Test] public async Task AndroidTargetIsPassedThrough() { var target = AuthPlayer.FromPlatformId(AuthPlatform.Android, "opaque", 42); await session.Show(target); Assert.That(native.target, Is.SameAs(target)); }
        [Test] public async Task OtherPlatformTargetIsInvalid() { var result = await session.Show(AuthPlayer.FromPlatformId(AuthPlatform.IOS, "opaque", 42)); Assert.That(result.Error.Code, Is.EqualTo(FriendsCode.InvalidPlayer)); Assert.That(native.calls, Is.Zero); }
        [Test] public async Task StaleTargetIsRejected() { var result = await session.Show(AuthPlayer.FromPlatformId(AuthPlatform.Android, "opaque", 41)); Assert.That(result.Error.Code, Is.EqualTo(FriendsCode.StaleSession)); }
        [Test] public void ObserveReplaysOnceAndDisposeStopsDelivery() { var seen = new List<long>(); var observer = session.Observe(state => seen.Add(state.Version)); Assert.That(seen.Count, Is.EqualTo(1)); session.SetAuth(AuthStatus.LocalOnly, AuthPlatform.Android, 43); observer.Dispose(); session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 44); Assert.That(seen.Count, Is.EqualTo(2)); }
        [Test] public void ReentrantObserversReceiveVersionsInOrder() {
            var first = new List<long>(); var second = new List<long>(); var trigger = false;
            using var a = session.Observe(state => { first.Add(state.Version); if (trigger) { trigger = false; session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 44); } });
            using var b = session.Observe(state => second.Add(state.Version)); trigger = true; session.SetAuth(AuthStatus.LocalOnly, AuthPlatform.Android, 43);
            Assert.That(second, Is.EqualTo(first));
        }
        [Test] public async Task ForcedRefreshNeverReturnsStaleNativeData() {
            await session.Load(1, null, false); native.fresh = false;
            var result = await session.Load(1, null, true); Assert.That(result.Error.Code, Is.EqualTo(FriendsCode.Unavailable)); Assert.That(native.forced, Is.True);
        }
        [Test] public async Task AccountSwitchDuringGuardDoesNotPublishOldError() {
            var completion = new TaskCompletionSource<FriendsError>();
            using var waiting = new FriendsSession(native, _ => completion.Task); waiting.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 1);
            var load = waiting.Load(2, null, false); waiting.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 2); var state = waiting.State;
            completion.SetResult(null); Assert.That((await load).Error.Code, Is.EqualTo(FriendsCode.StaleSession)); Assert.That(waiting.State, Is.SameAs(state));
        }
        [Test] public async Task IOSArrayIsPagedInManagedMemory() {
            native.platform = AuthPlatform.IOS; native.rows = 5; session.SetAuth(AuthStatus.SignedIn, AuthPlatform.IOS, 43);
            var a = await session.Load(2, null, false); var b = await session.Load(2, a.Value.Next, false); var c = await session.Load(2, b.Value.Next, false);
            Assert.That(a.Value.Players[0].Platform, Is.EqualTo(AuthPlatform.IOS)); Assert.That(c.Value.Players.Count, Is.EqualTo(1)); Assert.That(native.loads, Is.EqualTo(1));
        }
        [Test] public async Task PhotoRevocationInvalidatesOnlyItsOwningSession() {
            await session.Load(1, null, false); var version = session.State.InvalidationVersion;
            session.PhotoError(41, new(FriendsCode.Denied, "LoadPhoto", AuthPlatform.Android)); Assert.That(session.State.InvalidationVersion, Is.EqualTo(version));
            session.PhotoError(42, new(FriendsCode.Denied, "LoadPhoto", AuthPlatform.Android)); Assert.That(session.State.Access, Is.EqualTo(FriendsAccess.Denied)); Assert.That(session.State.InvalidationVersion, Is.GreaterThan(version));
        }
        [Test] public async Task PendingSimulationPreservesRequestedCountAndContinuation() {
            var fixture = RiseOn.Friend.Editor.FriendsSimulationSettings.instance; var previous = fixture.scenario;
            using var platform = new RiseOn.Friend.Editor.SimulationPlatform(AuthPlatform.Android);
            try {
                fixture.scenario = RiseOn.Friend.Editor.FriendsScenario.Paged;
                var first = await platform.Load(2, true, true); Assert.That(first.Value.players.Length, Is.EqualTo(2));
                fixture.scenario = RiseOn.Friend.Editor.FriendsScenario.Pending;
                var waiting = platform.Load(1, false, false); Assert.That(waiting.IsCompleted, Is.False); platform.Complete();
                var next = await waiting; Assert.That(next.Value.players.Length, Is.EqualTo(1)); Assert.That(next.Value.players[0].id, Is.EqualTo("simulation-friend-2"));
            } finally { fixture.scenario = previous; }
        }
        private sealed class Fake : IFriendsPlatform {
            internal AuthPlatform platform = AuthPlatform.Android;
            public AuthPlatform Platform => platform;
            internal FriendsAccess access = FriendsAccess.Granted;
            internal int calls, loads, checks, prompts, count, rows = 3;
            internal bool hidden, search, forced, fresh = true;
            internal AuthPlayer target;
            internal FriendsError error, checkError;
            internal TaskCompletionSource<FriendsResult<NativePage>> pending;
            public Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false) { calls++; checks++; return Task.FromResult(checkError == null ? new FriendsResult<FriendsAccess>(access) : new FriendsResult<FriendsAccess>(checkError)); }
            public Task<FriendsResult<FriendsAccess>> RequestAccess() { calls++; prompts++; access = FriendsAccess.Granted; return Task.FromResult(new FriendsResult<FriendsAccess>(access)); }
            internal FriendsResult<NativePage> Page() { var data = new FriendRecord[rows]; for (var i = 0; i < rows; i++) data[i] = new FriendRecord { id = "native-" + i, name = hidden ? null : "Friend " + i }; return error != null ? new(error) : new(new NativePage { players = data, fresh = fresh }); }
            public Task<FriendsResult<NativePage>> Load(int count, bool first, bool force) { calls++; loads++; this.count = count; forced = force; return pending?.Task ?? Task.FromResult(Page()); }
            public Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) { calls++; this.target = target; search = target == null; return Task.FromResult(new FriendsResult<FriendPresentation>(FriendPresentation.Closed)); }
            public void Invalidate() { }
            public void Dispose() { }
        }
    }
}