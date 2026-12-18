﻿﻿using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using RiseOn.Auth.Generator;

internal static class Program {
    private static int checks;
    private static MetadataReference system;
    private const string Google = @"namespace GooglePlayGames {
 public class PlayGamesPlatform { public static PlayGamesPlatform Instance => null; public static void Activate() {} public void Authenticate() {} public void ManuallyAuthenticate() {} public bool IsAuthenticated() => false; public string GetUserId() => null; public void ReportScore() {} }
 public class PlayGamesUserProfile { public string id => null; public string AvatarURL => null; }
 namespace BasicApi { public interface IPlayGamesClient { void Authenticate(); bool IsAuthenticated(); } }
 namespace Android { public class AndroidClient { public void Authenticate() {} } }
}";
    private const string Apple = @"namespace Apple.GameKit {
 public class GKPlayer { public string GamePlayerId => null; public string DisplayName => null; public void LoadPhoto() {} }
 public class GKLocalPlayer : GKPlayer { public static GKLocalPlayer Local => null; public bool IsAuthenticated => false; public static void Authenticate() {} public static event System.Action AuthenticateUpdate; }
 public class GKLeaderboard { public void LoadEntries() {} }
}";
    private const string Unity = @"namespace UnityEngine {
 public static class Social { public static SocialPlatforms.ILocalUser localUser => null; public static object Active {get;set;} }
 namespace SocialPlatforms { public interface ILocalUser { void Authenticate(); bool authenticated {get;} } }
}";

    private static MetadataReference google;
    private static MetadataReference apple;
    private static MetadataReference unity;
    private static MetadataReference auth;
    private static void Main() {
        try { Run(); } catch (Exception error) { Console.Error.WriteLine(error); Environment.ExitCode = 1; }

        static void Run() {
            system = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
            google = Reference("Google.Play.Games", Google); apple = Reference("Apple.GameKit", Apple); unity = Reference("UnityEngine.GameCenterModule", Unity);
            auth = Reference("RiseOn.Auth", "public static class AuthMarker {}");
            Check("GooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 1);
            Check("GooglePlayGames.BasicApi.IPlayGamesClient client = null; client.Authenticate();", 1);
            Check("new GooglePlayGames.Android.AndroidClient().Authenticate();", 1);
            Check("G.Instance.ManuallyAuthenticate();", 1, prefix: "using G = GooglePlayGames.PlayGamesPlatform;");
            Check("System.Action action = GooglePlayGames.PlayGamesPlatform.Instance.Authenticate;", 1);
            Check("GooglePlayGames.PlayGamesPlatform.Instance?.Authenticate();", 1);
            Check("GooglePlayGames.PlayGamesPlatform.Activate();", 1);
            Check("var id = GooglePlayGames.PlayGamesPlatform.Instance.GetUserId();", 1, message: "AuthPlayer.Id");
            Check("Apple.GameKit.GKLocalPlayer.Authenticate();", 1);
            Check("var player = new Apple.GameKit.GKPlayer(); var id = player.GamePlayerId;", 1, message: "AuthPlayer.Id");
            Check("var player = new GooglePlayGames.PlayGamesUserProfile(); var url = player.AvatarURL;", 1, message: "AuthPlayer.LoadPhotoAsync");
            Check("Apple.GameKit.GKLocalPlayer.AuthenticateUpdate += () => {};", 1);
            Check("var p = new Apple.GameKit.GKPlayer(); p.LoadPhoto();", 1, message: "AuthPlayer.LoadPhotoAsync");
            Check("var u = UnityEngine.Social.localUser; u.Authenticate();", 2);
            Check("UnityEngine.Social.Active = null;", 1);
            Check("GooglePlayGames.PlayGamesPlatform.Instance.ReportScore(); new Apple.GameKit.GKLeaderboard().LoadEntries();", 0);
            Check("GooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 1, assembly: "RiseOn.Auth.Game");
            Check("GooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 1, prefix: "namespace RiseOn.Auth {} ");
            Check("GooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 0, assembly: "RiseOn.Auth");
            Check("GooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 0, assembly: "RiseOn.Auth.Android");
            Check("GooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 0, includeAuth: false);
            Check("\n#pragma warning disable ROAU001\nGooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 0);
            Check("var fake = new Fake.PlayGamesPlatform(); fake.Authenticate();", 0, prefix: "namespace Fake { class PlayGamesPlatform { public void Authenticate() {} } }");
            Check("\n#pragma warning disable ROAU001\nvar id = GooglePlayGames.PlayGamesPlatform.Instance.GetUserId();", 1, message: "AuthPlayer.Id");
            Check("\n#pragma warning disable ROAU002\nGooglePlayGames.PlayGamesPlatform.Instance.Authenticate();", 1);
            Check("\n#pragma warning disable ROAU002\nvar id = GooglePlayGames.PlayGamesPlatform.Instance.GetUserId();", 0);
            var descriptors = new AuthAnalyzer().SupportedDiagnostics;
            if (descriptors.Select(item => item.Id).Distinct().Count() != descriptors.Length) throw new Exception("Diagnostic IDs must be unique.");
            Console.WriteLine("Auth analyzer checks passed: " + checks);

            static MetadataReference Reference(string name, string code) {
                var compilation = CSharpCompilation.Create(name, new[] { CSharpSyntaxTree.ParseText(code) }, new[] { system }, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
                using var stream = new MemoryStream();
                var result = compilation.Emit(stream);
                if (!result.Success) throw new Exception(string.Join("\n", result.Diagnostics));
                return MetadataReference.CreateFromImage(stream.ToArray());
            }
        }
    }

    private static void Check(string body, int expected, string assembly = "Consumer", string prefix = "", bool includeAuth = true, string message = null) {
        var references = includeAuth ? new[] { system, google, apple, unity, auth } : new[] { system, google, apple, unity };
        var tree = CSharpSyntaxTree.ParseText(prefix + "\nclass Game { void Run() { " + body + " } }");
        var compilation = CSharpCompilation.Create(assembly, new[] { tree }, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var errors = compilation.GetDiagnostics().Where(item => item.Severity is DiagnosticSeverity.Error).ToArray();
        if (errors.Length > 0) throw new Exception(string.Join("\n", errors.Select(item => item.ToString())));
        var diagnostics = compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new AuthAnalyzer())).GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
        if (diagnostics.Length != expected || diagnostics.Any(item => item.Id != (message == null ? "ROAU001" : "ROAU002")) || (message != null && !diagnostics.All(item => item.GetMessage().Contains(message))))
            throw new Exception(body + ": expected " + expected + ", actual " + string.Join("\n", diagnostics));
        ++checks;
    }
}