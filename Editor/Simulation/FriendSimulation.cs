using System;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEditor;

namespace RiseOn.Friend.Editor {
    [InitializeOnLoad] internal static class FriendSimulation {
        internal static SimulationPlatform Current { get; private set; }
        static FriendSimulation() {
            Install(); EditorApplication.playModeStateChanged += Changed; AssemblyReloadEvents.beforeAssemblyReload += Stop; EditorApplication.quitting += Stop;
            Undo.undoRedoPerformed += SaveUndo;
        }
        internal static void Install() {
            FriendSdk.editorPlatform = () => Current = new SimulationPlatform(FriendSimulationSettings.instance.platform);
            FriendSdk.editorClock = () => DateTime.UtcNow.AddDays(FriendSimulationSettings.instance.scenario is FriendScenario.Expired ? 30 : 0);
            FriendSdk.editorStarted = FriendSimulationOverlay.Show; FriendSdk.editorStopped = FriendSimulationOverlay.Stop;
        }
        private static void SaveUndo() { if (EditorUtility.IsDirty(FriendSimulationSettings.instance)) FriendSimulationSettings.instance.Store(); }
        private static void Changed(PlayModeStateChange state) { if (state is PlayModeStateChange.ExitingPlayMode) Stop(); if (state is PlayModeStateChange.EnteredPlayMode) Install(); }
        private static void Stop() { FriendSdk.Shutdown(); FriendSimulationOverlay.Stop(); Current = null; }
    }
    internal sealed class SimulationPlatform : IFriendPlatform {
        private readonly AuthPlatform platform;
        private int offset, pendingCount;
        private bool pendingFirst;
        private bool granted;
        private UniTaskCompletionSource<Result<NativePage, FriendCode>> pending;
        public AuthPlatform Platform => platform;
        internal SimulationPlatform(AuthPlatform platform) { this.platform = platform; }
        private FriendScenario Scenario => FriendSimulationSettings.instance.scenario;
        public UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) {
            var access = Scenario switch { FriendScenario.ConsentRequired when !granted => FriendAccess.ConsentRequired, FriendScenario.Denied or FriendScenario.Revoked => FriendAccess.Denied, FriendScenario.Restricted => FriendAccess.Restricted, FriendScenario.OldOS => FriendAccess.Unsupported, _ => FriendAccess.Granted };
            if (Scenario is FriendScenario.RefreshError && resume) return UniTask.FromResult(FriendFailure.Of<FriendAccess>(FriendCode.Unavailable, "CheckAccess", "Simulation: offline.", "Simulation.Network", "Offline"));
            return UniTask.FromResult(Result<FriendAccess, FriendCode>.Success(access, FriendCode.Success));
        }
        public async UniTask<Result<FriendAccess, FriendCode>> RequestAccess() { if (Scenario is FriendScenario.ConsentRequired) granted = true; return await CheckAccess(); }
        public UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) {
            if (Scenario is FriendScenario.Pending) { pendingCount = count; pendingFirst = first; pending = new(); return pending.Task; }
            if (Scenario is FriendScenario.RefreshError or FriendScenario.Expired) return UniTask.FromResult(FriendFailure.Of<NativePage>(FriendCode.Unavailable, "LoadFriends", "Simulation: offline.", "Simulation.Network", "Offline"));
            return UniTask.FromResult(Page(count, first));
        }
        private Result<NativePage, FriendCode> Page(int count, bool first) {
            if (first) offset = 0;
            var total = Scenario is FriendScenario.Empty ? 0 : 5;
            var take = Math.Min(count, total - offset); var rows = new FriendRecord[take];
            for (var i = 0; i < take; i++) { var index = offset++; var photoFailed = Scenario is FriendScenario.PhotoError; rows[i] = new FriendRecord { id = "simulation-friend-" + index, name = Scenario is FriendScenario.HiddenName ? null : "Simulated friend " + (index + 1), photo = () => UniTask.FromResult(photoFailed ? Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, new("LoadPhoto", "Simulated photo failure", "Simulation.Photo")) : Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)) }; }
            return Result<NativePage, FriendCode>.Success(new NativePage { players = rows, more = offset < total, fresh = true }, FriendCode.Success);
        }
        internal void Complete() { var completion = pending; pending = null; completion?.TrySetResult(Page(pendingCount, pendingFirst)); }
        public UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) {
            var error = Scenario switch { FriendScenario.OldOS => FriendCode.Unsupported, FriendScenario.MessagesError => FriendCode.Unavailable, _ => FriendCode.Success };
            return UniTask.FromResult(error is FriendCode.Success ? Result<FriendPresentation, FriendCode>.Success(platform is AuthPlatform.IOS ? FriendPresentation.Presented : FriendPresentation.Closed, FriendCode.Success) : FriendFailure.Of<FriendPresentation>(error, "ShowAddFriend", vendorDomain: "Simulation.NativeUI"));
        }
        public void Invalidate() { offset = 0; }
        public void Dispose() { pending?.TrySetResult(FriendFailure.Of<NativePage>(FriendCode.StaleSession, "LoadFriends")); pending = null; }
    }
}