using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RiseOn.Auth;

namespace RiseOn.Friend {
    internal sealed class FriendsSession : IDisposable {
        private readonly IFriendsPlatform platform;
        private readonly Func<long, Task<FriendsError>> validate;
        private AuthPlatform authPlatform;
        private bool dispatching;
        private readonly Queue<FriendsState> notifications = new();
        private readonly Func<DateTime> now;
        private readonly List<Observer> observers = new();
        private readonly List<FriendPlayer> photos = new();
        private readonly Queue<FriendRecord> overflow = new();
        private bool signedIn, busy, disposed, more;
        private object query;
        private FriendCursor cursor;
        private DateTime? refreshed;
        private long epoch;
        internal FriendsState State { get; private set; } = new(FriendsAccess.Unknown, 0, 0, 0, FriendsInvalidation.None, null);
        internal FriendsSession(IFriendsPlatform platform, Func<long, Task<FriendsError>> validate, Func<DateTime> now = null) {
            this.platform = platform; this.validate = validate; this.now = now ?? (() => DateTime.UtcNow);
        }
        internal void SetAuth(AuthState auth) {
            SetAuth(auth.Status, auth.Platform, auth.Generation);
        }
        internal void SetAuth(AuthStatus status, AuthPlatform authPlatform, long generation) {
            if (disposed) return;
            this.authPlatform = authPlatform;
            var connected = status is AuthStatus.SignedIn;
            if (State.Generation == generation && signedIn == connected) return;
            signedIn = connected;
            Invalidate(FriendsInvalidation.SessionChanged, generation, platform.Platform is AuthPlatform.Unsupported ? FriendsAccess.Unsupported : FriendsAccess.Unknown);
        }
        internal IDisposable Observe(Action<FriendsState> callback) {
            var observer = new Observer(this, callback); observers.Add(observer); observer.Deliver(State); return observer;
        }
        private void Publish(FriendsAccess access, FriendsError error = null, FriendsInvalidation reason = FriendsInvalidation.None, long? generation = null) {
            State = new(access, generation ?? State.Generation, State.Version + 1, State.InvalidationVersion + (reason is FriendsInvalidation.None ? 0 : 1), reason, error);
            notifications.Enqueue(State);
            if (dispatching) return;
            dispatching = true;
            try { while (notifications.Count > 0) { var state = notifications.Dequeue(); foreach (var observer in observers.ToArray()) observer.Deliver(state); } }
            finally { dispatching = false; }
        }
        private long Invalidate(FriendsInvalidation reason, long? generation = null, FriendsAccess? access = null) {
            var stamp = ++epoch; query = null; cursor = null; overflow.Clear(); more = false; refreshed = null;
            foreach (var photo in photos) photo.ClearPhoto(); photos.Clear(); platform.Invalidate();
            Publish(access ?? State.Access, reason: reason, generation: generation);
            return stamp;
        }
        private bool Owns(long stamp) { return !disposed && epoch == stamp; }
        private FriendsResult<T> Stale<T>(string operation) { return new(new FriendsError(FriendsCode.StaleSession, operation, platform.Platform)); }
        private bool Access(FriendsAccess access, FriendsError error = null) {
            var stamp = epoch;
            if (State.Access != access) { stamp = Invalidate(FriendsInvalidation.AccessChanged, access: access); if (!Owns(stamp)) return false; }
            if (error != null || State.Error != null) Publish(access, error);
            return Owns(stamp);
        }
        private bool Expired => platform.Platform is AuthPlatform.Android && refreshed.HasValue && now().Date >= refreshed.Value.Date.AddDays(30);
        private bool Expire() { return !Expired || Owns(Invalidate(FriendsInvalidation.Expired)); }
        private FriendsResult<T> Fail<T>(FriendsCode code, string operation, string message = null) {
            var stamp = epoch;
            var error = new FriendsError(code, operation, platform.Platform, message); Publish(State.Access, error); return Owns(stamp) ? new(error) : Stale<T>(operation);
        }
        private FriendsResult<T> NativeFailure<T>(FriendsError error) {
            if (error.Code is FriendsCode.StaleSession) return new(error);
            var access = error.Code switch { FriendsCode.ConsentRequired => FriendsAccess.ConsentRequired, FriendsCode.Denied => FriendsAccess.Denied, FriendsCode.Restricted => FriendsAccess.Restricted, FriendsCode.Unsupported => FriendsAccess.Unsupported, _ => State.Access };
            return Access(access, error) ? new(error) : Stale<T>(error.Operation);
        }
        private async Task<FriendsResult<T>> Native<T>(Func<Task<FriendsResult<T>>> action, string operation) {
            var stamp = epoch;
            try { return await action(); }
            catch (Exception error) {
                return new(new FriendsError(disposed || stamp != epoch ? FriendsCode.StaleSession : FriendsCode.Configuration, operation, platform.Platform,
                    disposed || stamp != epoch ? null : error.Message, disposed || stamp != epoch ? null : error.GetType().FullName));
            }
        }
        private async Task<FriendsError> Guard(string operation) {
            if (platform.Platform is AuthPlatform.Unsupported) return new(FriendsCode.Unsupported, operation, platform.Platform);
            if (!signedIn || disposed) return new(FriendsCode.NotSignedIn, operation, platform.Platform);
            var generation = State.Generation;
            var valid = await validate(generation);
            if (disposed || !signedIn || State.Generation != generation) return new(FriendsCode.StaleSession, operation, platform.Platform);
            if (valid != null) return new(valid.Code, operation, platform.Platform, valid.Message, valid.VendorDomain, valid.VendorCode);
            if (platform.Platform != authPlatform) return new(FriendsCode.Configuration, operation, platform.Platform, "Friend and Auth must use the same platform.");
            return null;
        }
        internal async Task<FriendsResult<FriendPage>> Load(int count, FriendCursor next, bool force) {
            const string operation = "LoadFriends";
            if (count <= 0 || (force && next != null)) return Fail<FriendPage>(FriendsCode.InvalidArgument, operation);
            if (busy) return Fail<FriendPage>(FriendsCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendPage>(error);
                if (!Expire()) return Stale<FriendPage>(operation);
                if (next != null && (next != cursor || next.query != query)) return Fail<FriendPage>(FriendsCode.StaleCursor, operation);
                var stamp = epoch;
                var access = await Native(() => platform.CheckAccess(), "CheckAccess");
                if (disposed || epoch != stamp) return new(new FriendsError(FriendsCode.StaleSession, operation, platform.Platform));
                if (!access.Succeeded) return NativeFailure<FriendPage>(access.Error);
                if (access.Value is not (FriendsAccess.Granted or FriendsAccess.Unknown)) return NativeFailure<FriendPage>(new(AccessCode(access.Value), operation, platform.Platform));
                // A permission transition invalidates a previous query before any new data is published.
                if (access.Value is FriendsAccess.Granted && !Access(FriendsAccess.Granted)) return Stale<FriendPage>(operation);
                if (next != null && next != cursor) return Fail<FriendPage>(FriendsCode.StaleCursor, operation);
                var first = next == null;
                var forceNative = force || (platform.Platform is AuthPlatform.Android && !refreshed.HasValue);
                var previousRefresh = refreshed;
                if (first) { if (!Owns(Invalidate(FriendsInvalidation.Reloaded))) return Stale<FriendPage>(operation); refreshed = previousRefresh; query = new object(); }
                stamp = epoch;
                if (overflow.Count < count && (first || more)) {
                    var result = await Native(() => platform.Load(count, first, forceNative), operation);
                    if (disposed || epoch != stamp) return new(new FriendsError(FriendsCode.StaleSession, operation, platform.Platform));
                    if (!result.Succeeded) return NativeFailure<FriendPage>(result.Error);
                    if (first && forceNative && !result.Value.fresh) { if (!Owns(Invalidate(FriendsInvalidation.Expired))) return Stale<FriendPage>(operation); return Fail<FriendPage>(FriendsCode.Unavailable, operation, "The native refresh returned stale data."); }
                    if (State.Access is not FriendsAccess.Granted) { Publish(FriendsAccess.Granted); if (!Owns(stamp)) return Stale<FriendPage>(operation); }
                    foreach (var record in result.Value.players) overflow.Enqueue(record);
                    more = result.Value.more;
                    if (first && result.Value.fresh) refreshed = now();
                    if (platform.Platform is AuthPlatform.Android && !refreshed.HasValue) { if (!Owns(Invalidate(FriendsInvalidation.Expired))) return Stale<FriendPage>(operation); return Fail<FriendPage>(FriendsCode.Unavailable, operation, "The platform did not confirm a fresh friends response."); }
                }
                var players = new List<FriendPlayer>();
                while (players.Count < count && overflow.Count > 0) {
                    var record = overflow.Dequeue();
                    var player = new FriendPlayer(platform.Platform, record.id, State.Generation, record.name, record.photo, now, refreshed);
                    photos.Add(player); players.Add(player);
                }
                cursor = overflow.Count > 0 || more ? new FriendCursor(query) : null;
                Publish(State.Access);
                return Owns(stamp) ? new(new FriendPage(players.ToArray(), cursor)) : Stale<FriendPage>(operation);
            } catch (Exception error) { return NativeFailure<FriendPage>(new(FriendsCode.Configuration, operation, platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        internal async Task<FriendsResult<FriendsState>> RequestAccess() {
            const string operation = "RequestFriendsAccess";
            if (busy) return Fail<FriendsState>(FriendsCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendsState>(error);
                var stamp = Invalidate(FriendsInvalidation.Reloaded); if (!Owns(stamp)) return Stale<FriendsState>(operation);
                var result = await Native(platform.RequestAccess, operation);
                if (disposed || epoch != stamp) return new(new FriendsError(FriendsCode.StaleSession, operation, platform.Platform));
                if (!result.Succeeded) return NativeFailure<FriendsState>(result.Error);
                if (!Access(result.Value)) return Stale<FriendsState>(operation);
                if (result.Value is not FriendsAccess.Granted) return NativeFailure<FriendsState>(new(AccessCode(result.Value), operation, platform.Platform));
                return new(State);
            } catch (Exception error) { return NativeFailure<FriendsState>(new(FriendsCode.Configuration, operation, platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        internal async Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) {
            const string operation = "ShowAddFriend";
            if (busy) return Fail<FriendPresentation>(FriendsCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendPresentation>(error);
                if (target != null && target.Platform != platform.Platform) return Fail<FriendPresentation>(FriendsCode.InvalidPlayer, operation);
                if (target != null && target.Generation != State.Generation) return new(new FriendsError(FriendsCode.StaleSession, operation, platform.Platform));
                var stamp = epoch; var result = await Native(() => platform.Show(target), operation);
                if (disposed || epoch != stamp) return new(new FriendsError(FriendsCode.StaleSession, operation, platform.Platform));
                if (!result.Succeeded) return NativeFailure<FriendPresentation>(result.Error);
                return result;
            } catch (Exception error) { return NativeFailure<FriendPresentation>(new(FriendsCode.Configuration, operation, platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        internal void PhotoError(long generation, FriendsError error) {
            if (disposed || !signedIn || State.Generation != generation) return;
            if (error.Code is FriendsCode.Denied or FriendsCode.Restricted or FriendsCode.ConsentRequired) NativeFailure<bool>(error);
        }
        internal async Task Resume() {
            if (busy || !signedIn || disposed) return;
            busy = true;
            try {
                if (!Expire()) return; var error = await Guard("Resume"); if (error != null) { NativeFailure<bool>(error); return; }
                if (platform.Platform is AuthPlatform.Android && !Owns(Invalidate(FriendsInvalidation.Reloaded))) return;
                var stamp = epoch; var result = await Native(() => platform.CheckAccess(true), "Resume");
                if (disposed || stamp != epoch) return;
                if (!result.Succeeded) { NativeFailure<bool>(result.Error); return; }
                Access(result.Value);
            } catch (Exception error) { NativeFailure<bool>(new(FriendsCode.Configuration, "Resume", platform.Platform, error.Message, error.GetType().FullName)); }
            finally { busy = false; }
        }
        private static FriendsCode AccessCode(FriendsAccess access) {
            return access switch { FriendsAccess.Denied => FriendsCode.Denied, FriendsAccess.Restricted => FriendsCode.Restricted, FriendsAccess.Unsupported => FriendsCode.Unsupported, _ => FriendsCode.ConsentRequired };
        }
        public void Dispose() { if (disposed) return; disposed = true; signedIn = false; Invalidate(FriendsInvalidation.Shutdown); platform.Dispose(); foreach (var observer in observers.ToArray()) observer.Dispose(); }
        private sealed class Observer : IDisposable {
            private readonly FriendsSession owner;
            private readonly Action<FriendsState> callback;
            private long version = -1;
            private bool disposed;
            internal Observer(FriendsSession owner, Action<FriendsState> callback) { this.owner = owner; this.callback = callback ?? throw new ArgumentNullException(nameof(callback)); }
            internal void Deliver(FriendsState state) { if (disposed || state.Version <= version) return; version = state.Version; try { callback(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            public void Dispose() { FriendsThread.Post(() => { disposed = true; owner.observers.Remove(this); }); }
        }
    }
}