using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth;

namespace RiseOn.Friend.Tests {
    // These tests own a genuine FriendsSession. Only the native adapter and Auth validator
    // are controlled; callback dispatch, query ownership and all state transitions are real.
    internal sealed class FriendsReentrancyTests {
        public enum Boundary { LoadAccess, LoadReload, LoadCompletion, RequestReload, RequestAccess, ResumeReload, LoadDenied, LoadExpiry, ResumeExpiry, ForcedStaleRefresh, LoadLateGrant, InvalidArgument, NativeErrorPublication, AccessErrorClearing }
        public enum Retirement { Shutdown, AccountChange, SignOut }
        private Adapter native;
        private FriendsSession session;
        private DateTime now;

        [SetUp] public void Setup() {
            FriendSdk.Capture();
            now = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
            native = new Adapter();
            session = new FriendsSession(native, _ => Task.FromResult<FriendsError>(null), () => now);
            session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 42);
        }
        [TearDown] public void Teardown() { session.Dispose(); }
        private static IEnumerable Cases() {
            foreach (Boundary boundary in Enum.GetValues(typeof(Boundary)))
                foreach (Retirement retirement in Enum.GetValues(typeof(Retirement)))
                    yield return new TestCaseData(boundary, retirement).SetName("ObserverRetirement_" + boundary + "_" + retirement);
        }
        [TestCaseSource(nameof(Cases))]
        public async Task ObserverRetirementStopsTheOwningOperation(Boundary boundary, Retirement retirement) {
            if (boundary is Boundary.LoadExpiry or Boundary.ResumeExpiry or Boundary.ForcedStaleRefresh) {
                Assert.That((await session.Load(1, null, false)).Succeeded, Is.True, "Arrange a real fresh query");
                if (boundary is Boundary.ForcedStaleRefresh) native.fresh = false;
                else now = now.Date.AddDays(30);
            }
            if (boundary is Boundary.LoadDenied or Boundary.AccessErrorClearing) native.access = FriendsAccess.Denied;
            if (boundary is Boundary.AccessErrorClearing) {
                Assert.That((await session.Load(1, null, false)).Error.Code, Is.EqualTo(FriendsCode.Denied));
                native.access = FriendsAccess.Granted;
            }
            if (boundary is Boundary.LoadLateGrant) native.access = FriendsAccess.Unknown;
            if (boundary is Boundary.NativeErrorPublication) native.checkError = new(FriendsCode.Unavailable, "CheckAccess", AuthPlatform.Android);
            bool retired = false;
            int callsAtRetirement = -1;
            FriendsState replacement = null;
            using var observer = session.Observe(state => {
                if (retired || !Matches(boundary, state)) return;
                retired = true;
                callsAtRetirement = native.calls;
                Retire(retirement);
                replacement = session.State;
            });
            FriendsCode? code = null;
            bool? succeeded = null;
            if (boundary is Boundary.ResumeReload or Boundary.ResumeExpiry) await session.Resume();
            else if (boundary is Boundary.RequestReload or Boundary.RequestAccess) {
                var result = await session.RequestAccess(); succeeded = result.Succeeded; code = result.Error?.Code;
            } else {
                var result = await session.Load(boundary is Boundary.InvalidArgument ? 0 : 1, null, boundary is Boundary.ForcedStaleRefresh);
                succeeded = result.Succeeded; code = result.Error?.Code;
            }
            Assert.That(retired, Is.True, "The actual synchronous notification must reach the selected boundary");
            Assert.That(native.calls, Is.EqualTo(callsAtRetirement), "A retired continuation must not start native work");
            Assert.That(session.State, Is.SameAs(replacement), "Old completion/error must not overwrite the replacement state");
            if (succeeded.HasValue) {
                Assert.That(succeeded.Value, Is.False);
                Assert.That(code, Is.EqualTo(FriendsCode.StaleSession));
            }
        }
        private bool Matches(Boundary boundary, FriendsState state) {
            return boundary switch {
                Boundary.LoadAccess or Boundary.RequestAccess => state.Invalidation is FriendsInvalidation.AccessChanged && state.Access is FriendsAccess.Granted,
                Boundary.LoadReload or Boundary.RequestReload or Boundary.ResumeReload => state.Invalidation is FriendsInvalidation.Reloaded,
                Boundary.LoadCompletion => state.Invalidation is FriendsInvalidation.None && native.loads > 0,
                Boundary.LoadDenied => state.Invalidation is FriendsInvalidation.AccessChanged && state.Access is FriendsAccess.Denied,
                Boundary.LoadExpiry or Boundary.ResumeExpiry or Boundary.ForcedStaleRefresh => state.Invalidation is FriendsInvalidation.Expired,
                Boundary.LoadLateGrant => state.Invalidation is FriendsInvalidation.None && state.Access is FriendsAccess.Granted && native.loads > 0,
                Boundary.InvalidArgument => state.Error?.Code is FriendsCode.InvalidArgument,
                Boundary.NativeErrorPublication => state.Error?.Code is FriendsCode.Unavailable,
                Boundary.AccessErrorClearing => state.Invalidation is FriendsInvalidation.None && state.Access is FriendsAccess.Granted && state.Error == null,
                _ => false
            };
        }
        private void Retire(Retirement retirement) {
            if (retirement is Retirement.Shutdown) session.Dispose();
            else session.SetAuth(retirement is Retirement.AccountChange ? AuthStatus.SignedIn : AuthStatus.LocalOnly, AuthPlatform.Android, 43);
        }
        [Test] public void DisposedSessionIgnoresReentrantAuthDelivery() {
            using var observer = session.Observe(state => {
                if (state.Invalidation is FriendsInvalidation.Shutdown) session.SetAuth(AuthStatus.SignedIn, AuthPlatform.Android, 43);
            });
            session.Dispose();
            var retired = session.State;
            session.SetAuth(AuthStatus.SignedIn, AuthPlatform.IOS, 44);
            Assert.That(retired.Invalidation, Is.EqualTo(FriendsInvalidation.Shutdown));
            Assert.That(retired.Generation, Is.EqualTo(42));
            Assert.That(session.State, Is.SameAs(retired));
            Assert.That(native.disposals, Is.EqualTo(1));
        }
        private sealed class Adapter : IFriendsPlatform {
            internal int calls, loads, disposals;
            internal bool fresh = true;
            internal FriendsAccess access = FriendsAccess.Granted;
            internal FriendsError checkError;
            public AuthPlatform Platform => AuthPlatform.Android;
            public Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false) {
                calls++; return Task.FromResult(checkError == null ? new FriendsResult<FriendsAccess>(access) : new FriendsResult<FriendsAccess>(checkError));
            }
            public Task<FriendsResult<FriendsAccess>> RequestAccess() { calls++; return Task.FromResult(new FriendsResult<FriendsAccess>(access)); }
            public Task<FriendsResult<NativePage>> Load(int count, bool first, bool force) {
                calls++; loads++; return Task.FromResult(new FriendsResult<NativePage>(new NativePage { fresh = fresh, players = new[] { new FriendRecord { id = "owned-native-player" } } }));
            }
            public Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) { calls++; return Task.FromResult(new FriendsResult<FriendPresentation>(FriendPresentation.Closed)); }
            public void Invalidate() { }
            public void Dispose() { disposals++; }
        }
    }
}