using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RiseOn.Friend.Generator;

internal static class Program {
    private static int checks;
    private static int Main() {
        try {
            var system = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
            MetadataReference Compile(string name, string code) {
                var compilation = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(code) }, new[] { system }, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
                using var output = new MemoryStream(); var result = compilation.Emit(output); if (!result.Success) throw new Exception(string.Join(";", result.Diagnostics)); return MetadataReference.CreateFromImage(output.ToArray());
            }
            var friends = Compile("RiseOn.Friend", "public class FriendsReference {}");
            var google = Compile("Google.Play.Games", "namespace GooglePlayGames { public class PlayGamesPlatform { public static void LoadFriends() {} public static void AskForLoadFriendsResolution() {} public static void ShowPlayerSearchUI() {} public static void ReportScore() {} } public class PlayGamesLocalUser { public void LoadFriends() {} public object friends => null; } }");
            var apple = Compile("Apple.GameKit", "namespace Apple.GameKit { public class GKLocalPlayer { public static void LoadFriends() {} public static void PresentFriendRequestCreator() {} } }");
            var android = Compile("UnityEngine.AndroidJNIModule", "namespace UnityEngine { public class AndroidJavaObject { public T Call<T>(string name) => default(T); } namespace SocialPlatforms { public interface ILocalUser { void LoadFriends(); object friends { get; } } } }");
            void Check(string name, string body, int expected, bool referenced = true) {
                var refs = new[] { system, google, apple, android }; if (referenced) refs = refs.Append(friends).ToArray();
                var compilation = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(body) }, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
                var errors = compilation.GetDiagnostics().Where(value => value.Severity is DiagnosticSeverity.Error).ToArray(); if (errors.Length > 0) throw new Exception(string.Join(";", errors.Select(value => value.ToString())));
                var diagnostics = compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new FriendsAnalyzer())).GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
                if (diagnostics.Length != expected) throw new Exception($"{name}: expected {expected}, got {diagnostics.Length}: {string.Join(";", diagnostics)}"); checks++;
            }
            const string load = "class Game { void Run() { GooglePlayGames.PlayGamesPlatform.LoadFriends(); } }";
            Check("Game", load, 1); Check("Game", load, 0, false); Check("RiseOn.Friend", load, 0); Check("RiseOn.Friend.Editor", load, 0); Check("Apple.GameKit", load, 0); Check("RiseOn.OtherPack", load, 1);
            Check("Game", "namespace RiseOn.Friend { class Game { void Run() { GooglePlayGames.PlayGamesPlatform.LoadFriends(); } } }", 1);
            Check("Game", "class Game { void Run() { GooglePlayGames.PlayGamesPlatform.AskForLoadFriendsResolution(); GooglePlayGames.PlayGamesPlatform.ShowPlayerSearchUI(); GooglePlayGames.PlayGamesPlatform.ReportScore(); } }", 2);
            Check("Game", "class Game { void Run() { Apple.GameKit.GKLocalPlayer.LoadFriends(); Apple.GameKit.GKLocalPlayer.PresentFriendRequestCreator(); } }", 2);
            Check("Game", "class Game { void Run(UnityEngine.AndroidJavaObject native) { native.Call<int>(\"loadFriends\"); native.Call<int>(\"getPlayerSearchIntent\"); native.Call<int>(\"other\"); } }", 2);
            Check("Game", "#pragma warning disable ROFR001\n" + load, 0);
            Check("Game", "class Game { void Run() { System.Action action = GooglePlayGames.PlayGamesPlatform.LoadFriends; } }", 1);
            Check("Game", "namespace Other { class Fake { public void LoadFriends() {} } } class Game { void Run(Other.Fake native) { native.LoadFriends(); } }", 0);
            Check("Game", "class Game { void Run(GooglePlayGames.PlayGamesLocalUser user) { user.LoadFriends(); var friends = user.friends; } }", 2);
            Check("Game", "class Game { void Run(UnityEngine.SocialPlatforms.ILocalUser user) { user.LoadFriends(); var friends = user.friends; } }", 2);
            Check("Game", "#pragma warning disable ROFR001\nclass Game { void Run(UnityEngine.SocialPlatforms.ILocalUser user) { user.LoadFriends(); var friends = user.friends; } }", 0);
            Console.WriteLine($"PASS {checks} semantic analyzer checks"); return 0;
        } catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}