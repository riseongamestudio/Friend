using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Bootstrap;

namespace RiseOn.Friends {
    internal enum FriendsStage { Prepare }
    internal sealed class FriendsBootStep : BootStep {

        public override string Name => "Friends";
        public override BootStepSettings CreateDefaults() { var value = new BootStepSettings(); value.Stages.Add(new(nameof(FriendsStage.Prepare), "Preparing friends")); return value; }
        public override void Declare(BootDeclaration declaration) { declaration.Requires(AuthSdk.Boot); declaration.Stages<FriendsStage>(); }
        public override Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            if (token.IsCancellationRequested) return Task.FromResult(BootResult.Canceled("Friends boot canceled"));
            try { context?.Begin(FriendsStage.Prepare); context?.Indeterminate(); FriendsSdk.Initialize(); if (AuthSdk.State.Platform is AuthPlatform.Unsupported) return Task.FromResult(BootResult.NotApplicable("Friends supports Android and iOS only", postcondition: true)); return Task.FromResult(BootResult.Succeeded("Friends adapter ready")); }
            catch (Exception error) { return Task.FromResult(BootResult.Failed(new BootFailure("RiseOn.Friends", "Configuration", "Boot", "Friends setup failed", error.Message, Array.Empty<BootAction>()))); }
        }
    }
}