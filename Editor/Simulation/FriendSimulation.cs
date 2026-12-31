using System;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEditor;
using UnityEngine;
using RiseOn.Platform.Platforms.Editor;
using System.Threading;

namespace RiseOn.Friend.Editor {
    [InitializeOnLoad] internal static class FriendSimulation {
        internal static SimulationPlatform Current { get; private set; }
        static FriendSimulation() {
            Install(); EditorApplication.playModeStateChanged += Changed; AssemblyReloadEvents.beforeAssemblyReload += Stop; EditorApplication.quitting += Stop;
            Undo.undoRedoPerformed += SaveUndo;
        }
        internal static void Install() {
            FriendSdk.editorPlatform = () => Current = new SimulationPlatform(AuthSdk.State.Platform);
            FriendSdk.editorClock = () => DateTime.UtcNow.AddDays(FriendSimulationSettings.instance.scenario is FriendScenario.Expired ? 30 : 0);
        }
        internal static void Reset() { Stop(); Install(); FriendSdk.Initialize(); }
        private static void SaveUndo() { if (EditorUtility.IsDirty(FriendSimulationSettings.instance)) FriendSimulationSettings.instance.Store(); }
        private static void Changed(PlayModeStateChange state) { if (state is PlayModeStateChange.ExitingPlayMode) Stop(); if (state is PlayModeStateChange.EnteredPlayMode) Install(); }
        private static void Stop() { FriendSdk.Shutdown(); Current = null; }
    }
    internal sealed class SimulationPlatform : IFriendPlatform {
        private readonly AuthPlatform platform;
        private int offset, pendingCount;
        private bool pendingFirst;
        private readonly CancellationTokenSource lifetime = new();
        private FriendScreenStandIn screen;
        private bool disposed;
        private UniTaskCompletionSource<Result<NativePage, FriendCode>> pending;
        public AuthPlatform Platform => platform;
        internal SimulationPlatform(AuthPlatform platform) { this.platform = platform; }
        private FriendScenario Scenario => FriendSimulationSettings.instance.scenario;
        public UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) {
            var access = Scenario switch { FriendScenario.ConsentRequired => FriendAccess.ConsentRequired, FriendScenario.Denied or FriendScenario.Revoked => FriendAccess.Denied, FriendScenario.Restricted => FriendAccess.Restricted, FriendScenario.OldOS => FriendAccess.Unsupported, _ => FriendAccess.Granted };
            if (Scenario is FriendScenario.RefreshError && resume) return UniTask.FromResult(FriendFailure.Of<FriendAccess>(FriendCode.Unavailable, "CheckAccess", "Simulation: offline.", "Simulation.Network", "Offline"));
            return UniTask.FromResult(Result<FriendAccess, FriendCode>.Success(access, FriendCode.Success));
        }
        public async UniTask<Result<FriendAccess, FriendCode>> RequestAccess() {
            if (Scenario is not FriendScenario.ConsentRequired) return await CheckAccess();
            var reason = FriendSettings.Load()?.appliedReason;
            if (!Application.isBatchMode && platform is AuthPlatform.IOS && string.IsNullOrWhiteSpace(reason)) throw new InvalidOperationException("Choose " + FriendActions.ApplyReason + " before requesting friends access.");
            bool allowed;
            try {
                allowed = Application.isBatchMode || await PermissionStandIn.AskAsync(new PermissionQuestion {
                    Screen = PermissionQuestion.Form.Friends,
                    PlayerName = AuthSdk.State.Self.DisplayName,
                    IOSTitle = "Allow \u201c" + Application.productName + "\u201d to connect you with your Game Center friends?",
                    IOSMessage = reason,
                    AndroidTitle = Application.productName + " wants access to your gaming community list",
                    AndroidIcon = StandInIcon.Mark.GooglePlay
                }, lifetime.Token) is true;
            } catch (OperationCanceledException) when (lifetime.IsCancellationRequested) {
                return FriendFailure.Of<FriendAccess>(FriendCode.StaleSession, "RequestFriendsAccess");
            }
            Undo.RecordObject(FriendSimulationSettings.instance, "Answer friends access request");
            FriendSimulationSettings.instance.scenario = allowed ? FriendScenario.Paged : FriendScenario.Denied;
            FriendSimulationSettings.instance.Store();
            return await CheckAccess();
        }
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
        public async UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) {
            var error = Scenario switch { FriendScenario.OldOS => FriendCode.Unsupported, FriendScenario.MessagesError => FriendCode.Unavailable, _ => FriendCode.Success };
            if (error is not FriendCode.Success) return FriendFailure.Of<FriendPresentation>(error, "ShowAddFriend", vendorDomain: "Simulation.NativeUI");
            if (!Application.isBatchMode) {
                if (screen != null) return FriendFailure.Of<FriendPresentation>(FriendCode.Busy, "ShowAddFriend");
                screen = new FriendScreenStandIn(target);
                var closed = Present(this, screen);
                if (platform is AuthPlatform.IOS) closed.Forget();
                else await closed;
            }
            return Result<FriendPresentation, FriendCode>.Success(platform is AuthPlatform.IOS ? FriendPresentation.Presented : FriendPresentation.Closed, FriendCode.Success);

            static async UniTask Present(SimulationPlatform context, FriendScreenStandIn opened) {
                await opened.ShowAsync();
                if (context.screen == opened) context.screen = null;
            }
        }
        public void Invalidate() { offset = 0; }
        public void Dispose() { if (disposed) return; disposed = true; lifetime.Cancel(); lifetime.Dispose(); screen?.Dismiss(); pending?.TrySetResult(FriendFailure.Of<NativePage>(FriendCode.StaleSession, "LoadFriends")); pending = null; }
    }
}