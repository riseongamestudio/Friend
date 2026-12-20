using System;
using System.Threading.Tasks;
using RiseOn.Auth;
using UnityEditor;

namespace RiseOn.Friend.Editor {
    [InitializeOnLoad] internal static class FriendsSimulation {
        internal static SimulationPlatform Current { get; private set; }
        static FriendsSimulation() {
            Install(); EditorApplication.playModeStateChanged += Changed; AssemblyReloadEvents.beforeAssemblyReload += Stop; EditorApplication.quitting += Stop;
            Undo.undoRedoPerformed += SaveUndo;
        }
        internal static void Install() {
            FriendSdk.editorPlatform = () => Current = new SimulationPlatform(FriendsSimulationSettings.instance.platform);
            FriendSdk.editorClock = () => DateTime.UtcNow.AddDays(FriendsSimulationSettings.instance.scenario is FriendsScenario.Expired ? 30 : 0);
            FriendSdk.editorStarted = FriendsSimulationOverlay.Show; FriendSdk.editorStopped = FriendsSimulationOverlay.Stop;
        }
        private static void SaveUndo() { if (EditorUtility.IsDirty(FriendsSimulationSettings.instance)) FriendsSimulationSettings.instance.Store(); }
        private static void Changed(PlayModeStateChange state) { if (state is PlayModeStateChange.ExitingPlayMode) Stop(); if (state is PlayModeStateChange.EnteredPlayMode) Install(); }
        private static void Stop() { FriendSdk.Shutdown(); FriendsSimulationOverlay.Stop(); Current = null; }
    }
    internal sealed class SimulationPlatform : IFriendsPlatform {
        private readonly AuthPlatform platform;
        private int offset, pendingCount;
        private bool pendingFirst;
        private bool granted;
        private TaskCompletionSource<FriendsResult<NativePage>> pending;
        public AuthPlatform Platform => platform;
        internal SimulationPlatform(AuthPlatform platform) { this.platform = platform; }
        private FriendsScenario Scenario => FriendsSimulationSettings.instance.scenario;
        public Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false) {
            var access = Scenario switch { FriendsScenario.ConsentRequired when !granted => FriendsAccess.ConsentRequired, FriendsScenario.Denied or FriendsScenario.Revoked => FriendsAccess.Denied, FriendsScenario.Restricted => FriendsAccess.Restricted, FriendsScenario.OldOS => FriendsAccess.Unsupported, _ => FriendsAccess.Granted };
            if (Scenario is FriendsScenario.RefreshError && resume) return Task.FromResult(new FriendsResult<FriendsAccess>(new FriendsError(FriendsCode.Unavailable, "CheckAccess", platform, vendorDomain: "Simulation.Network", vendorCode: "Offline")));
            return Task.FromResult(new FriendsResult<FriendsAccess>(access));
        }
        public async Task<FriendsResult<FriendsAccess>> RequestAccess() { if (Scenario is FriendsScenario.ConsentRequired) granted = true; return await CheckAccess(); }
        public Task<FriendsResult<NativePage>> Load(int count, bool first, bool force) {
            if (Scenario is FriendsScenario.Pending) { pendingCount = count; pendingFirst = first; pending = new(); return pending.Task; }
            if (Scenario is FriendsScenario.RefreshError or FriendsScenario.Expired) return Task.FromResult(new FriendsResult<NativePage>(new FriendsError(FriendsCode.Unavailable, "LoadFriends", platform, vendorDomain: "Simulation.Network", vendorCode: "Offline")));
            return Task.FromResult(Page(count, first));
        }
        private FriendsResult<NativePage> Page(int count, bool first) {
            if (first) offset = 0;
            var total = Scenario is FriendsScenario.Empty ? 0 : 5;
            var take = Math.Min(count, total - offset); var rows = new FriendRecord[take];
            for (var i = 0; i < take; i++) { var index = offset++; var photoFailed = Scenario is FriendsScenario.PhotoError; rows[i] = new FriendRecord { id = "simulation-friend-" + index, name = Scenario is FriendsScenario.HiddenName ? null : "Simulated friend " + (index + 1), photo = () => Task.FromResult(photoFailed ? RiseOn.Auth.AuthResult<AuthPhoto>.Failure(new(AuthCode.PhotoFailed, "LoadPhoto", platform, "Simulated photo failure", "Simulation.Photo")) : RiseOn.Auth.AuthResult<AuthPhoto>.Success(null)) }; }
            return new(new NativePage { players = rows, more = offset < total, fresh = true });
        }
        internal void Complete() { var completion = pending; pending = null; completion?.TrySetResult(Page(pendingCount, pendingFirst)); }
        public Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) {
            var error = Scenario switch { FriendsScenario.OldOS => FriendsCode.Unsupported, FriendsScenario.MessagesError => FriendsCode.Unavailable, _ => FriendsCode.Success };
            return Task.FromResult(error is FriendsCode.Success ? new FriendsResult<FriendPresentation>(platform is AuthPlatform.IOS ? FriendPresentation.Presented : FriendPresentation.Closed) : new FriendsResult<FriendPresentation>(new FriendsError(error, "ShowAddFriend", platform, vendorDomain: "Simulation.NativeUI")));
        }
        public void Invalidate() { offset = 0; }
        public void Dispose() { pending?.TrySetResult(new FriendsResult<NativePage>(new FriendsError(FriendsCode.StaleSession, "LoadFriends", platform))); pending = null; }
    }
}