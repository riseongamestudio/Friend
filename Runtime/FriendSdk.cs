using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Friend {
    public static class FriendSdk {
        private static FriendSession session;
        private static FriendHost host;
        private static IDisposable auth;
        private static readonly List<Subscription> observers = new();
        private static FriendState initial = new(FriendAccess.Unknown, 0, 0, 0, FriendInvalidation.None, null);
        private static readonly FriendBootStep boot = new();
        internal static Func<IFriendPlatform> editorPlatform;
        internal static Action editorStarted, editorStopped;
        internal static Func<DateTime> editorClock;
        public static BootStep Boot => boot;
        public static FriendState State => session?.State ?? initial;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Shutdown(); initial = new(FriendAccess.Unknown, 0, 0, 0, FriendInvalidation.None, null); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        internal static void Capture() { FriendThread.Capture(); }
        internal static void Initialize() {
            if (session != null) return;
            if (AuthSdk.State.Status is AuthStatus.NotStarted or AuthStatus.Connecting) throw new InvalidOperationException("Run AuthSdk.Boot before FriendSdk.Boot.");
            var adapter = Application.platform switch {
                RuntimePlatform.Android => new AndroidFriends(),
                RuntimePlatform.IPhonePlayer => CreateIOS(),
                RuntimePlatform.WindowsEditor or RuntimePlatform.OSXEditor or RuntimePlatform.LinuxEditor => editorPlatform?.Invoke() ?? throw new InvalidOperationException("Select a Friend Editor simulation profile."),
                _ => Unsupported()
            };
            session = new FriendSession(adapter, async generation => {
                var result = await AuthSdk.ValidateSessionAsync(generation);
                return result.Succeeded ? null : new FriendError(result.Error.Code is AuthCode.StaleSession ? FriendCode.StaleSession : FriendCode.NotSignedIn, "ValidateSession", AuthSdk.State.Platform, result.Error.Message, result.Error.VendorDomain, result.Error.VendorCode);
            }, Application.isEditor ? editorClock : null);
            auth = AuthSdk.ObserveState(session.SetAuth);
            foreach (var observer in observers.ToArray()) observer.Attach(session);
            var owner = new GameObject("RiseOn Friend"); UnityEngine.Object.DontDestroyOnLoad(owner); host = owner.AddComponent<FriendHost>();
            if (Application.isEditor) editorStarted?.Invoke();

            static IFriendPlatform Unsupported() { UnityEngine.Debug.LogError("RiseOn Friend: this platform is unsupported; only Android and iOS have native friends."); return new UnsupportedPlatform(); }
            static IFriendPlatform CreateIOS() {
                IFriendPlatform value = null;
#if UNITY_IOS
                value = new IOSFriends();
#endif
                return value ?? throw new PlatformNotSupportedException("The iOS adapter is not compiled.");
            }
        }
        public static IDisposable ObserveState(Action<FriendState> callback) {
            return FriendThread.Call<IDisposable>(() => { var observer = new Subscription(callback); observers.Add(observer); if (session == null) observer.Deliver(initial); else observer.Attach(session); return observer; });
        }
        public static Task<FriendResult<FriendPage>> LoadFriendsAsync(int count, FriendCursor next = null, bool forceReload = false, CancellationToken token = default) {
            return Run(() => session.Load(count, next, forceReload), token, "LoadFriends");
        }
        public static Task<FriendResult<FriendState>> RequestFriendsAccessAsync(CancellationToken token = default) { return Run(() => PlannedLeave.During(session.RequestAccess()), token, "RequestFriendsAccess"); }
        public static Task<FriendResult<FriendPresentation>> ShowAddFriendAsync(AuthPlayer target = null, CancellationToken token = default) { return Run(() => PlannedLeave.During(session.Show(target)), token, "ShowAddFriend"); }
        private static Task<FriendResult<T>> Run<T>(Func<Task<FriendResult<T>>> action, CancellationToken token, string operation) {
            return FriendThread.Run(() => token.IsCancellationRequested ? Task.FromResult(new FriendResult<T>(new FriendError(FriendCode.Canceled, operation, AuthSdk.State.Platform))) : session == null
                ? Task.FromResult(new FriendResult<T>(new FriendError(FriendCode.NotStarted, operation, AuthSdk.State.Platform, "Run FriendSdk.Boot first.")))
                : FriendThread.Wait(action(), token, AuthSdk.State.Platform, operation));
        }
        internal static void PhotoError(long generation, FriendError error) { session?.PhotoError(generation, error); }
        internal static void Resume() { if (session != null) _ = session.Resume(); }
        internal static void Shutdown() {
            if (Application.isEditor) editorStopped?.Invoke();
            auth?.Dispose(); auth = null; session?.Dispose(); session = null;
            foreach (var observer in observers.ToArray()) observer.Dispose(); observers.Clear();
            var owner = host; host = null;
            if (owner != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(owner.gameObject); else UnityEngine.Object.DestroyImmediate(owner.gameObject); }
        }
        internal static void Destroyed(FriendHost owner) { if (host == owner) Shutdown(); }
        private sealed class Subscription : IDisposable {
            private readonly Action<FriendState> callback;
            private IDisposable attached;
            private FriendState delivered;
            private bool disposed;
            internal Subscription(Action<FriendState> callback) { this.callback = callback ?? throw new ArgumentNullException(nameof(callback)); }
            internal void Attach(FriendSession owner) { attached = owner.Observe(Deliver); }
            internal void Deliver(FriendState state) { if (disposed || ReferenceEquals(state, delivered)) return; delivered = state; try { callback(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            public void Dispose() { FriendThread.Post(() => { disposed = true; attached?.Dispose(); observers.Remove(this); }); }
        }
    }
    internal sealed class FriendHost : MonoBehaviour {
        private void OnApplicationPause(bool paused) { if (!paused) FriendSdk.Resume(); }
        private void OnApplicationFocus(bool focused) { if (focused) FriendSdk.Resume(); }
        private void OnDestroy() { FriendSdk.Destroyed(this); }
    }
}