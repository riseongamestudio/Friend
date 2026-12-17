using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;
using UnityEngine;

namespace RiseOn.Friend {
    public static class FriendSdk {
        private static FriendsSession session;
        private static FriendsHost host;
        private static IDisposable auth;
        private static readonly List<Subscription> observers = new();
        private static FriendsState initial = new(FriendsAccess.Unknown, 0, 0, 0, FriendsInvalidation.None, null);
        private static readonly FriendsBootStep boot = new();
        internal static Func<IFriendsPlatform> editorPlatform;
        internal static Action editorStarted, editorStopped;
        internal static Func<DateTime> editorClock;
        public static BootStep Boot => boot;
        public static FriendsState State => session?.State ?? initial;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Shutdown(); initial = new(FriendsAccess.Unknown, 0, 0, 0, FriendsInvalidation.None, null); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        internal static void Capture() { FriendsThread.Capture(); }
        internal static void Initialize() {
            if (session != null) return;
            if (AuthSdk.State.Status is AuthStatus.NotStarted or AuthStatus.Connecting) throw new InvalidOperationException("Run AuthSdk.Boot before FriendSdk.Boot.");
            var adapter = Application.platform switch {
                RuntimePlatform.Android => new AndroidFriends(),
                RuntimePlatform.IPhonePlayer => CreateIOS(),
                RuntimePlatform.WindowsEditor or RuntimePlatform.OSXEditor or RuntimePlatform.LinuxEditor => editorPlatform?.Invoke() ?? throw new InvalidOperationException("Select a Friend Editor simulation profile."),
                _ => Unsupported()
            };
            var created = new FriendsSession(adapter, async generation => {
                var result = await AuthSdk.ValidateSessionAsync(generation);
                return result.Succeeded ? null : new FriendsError(result.Error.Code is AuthCode.StaleSession ? FriendsCode.StaleSession : FriendsCode.NotSignedIn, "ValidateSession", AuthSdk.State.Platform, result.Error.Message, result.Error.VendorDomain, result.Error.VendorCode);
            }, Application.isEditor ? editorClock : null);
            session = created;
            try {
                var owner = new GameObject("RiseOn Friend"); UnityEngine.Object.DontDestroyOnLoad(owner); host = owner.AddComponent<FriendsHost>();
                var subscription = AuthSdk.ObserveState(created.SetAuth);
                if (!ReferenceEquals(session, created)) { subscription.Dispose(); throw Retired(); }
                auth = subscription;
                foreach (var observer in observers.ToArray()) {
                    if (!ReferenceEquals(session, created)) throw Retired();
                    observer.Attach(created);
                }
                if (Application.isEditor) editorStarted?.Invoke();
                if (!ReferenceEquals(session, created)) throw Retired();
            } catch {
                if (ReferenceEquals(session, created)) Shutdown();
                throw;
            }

            static InvalidOperationException Retired() { return new("Friend session ended during startup."); }

            static IFriendsPlatform Unsupported() { UnityEngine.Debug.LogError("RiseOn Friend: this platform is unsupported; only Android and iOS have native friends."); return new UnsupportedPlatform(); }
            static IFriendsPlatform CreateIOS() {
                IFriendsPlatform value = null;
#if UNITY_IOS
                value = new IOSFriends();
#endif
                return value ?? throw new PlatformNotSupportedException("The iOS adapter is not compiled.");
            }
        }
        public static IDisposable ObserveState(Action<FriendsState> callback) {
            return FriendsThread.Call<IDisposable>(() => { var observer = new Subscription(callback); observers.Add(observer); if (session == null) observer.Deliver(initial); else observer.Attach(session); return observer; });
        }
        public static Task<FriendsResult<FriendPage>> LoadFriendsAsync(int count, FriendCursor next = null, bool forceReload = false, CancellationToken token = default) {
            return Run(() => session.Load(count, next, forceReload), token, "LoadFriends");
        }
        public static Task<FriendsResult<FriendsState>> RequestFriendsAccessAsync(CancellationToken token = default) { return Run(() => session.RequestAccess(), token, "RequestFriendsAccess"); }
        public static Task<FriendsResult<FriendPresentation>> ShowAddFriendAsync(AuthPlayer target = null, CancellationToken token = default) { return Run(() => session.Show(target), token, "ShowAddFriend"); }
        private static Task<FriendsResult<T>> Run<T>(Func<Task<FriendsResult<T>>> action, CancellationToken token, string operation) {
            return FriendsThread.Run(() => token.IsCancellationRequested ? Task.FromResult(new FriendsResult<T>(new FriendsError(FriendsCode.Canceled, operation, AuthSdk.State.Platform))) : session == null
                ? Task.FromResult(new FriendsResult<T>(new FriendsError(FriendsCode.NotStarted, operation, AuthSdk.State.Platform, "Run FriendSdk.Boot first.")))
                : FriendsThread.Wait(action(), token, AuthSdk.State.Platform, operation));
        }
        internal static void PhotoError(long generation, FriendsError error) { session?.PhotoError(generation, error); }
        internal static void Resume() { if (session != null) _ = session.Resume(); }
        internal static void Shutdown() {
            var stopped = session; session = null;
            var subscription = auth; auth = null;
            var owner = host; host = null;
            var retiredObservers = observers.ToArray(); observers.Clear();
            if (Application.isEditor) editorStopped?.Invoke();
            subscription?.Dispose(); stopped?.Dispose();
            foreach (var observer in retiredObservers) observer.Dispose();
            if (owner != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(owner.gameObject); else UnityEngine.Object.DestroyImmediate(owner.gameObject); }
        }
        internal static void Destroyed(FriendsHost owner) { if (host == owner) Shutdown(); }
        private sealed class Subscription : IDisposable {
            private readonly Action<FriendsState> callback;
            private IDisposable attached;
            private FriendsState delivered;
            private bool disposed;
            internal Subscription(Action<FriendsState> callback) { this.callback = callback ?? throw new ArgumentNullException(nameof(callback)); }
            internal void Attach(FriendsSession owner) {
                if (disposed) return;
                attached?.Dispose();
                var next = owner.Observe(Deliver);
                if (disposed || !ReferenceEquals(session, owner)) next.Dispose(); else attached = next;
            }
            internal void Deliver(FriendsState state) { if (disposed || ReferenceEquals(state, delivered)) return; delivered = state; try { callback(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }
            public void Dispose() { FriendsThread.Post(() => { disposed = true; attached?.Dispose(); observers.Remove(this); }); }
        }
    }
    internal sealed class FriendsHost : MonoBehaviour {
        private void OnApplicationPause(bool paused) { if (!paused) FriendSdk.Resume(); }
        private void OnApplicationFocus(bool focused) { if (focused) FriendSdk.Resume(); }
        private void OnDestroy() { FriendSdk.Destroyed(this); }
    }
}