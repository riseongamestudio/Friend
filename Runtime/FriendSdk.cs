using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Friend {
    public static class FriendSdk {
        private static FriendSession session;
        private static FriendHost host;
        private static Action<AuthState> auth;
        private static FriendState initial = new(FriendAccess.Unknown, 0, 0, 0, FriendInvalidation.None, FriendCode.Success, null);
        private static readonly FriendBootStep boot = new();
        internal static Func<IFriendPlatform> editorPlatform;
        internal static Action editorStarted, editorStopped;
        internal static Func<DateTime> editorClock;
        public static BootStep Boot => boot;
        public static bool IsReady => session != null;
        public static FriendState State => session?.State ?? initial;
        /// <summary>Raised on the main thread when <see cref="State"/> changes. Nothing is replayed, so read State after subscribing.</summary>
        public static event Action<FriendState> StateChanged;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Shutdown(); StateChanged = null; initial = new(FriendAccess.Unknown, 0, 0, 0, FriendInvalidation.None, FriendCode.Success, null); }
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
                if (result.IsSuccess) return null;
                var code = result.Code is AuthCode.StaleSession ? FriendCode.StaleSession : FriendCode.NotSignedIn;
                return Result<FriendCode>.Failure(code, FriendFailure.Error(code, "ValidateSession", result.Error.Message, result.Error.VendorDomain, result.Error.VendorCode));
            }, Application.isEditor ? editorClock : null);
            var created = session;
            auth = state => { if (ReferenceEquals(session, created)) created.SetAuth(state); };
            AuthSdk.StateChanged += auth; auth(AuthSdk.State);
            var owner = new GameObject("RiseOn Friend"); UnityEngine.Object.DontDestroyOnLoad(owner); host = owner.AddComponent<FriendHost>();
            if (Application.isEditor) editorStarted?.Invoke();
            // Observing delivers the current state, so subscribers that came before Boot get it now.
            if (ReferenceEquals(session, created)) created.Observe(state => Raise(created, state));

            static IFriendPlatform Unsupported() { UnityEngine.Debug.LogError("RiseOn Friend: this platform is unsupported; only Android and iOS have native friends."); return new UnsupportedPlatform(); }
            static IFriendPlatform CreateIOS() {
                IFriendPlatform value = null;
#if UNITY_IOS
                value = new IOSFriends();
#endif
                return value ?? throw new PlatformNotSupportedException("The iOS adapter is not compiled.");
            }
        }
        public static UniTask<Result<FriendPage, FriendCode>> LoadFriendsAsync(int count, FriendCursor next = null, bool forceReload = false, CancellationToken token = default) {
            return Run(() => session.Load(count, next, forceReload).AsTask(), token, "LoadFriends");
        }
        public static UniTask<Result<FriendState, FriendCode>> RequestFriendsAccessAsync(CancellationToken token = default) { return Run(() => OverGame(() => session.RequestAccess().AsTask()), token, "RequestFriendsAccess"); }
        public static UniTask<Result<FriendPresentation, FriendCode>> ShowAddFriendAsync(AuthPlayer target = null, CancellationToken token = default) { return Run(() => OverGame(() => session.Show(target).AsTask()), token, "ShowAddFriend"); }
        // The mark stays until the screen closed, also when the caller stops waiting.
        private static async Task<T> OverGame<T>(Func<Task<T>> open) { using var leave = PlannedLeave.Begin(); return await open(); }
        private static async UniTask<Result<T, FriendCode>> Run<T>(Func<Task<Result<T, FriendCode>>> action, CancellationToken token, string operation) {
            await UniTask.SwitchToMainThread(token);
            if (session == null) {
                BootResult outcome;
                try { outcome = await boot.WhenReady(token); }
                catch (InvalidOperationException error) { return FriendFailure.Of<T>(FriendCode.NotStarted, operation, error.Message, exception: error); }
                if (session == null) {
                    var code = outcome.Outcome switch { BootOutcome.NotApplicable => FriendCode.Unsupported, BootOutcome.Failed => FriendCode.Configuration, _ => FriendCode.NotStarted };
                    var reason = outcome.Failure?.Message ?? outcome.Reason ?? outcome.Outcome.ToString();
                    return FriendFailure.Of<T>(code, operation, "Friend did not start (" + reason + "). Check the Friend step in the boot profile and BootstrapSdk.Report.");
                }
            }
            return await FriendThread.Wait(action(), token);
        }
        private static void Raise(FriendSession source, FriendState state) {
            // Version 0 is the blank state a new session starts with, not a change.
            if (state.Version == 0 || StateChanged is not { } handlers) return;
            foreach (Action<FriendState> handler in handlers.GetInvocationList()) {
                if (!ReferenceEquals(session, source)) return;
                try { handler(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
        }
        internal static void PhotoError(long generation, FriendCode code, ResultError error) { session?.PhotoError(generation, code, error); }
        internal static void Resume() { if (session != null) session.Resume().Forget(); }
        internal static void Shutdown() {
            if (Application.isEditor) editorStopped?.Invoke();
            if (auth != null) AuthSdk.StateChanged -= auth;
            auth = null; session?.Dispose(); session = null;
            var owner = host; host = null;
            if (owner != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(owner.gameObject); else UnityEngine.Object.DestroyImmediate(owner.gameObject); }
        }
        internal static void Destroyed(FriendHost owner) { if (host == owner) Shutdown(); }
    }
    internal sealed class FriendHost : MonoBehaviour {
        private void OnApplicationPause(bool paused) { if (!paused) FriendSdk.Resume(); }
        private void OnApplicationFocus(bool focused) { if (focused) FriendSdk.Resume(); }
        private void OnDestroy() { FriendSdk.Destroyed(this); }
    }
}