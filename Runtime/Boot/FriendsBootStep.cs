using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;

namespace RiseOn.Friend {
    internal enum FriendsStage { Prepare }
    internal sealed class FriendsBootStep : BootStep {

        public override string Name => "Friend";
        public override BootStepSettings CreateDefaults() { var value = new BootStepSettings(); value.Stages.Add(new(nameof(FriendsStage.Prepare), "Preparing friends")); return value; }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(AuthSdk.Boot); declaration.Stages<FriendsStage>(); }
        public override Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            if (token.IsCancellationRequested) return Task.FromResult(BootResult.Canceled("Friend boot canceled"));
            try { context?.Begin(FriendsStage.Prepare); context?.Indeterminate(); FriendSdk.Initialize(); if (AuthSdk.State.Platform is AuthPlatform.Unsupported) return Task.FromResult(BootResult.NotApplicable("Friend supports Android and iOS only", postcondition: true)); return Task.FromResult(BootResult.Succeeded("Friend adapter ready")); }
            catch (Exception error) { return Task.FromResult(BootResult.Failed(new BootFailure("RiseOn.Friend", "Configuration", "Boot", "Friend setup failed", error.Message, Array.Empty<BootAction>()))); }
        }
    }
}