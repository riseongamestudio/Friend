using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace RiseOn.Friend.Generator {
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class FriendsAnalyzer : DiagnosticAnalyzer {
        private static readonly DiagnosticDescriptor rule = new("ROFR001", "Use RiseOn Friend", "Use {0} instead of {1}", "RiseOn.Friend", DiagnosticSeverity.Warning, true);
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(rule);
        public override void Initialize(AnalysisContext context) {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None); context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start => {
                if (start.Compilation.AssemblyName is "RiseOn.Friend" or "RiseOn.Friend.Editor" or "RiseOn.Friend.Debug" or "RiseOn.Friend.Android" or "RiseOn.Friend.GameKit" or "Google.Play.Games" or "Apple.GameKit") return;
                if (!start.Compilation.ReferencedAssemblyNames.Any(value => value.Name is "RiseOn.Friend")) return;
                start.RegisterOperationAction(Check, OperationKind.Invocation, OperationKind.MethodReference, OperationKind.PropertyReference);
            });
        }
        private static void Check(OperationAnalysisContext context) {
            ISymbol member = context.Operation switch { IInvocationOperation call => call.TargetMethod, IMethodReferenceOperation method => method.Method, IPropertyReferenceOperation property => property.Property, _ => null };
            if (member == null) return;
            var assembly = member.ContainingAssembly?.Name; var type = member.ContainingType?.ToDisplayString(); var name = member.Name;
            string replacement = null;
            if (assembly is "Google.Play.Games" && type is "GooglePlayGames.PlayGamesPlatform" or "GooglePlayGames.BasicApi.IPlayGamesClient" or "GooglePlayGames.Android.AndroidClient" or "GooglePlayGames.PlayGamesLocalUser") {
                replacement = name switch {
                    "LoadFriends" or "LoadMoreFriends" or "GetFriends" or "GetFriendsListVisibility" or "friends" => "FriendSdk.LoadFriendsAsync",
                    "AskForLoadFriendsResolution" => "FriendSdk.RequestFriendsAccessAsync",
                    "ShowCompareProfileWithAlternativeNameHintsUI" or "ShowPlayerSearchUI" => "FriendSdk.ShowAddFriendAsync",
                    _ => null
                };
            }
            if (assembly != null && assembly.StartsWith("UnityEngine.", System.StringComparison.Ordinal) && type is "UnityEngine.SocialPlatforms.ILocalUser" or "UnityEngine.SocialPlatforms.LocalUser" && name is "LoadFriends" or "friends") replacement = "FriendSdk.LoadFriendsAsync";
            if (assembly is "Apple.GameKit" && type is "Apple.GameKit.GKLocalPlayer") {
                replacement = name switch { "LoadFriends" => "FriendSdk.LoadFriendsAsync", "LoadFriendsAuthorizationStatus" => "FriendSdk.State / FriendSdk.RequestFriendsAccessAsync", "PresentFriendRequestCreator" => "FriendSdk.ShowAddFriendAsync", _ => null };
            }
            if (assembly is "UnityEngine.AndroidJNIModule" && type is "UnityEngine.AndroidJavaObject" && context.Operation is IInvocationOperation invocation && name is "Call" or "CallStatic" && invocation.Arguments.Length > 0 && invocation.Arguments[0].Value.ConstantValue.Value is string native) {
                replacement = native switch { "loadFriends" or "loadMoreFriends" => "FriendSdk.LoadFriendsAsync", "getCompareProfileIntent" or "getPlayerSearchIntent" => "FriendSdk.ShowAddFriendAsync", _ => null };
            }
            if (replacement != null) context.ReportDiagnostic(Diagnostic.Create(rule, context.Operation.Syntax.GetLocation(), replacement, member.ToDisplayString()));
        }
    }
}