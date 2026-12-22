using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;

namespace RiseOn.Friend {
    internal sealed class FriendSession : IDisposable {
        private readonly IFriendPlatform platform;
        // Null when the player is still the signed-in one.
        private readonly Func<long, UniTask<Result<FriendCode>>> validate;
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
        internal FriendState State { get; private set; } = new(FriendAccess.Unknown, 0, 0, 0, FriendInvalidation.None, FriendCode.Success, null);
        internal FriendSession(IFriendPlatform platform, Func<long, UniTask<Result<FriendCode>>> validate, Func<DateTime> now = null) {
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
        private void Publish(FriendAccess access, FriendCode code = FriendCode.Success, ResultError error = null, FriendInvalidation reason = FriendInvalidation.None, long? generation = null) {
            State = new(access, generation ?? State.Generation, State.Version + 1, State.InvalidationVersion + (reason is FriendInvalidation.None ? 0 : 1), reason, code, error);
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
        private void Access(FriendAccess access, FriendCode code = FriendCode.Success, ResultError error = null) {
            if (State.Access != access) Invalidate(FriendInvalidation.AccessChanged, access: access);
            if (error != null || State.Error != null) Publish(access, code, error);
        }
        private bool Expired => platform.Platform is AuthPlatform.Android && refreshed.HasValue && now().Date >= refreshed.Value.Date.AddDays(30);
        private void Expire() { if (Expired) Invalidate(FriendInvalidation.Expired); }
        private Result<T, FriendCode> Fail<T>(FriendCode code, string operation, string message = null) {
            var error = FriendFailure.Error(code, operation, message); Publish(State.Access, code, error); return Result<T, FriendCode>.Failure(code, error);
        }
        private Result<T, FriendCode> NativeFailure<T>(FriendCode code, ResultError error) {
            if (code is FriendCode.StaleSession) return Result<T, FriendCode>.Failure(code, error);
            var access = code switch { FriendCode.ConsentRequired => FriendAccess.ConsentRequired, FriendCode.Denied => FriendAccess.Denied, FriendCode.Restricted => FriendAccess.Restricted, FriendCode.Unsupported => FriendAccess.Unsupported, _ => State.Access };
            Access(access, code, error); return Result<T, FriendCode>.Failure(code, error);
        }
        // Null when the operation may run.
        private async UniTask<Result<FriendCode>> Guard(string operation) {
            if (platform.Platform is AuthPlatform.Unsupported) return Stop(FriendCode.Unsupported);
            if (!signedIn || disposed) return Stop(FriendCode.NotSignedIn);
            var generation = State.Generation;
            var valid = await validate(generation);
            if (disposed || !signedIn || State.Generation != generation) return Stop(FriendCode.StaleSession);
            if (valid != null) return Stop(valid.Code, valid.Error.Message, valid.Error.VendorDomain, valid.Error.VendorCode);
            if (platform.Platform != authPlatform) return Stop(FriendCode.Configuration, "Friend and Auth must use the same platform.");
            return null;

            Result<FriendCode> Stop(FriendCode code, string message = null, string vendorDomain = null, string vendorCode = null) =>
                Result<FriendCode>.Failure(code, FriendFailure.Error(code, operation, message, vendorDomain, vendorCode));
        }
        internal async UniTask<Result<FriendPage, FriendCode>> Load(int count, FriendCursor next, bool force) {
            const string operation = "LoadFriends";
            if (count <= 0 || (force && next != null)) return Fail<FriendPage>(FriendCode.InvalidArgument, operation);
            if (busy) return Fail<FriendPage>(FriendCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendPage>(error.Code, error.Error);
                Expire();
                if (next != null && (next != cursor || next.query != query)) return Fail<FriendPage>(FriendCode.StaleCursor, operation);
                var stamp = epoch;
                var access = await platform.CheckAccess();
                if (disposed || epoch != stamp) return FriendFailure.Of<FriendPage>(FriendCode.StaleSession, operation);
                if (!access.IsSuccess) return NativeFailure<FriendPage>(access.Code, access.Error);
                if (access.Value is not (FriendAccess.Granted or FriendAccess.Unknown)) return NativeFailure<FriendPage>(AccessCode(access.Value), FriendFailure.Error(AccessCode(access.Value), operation));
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
                    if (disposed || epoch != stamp) return FriendFailure.Of<FriendPage>(FriendCode.StaleSession, operation);
                    if (!result.IsSuccess) return NativeFailure<FriendPage>(result.Code, result.Error);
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
                return Result<FriendPage, FriendCode>.Success(new FriendPage(players.ToArray(), cursor), FriendCode.Success);
            } catch (Exception error) { return NativeFailure<FriendPage>(FriendCode.Configuration, Fault(error, operation)); }
            finally { busy = false; }
        }
        internal async UniTask<Result<FriendState, FriendCode>> RequestAccess() {
            const string operation = "RequestFriendsAccess";
            if (busy) return Fail<FriendState>(FriendCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendState>(error.Code, error.Error);
                Invalidate(FriendInvalidation.Reloaded); var stamp = epoch;
                var result = await platform.RequestAccess();
                if (disposed || epoch != stamp) return FriendFailure.Of<FriendState>(FriendCode.StaleSession, operation);
                if (!result.IsSuccess) return NativeFailure<FriendState>(result.Code, result.Error);
                Access(result.Value);
                if (result.Value is not FriendAccess.Granted) return NativeFailure<FriendState>(AccessCode(result.Value), FriendFailure.Error(AccessCode(result.Value), operation));
                return Result<FriendState, FriendCode>.Success(State, FriendCode.Success);
            } catch (Exception error) { return NativeFailure<FriendState>(FriendCode.Configuration, Fault(error, operation)); }
            finally { busy = false; }
        }
        internal async UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) {
            const string operation = "ShowAddFriend";
            if (busy) return Fail<FriendPresentation>(FriendCode.Busy, operation);
            busy = true;
            try {
                var error = await Guard(operation); if (error != null) return NativeFailure<FriendPresentation>(error.Code, error.Error);
                if (target != null && target.Platform != platform.Platform) return Fail<FriendPresentation>(FriendCode.InvalidPlayer, operation);
                if (target != null && target.Generation != State.Generation) return FriendFailure.Of<FriendPresentation>(FriendCode.StaleSession, operation);
                var stamp = epoch; var result = await platform.Show(target);
                if (disposed || epoch != stamp) return FriendFailure.Of<FriendPresentation>(FriendCode.StaleSession, operation);
                if (!result.IsSuccess) return NativeFailure<FriendPresentation>(result.Code, result.Error);
                return result;
            } catch (Exception error) { return NativeFailure<FriendPresentation>(FriendCode.Configuration, Fault(error, operation)); }
            finally { busy = false; }
        }
        internal void PhotoError(long generation, FriendCode code, ResultError error) {
            if (disposed || !signedIn || State.Generation != generation) return;
            if (code is FriendCode.Denied or FriendCode.Restricted or FriendCode.ConsentRequired) NativeFailure<bool>(code, error);
        }
        internal async UniTask Resume() {
            if (busy || !signedIn || disposed) return;
            busy = true;
            try {
                Expire(); var error = await Guard("Resume"); if (error != null) { NativeFailure<bool>(error.Code, error.Error); return; }
                if (platform.Platform is AuthPlatform.Android) Invalidate(FriendInvalidation.Reloaded);
                var stamp = epoch; var result = await platform.CheckAccess(true);
                if (disposed || stamp != epoch) return;
                if (!result.IsSuccess) { NativeFailure<bool>(result.Code, result.Error); return; }
                Access(result.Value);
            } catch (Exception error) { NativeFailure<bool>(FriendCode.Configuration, Fault(error, "Resume")); }
            finally { busy = false; }
        }
        private static ResultError Fault(Exception error, string operation) =>
            FriendFailure.Error(FriendCode.Configuration, operation, error.Message, vendorCode: error.GetType().FullName, exception: error);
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