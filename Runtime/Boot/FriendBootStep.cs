using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;

namespace RiseOn.Friend {
    internal enum FriendStage { Prepare }
    internal sealed class FriendBootStep : BootStep {

        public override string Name => "Friend";
        public override BootStepSettings CreateDefaults() { var value = new BootStepSettings { Options = new BootFailureOptions { Title = "Can't load your friends", Message = "Check your internet connection and try again, or play without them.", ContinueFromAttempt = 1 } }; value.Stages.Add(new(nameof(FriendStage.Prepare), "Preparing friends")); return value; }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(AuthSdk.Boot); declaration.Stages<FriendStage>(); }
        public override UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            if (token.IsCancellationRequested) return UniTask.FromResult(BootResult.Canceled("Friend boot canceled"));
            try { context?.Begin(FriendStage.Prepare); context?.Indeterminate(); FriendSdk.Initialize(); if (AuthSdk.State.Platform is AuthPlatform.Unsupported) return UniTask.FromResult(BootResult.NotApplicable("Friend supports Android and iOS only", postcondition: true)); return UniTask.FromResult(BootResult.Succeeded("Friend adapter ready")); }
            catch (Exception error) { return UniTask.FromResult(BootResult.Failed(new BootFailure("RiseOn.Friend", "Configuration", "Boot", "Friend setup failed", error.Message, false))); }
        }
    }
}