﻿﻿using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace RiseOn.Auth.Generator {
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class AuthAnalyzer : DiagnosticAnalyzer {
        private static readonly DiagnosticDescriptor session = new("ROAU001", "Use RiseOn Auth for authentication", "Use AuthSdk.State, AuthSdk.ObserveState, or AuthSdk.ConnectAsync instead of {0}", "RiseOn.Auth", DiagnosticSeverity.Warning, true);
        private static readonly DiagnosticDescriptor player = new("ROAU002", "Use managed Auth players", "Use {0} instead of {1}", "RiseOn.Auth", DiagnosticSeverity.Warning, true);
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(session, player);
        public override void Initialize(AnalysisContext context) {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(start => {
                var name = start.Compilation.AssemblyName;
                if (name is "RiseOn.Auth" or "RiseOn.Auth.Editor" or "RiseOn.Auth.Debug" or "RiseOn.Auth.Android" or "RiseOn.Auth.GameKit" or "Google.Play.Games" or "Apple.GameKit") return;
                if (!start.Compilation.ReferencedAssemblyNames.Any(reference => reference.Name is "RiseOn.Auth")) return;
                start.RegisterOperationAction(Check, OperationKind.Invocation, OperationKind.MethodReference, OperationKind.PropertyReference, OperationKind.EventReference);
            });

            static void Check(OperationAnalysisContext context) {
                ISymbol member = context.Operation switch {
                    IInvocationOperation invocation => invocation.TargetMethod,
                    IMethodReferenceOperation method => method.Method,
                    IPropertyReferenceOperation property => property.Property,
                    IEventReferenceOperation item => item.Event,
                    _ => null
                };
                if (member == null) return;
                var type = member.ContainingType?.ToDisplayString();
                var assembly = member.ContainingAssembly?.Name;
                var name = member.Name;
                string replacement = null;
                var wrapped = false;
                if (assembly is "Google.Play.Games") {
                    if (type is "GooglePlayGames.PlayGamesPlatform" or "GooglePlayGames.BasicApi.IPlayGamesClient" or "GooglePlayGames.Android.AndroidClient") {
                        wrapped = name is "Authenticate" or "ManuallyAuthenticate" or "Activate" or "IsAuthenticated" or "localUser";
                        replacement = name switch { "GetUserId" => "AuthPlayer.Id", "GetUserDisplayName" => "AuthPlayer.DisplayName", "GetUserImageUrl" or "LoadUsers" => "AuthPlayer.LoadPhotoAsync", _ => null };
                    }
                    if (type is "GooglePlayGames.PlayGamesLocalUser" or "GooglePlayGames.PlayGamesUserProfile") {
                        wrapped = name is "Authenticate" or "authenticated";
                        replacement = name switch { "id" => "AuthPlayer.Id", "userName" => "AuthPlayer.DisplayName", "image" or "AvatarURL" => "AuthPlayer.LoadPhotoAsync", _ => null };
                    }
                }
                if (assembly is "Apple.GameKit") {
                    if (type is "Apple.GameKit.GKLocalPlayer") wrapped = name is "Authenticate" or "Local" or "IsAuthenticated" or "AuthenticateUpdate" or "AuthenticateError";
                    if (type is "Apple.GameKit.GKPlayer") replacement = name switch { "GamePlayerId" => "AuthPlayer.Id", "DisplayName" or "Alias" => "AuthPlayer.DisplayName", "LoadPhoto" => "AuthPlayer.LoadPhotoAsync", _ => null };
                }
                if (assembly != null && assembly.StartsWith("UnityEngine", System.StringComparison.Ordinal)) {
                    if (type is "UnityEngine.Social") wrapped = name is "Active" or "localUser";
                    if (type is "UnityEngine.SocialPlatforms.ILocalUser" or "UnityEngine.SocialPlatforms.ISocialPlatform" or "UnityEngine.SocialPlatforms.GameCenter.GameCenterPlatform") wrapped = name is "Authenticate" or "authenticated" or "localUser";
                    if (type is "UnityEngine.SocialPlatforms.IUserProfile") replacement = name switch { "id" => "AuthPlayer.Id", "userName" => "AuthPlayer.DisplayName", "image" => "AuthPlayer.LoadPhotoAsync", _ => null };
                }
                if (replacement != null) context.ReportDiagnostic(Diagnostic.Create(player, context.Operation.Syntax.GetLocation(), replacement, member.ToDisplayString()));
                else if (wrapped) context.ReportDiagnostic(Diagnostic.Create(session, context.Operation.Syntax.GetLocation(), member.ToDisplayString()));
            }
        }

    }
}