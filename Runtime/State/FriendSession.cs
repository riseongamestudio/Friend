using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RiseOn.Auth;

namespace RiseOn.Friend {
    internal sealed class FriendSession : IDisposable {
        private readonly IFriendPlatform platform;
        private readonly Func<long, Task<FriendError>> validate;
        private AuthPlatform authPlatform;
        private bool dispatching;
        private readonly Queue<FriendState> notifications = new();
        private readonly Func<DateTime> now;
        private readonly List<Observer> observers = new();
        private readonly List<FriendPlayer> photos = new();
        private readonly Queue<FriendRecord> overflow = new();
        private bool signedIn, busy, disposed, more;
        private object query;
        private FriendCursor cursor;
        private DateTime? refreshed;
        private long epoch;
        internal FriendState State { get; private set; } = new(FriendAccess.Unknown, 0, 0, 0, FriendInvalidation.None, null);
        internal FriendSession(IFriendPlatform platform, Func<long, Task<FriendError>> validate, Func<DateTime> now = null) {
            this.platform = platform; this.validate = validate; this.now = now ?? (() => DateTime.UtcNow);
        }
        internal void SetAuth(AuthState auth) {
            SetAuth(auth.Status, auth.Platform, auth.Generation);
        }
        internal void SetAuth(AuthStatus status, AuthPlatform authPlatform, long generation) {
            this.authPlatform = authPlatform;
            var connected = status is AuthStatus.SignedIn;
            if (State.Generation == generation && signedIn == connected) return;
            signedIn = connected;
            Invalidate(FriendInvalidation.SessionChanged, generation, platform.Platform is AuthPlatform.Unsupported ? FriendAccess.Unsupported : FriendAccess.Unknown);
        }
        internal IDisposable Observe(Action<FriendState> callback) {
            var observer = new Observer(this, callback); observers.Add(observer); observer.Deliver(State); return observer;
        }
        private void Publish(FriendAccess access, FriendError error = null, FriendInvalidation reason = FriendInvalidation.None, long? generation = null) {
            State = new(access, generation ?? State.Generation, State.Version + 1, State.InvalidationVersion + (reason is FriendInvalidation.None ? 0 : 1), reason, error);
            notifications.Enqueue(State);
            if (dispatching) return;
            dispatching = true;
            try { while (notifications.Count > 0) { var state = notifications.Dequeue(); foreach (var observer in observers.ToArray()) observer.Deliver(state); } }
            finally { dispatching = false; }
        }
        private void Invalidate(FriendInvalidation reason, long? generation = null, FriendAccess? access = null) {
            ++epoch; query = null; cursor = null; overflow.Clear(); more = false; refreshed = null;
            foreach (var photo in photos) photo.ClearPhoto(); photos.Clear(); platform.Invalidate();
            Publish(access ?? State.Access, reason: reason, generation: generation);
        }
        private void Access(FriendAccess access, FriendError error = null) {
            if (State.Access != access) Invalidate(FriendInvalidation.AccessChanged, access: access);
            if (error != null || State.Error != null) Publish(access, error);
        }
        private bool Expired => platform.Platform is AuthPlatform.Android && refreshed.HasValue && now().Date >= refreshed.Value.Date.AddDays(30);
        private void Expire() { if (Expired) Invalidate(FriendInvalidation.Expired); }
        private FriendResult<T> Fail<T>(FriendCode code, string operation, string message = null) {
            var error = new FriendError(code, operation, platform.Platform, message); Publish(State.Access, error); return new(error);
        }
        private FriendResult<T> NativeFailure<T>(FriendError error) {
            if (error.Code is FriendCode.StaleSession) return new(error);
            var access = error.Code switch { FriendCode.ConsentRequired => FriendAccess.ConsentRequired, FriendCode.Denied => FriendAccess.Denied, FriendCode.Restricted => FriendAccess.Restricted, FriendCode.Unsupported => FriendAccess.Unsupported, _ => State.Access };
            Access(access, error); return new(error);
        }
        private async Task<FriendError> Guard(string operation) {
            if (platform.Platform is AuthPlatform.Unsupported) return new(FriendCode.Unsupported, operation, platform.Platform);
            if (!signedIn || disposed) return new(FriendCode.NotSignedIn, operation, platform.Platform);
            var generation = State.Generation;
            var valid = await validate(generation);
            if (disposed || !signedIn || State.Generation != generation) return new(FriendCode.StaleSession, operation, platform.Platform);
            if (valid != null) return new(valid.Code, operation, platform.Platform, valid.Message, valid.VendorDomain, valid.VendorCode);
            if (platform.Platform != authPlatform) return new(FriendCode.Configuration, operation, platform.Platform, "Friend and Auth must use the same platform.");
            return null;
        }
        internal async Task<FriendResult<FriendPage>> Load(int count, FriendCursor next, bool force) {
            const string operation = "LoadFriends";
            if (count <= 0 || (force && next != null)) return Fail<FriendPage>(FriendCode.InvalidArgument, operation);
            if (busy) return Fail<FriendPage>(FriendCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendPage>(error);
                Expire();
                if (next != null && (next != cursor || next.query != query)) return Fail<FriendPage>(FriendCode.StaleCursor, operation);
                var stamp = epoch;
                var access = await platform.CheckAccess();
                if (disposed || epoch != stamp) return new(new FriendError(FriendCode.StaleSession, operation, platform.Platform));
                if (!access.Succeeded) return NativeFailure<FriendPage>(access.Error);
                if (access.Value is not (FriendAccess.Granted or FriendAccess.Unknown)) return NativeFailure<FriendPage>(new(AccessCode(access.Value), operation, platform.Platform));
                // A permission transition invalidates a previous query before any new data is published.
                if (access.Value is FriendAccess.Granted) Access(FriendAccess.Granted);
                if (next != null && next != cursor) return Fail<FriendPage>(FriendCode.StaleCursor, operation);
                var first = next == null;
                var forceNative = force || (platform.Platform is AuthPlatform.Android && !refreshed.HasValue);
                var previousRefresh = refreshed;
                if (first) { Invalidate(FriendInvalidation.Reloaded); refreshed = previousRefresh; query = new object(); }
                stamp = epoch;
                if (overflow.Count < count && (first || more)) {
                    var result = await platform.Load(count, first, forceNative);
                    if (disposed || epoch != stamp) return new(new FriendError(FriendCode.StaleSession, operation, platform.Platform));
                    if (!result.Succeeded) return NativeFailure<FriendPage>(result.Error);
                    if (first && forceNative && !result.Value.fresh) { Invalidate(FriendInvalidation.Expired); return Fail<FriendPage>(FriendCode.Unavailable, operation, "The native refresh returned stale data."); }
                    if (State.Access is not FriendAccess.Granted) Publish(FriendAccess.Granted);
                    foreach (var record in result.Value.players) overflow.Enqueue(record);
                    more = result.Value.more;
                    if (first && result.Value.fresh) refreshed = now();
                    if (platform.Platform is AuthPlatform.Android && !refreshed.HasValue) { Invalidate(FriendInvalidation.Expired); return Fail<FriendPage>(FriendCode.Unavailable, operation, "The platform did not confirm a fresh friends response."); }
                }
                var players = new List<FriendPlayer>();
                while (players.Count < count && overflow.Count > 0) {
                    var record = overflow.Dequeue();
                    var player = new FriendPlayer(platform.Platform, record.id, State.Generation, record.name, record.photo, now, refreshed);
                    photos.Add(player); players.Add(player);
                }
                cursor = overflow.Count > 0 || more ? new FriendCursor(query) : null;
                Publish(State.Access);
                return new(new FriendPage(players.ToArray(), cursor));
            } catch (Exception error) { return NativeFailure<FriendPage>(new(FriendCode.Configuration, operation, platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        internal async Task<FriendResult<FriendState>> RequestAccess() {
            const string operation = "RequestFriendsAccess";
            if (busy) return Fail<FriendState>(FriendCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendState>(error);
                Invalidate(FriendInvalidation.Reloaded); var stamp = epoch;
                var result = await platform.RequestAccess();
                if (disposed || epoch != stamp) return new(new FriendError(FriendCode.StaleSession, operation, platform.Platform));
                if (!result.Succeeded) return NativeFailure<FriendState>(result.Error);
                Access(result.Value);
                if (result.Value is not FriendAccess.Granted) return NativeFailure<FriendState>(new(AccessCode(result.Value), operation, platform.Platform));
                return new(State);
            } catch (Exception error) { return NativeFailure<FriendState>(new(FriendCode.Configuration, operation, platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        internal async Task<FriendResult<FriendPresentation>> Show(AuthPlayer target) {
            const string operation = "ShowAddFriend";
            if (busy) return Fail<FriendPresentation>(FriendCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendPresentation>(error);
                if (target != null && target.Platform != platform.Platform) return Fail<FriendPresentation>(FriendCode.InvalidPlayer, operation);
                if (target != null && target.Generation != State.Generation) return new(new FriendError(FriendCode.StaleSession, operation, platform.Platform));
                var stamp = epoch; var result = await platform.Show(target);
                if (disposed || epoch != stamp) return new(new FriendError(FriendCode.StaleSession, operation, platform.Platform));
                if (!result.Succeeded) return NativeFailure<FriendPresentation>(result.Error);
                return result;
            } catch (Exception error) { return NativeFailure<FriendPresentation>(new(FriendCode.Configuration, operation, platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        internal void PhotoError(long generation, FriendError error) {
            if (disposed || !signedIn || State.Generation != generation) return;
            if (error.Code is FriendCode.Denied or FriendCode.Restricted or FriendCode.ConsentRequired) NativeFailure<bool>(error);
        }
        internal async Task Resume() {
            if (busy || !signedIn || disposed) return;
            busy = true;
            try {
                Expire(); var error = await Guard("Resume"); if (error != null) { NativeFailure<bool>(error); return; }
                if (platform.Platform is AuthPlatform.Android) Invalidate(FriendInvalidation.Reloaded);
                var stamp = epoch; var result = await platform.CheckAccess(true);
                if (disposed || stamp != epoch) return;
                if (!result.Succeeded) { NativeFailure<bool>(result.Error); return; }
                Access(result.Value);
            } catch (Exception error) { NativeFailure<bool>(new(FriendCode.Configuration, "Resume", platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        private static FriendCode AccessCode(FriendAccess access) {
            return access switch { FriendAccess.Denied => FriendCode.Denied, FriendAccess.Restricted => FriendCode.Restricted, FriendAccess.Unsupported => FriendCode.Unsupported, _ => FriendCode.ConsentRequired };
        }
        public void Dispose() { if (disposed) return; disposed = true; signedIn = false; Invalidate(FriendInvalidation.Shutdown); platform.Dispose(); foreach (var observer in observers.ToArray()) observer.Dispose(); }
        private sealed class Observer : IDisposable {
            private readonly FriendSession owner;
            private readonly Action<FriendState> callback;
            private long version = -1;
            private bool disposed;
            internal Observer(FriendSession owner, Action<FriendState> callback) { this.owner = owner; this.callback = callback ?? throw new ArgumentNullException(nameof(callback)); }
            internal void Deliver(FriendState state) { if (disposed || state.Version <= version) return; version = state.Version; try { callback(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            public void Dispose() { FriendThread.Post(() => { disposed = true; owner.observers.Remove(this); }); }
        }
    }
}