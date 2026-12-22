using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using UnityEngine;

namespace RiseOn.Auth {
    internal sealed class AuthBootStep : BootStep {
        public override BootStepSettings CreateDefaults() { var settings = new BootStepSettings(); settings.Stages.Add(new(nameof(AuthStage.Connect), "Connecting game services")); return settings; }
        public override string Name => "Auth";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) { declaration.Stages<AuthStage>(); }
        public override async UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(AuthStage.Connect); context?.Indeterminate();
                var result = await AuthSdk.Connect(false, token);
                if (result.Error?.Code is AuthCode.Unsupported) return BootResult.NotApplicable("Auth supports Android and iOS only", postcondition: true);
                if (!result.Succeeded) {
                    if (result.Error.Code is AuthCode.Canceled) return BootResult.Canceled("Auth waiter canceled");
                    return Failure(result.Error);
                }
                return result.Value.Status is AuthStatus.SignedIn ? BootResult.Succeeded("Auth") : BootResult.Degraded(result.Value.Error?.ToString() ?? "Auth LocalOnly", postcondition: true);
            } catch (Exception error) { return Failure(new(AuthCode.Configuration, "Boot", AuthSdk.State.Platform, error.Message, error.GetType().FullName)); }

            static BootResult Failure(AuthError error) { return BootResult.Failed(new BootFailure("RiseOn.Auth", error.Code.ToString(), error.Operation, "Authentication setup failed", error.Message + " " + error, new[] { BootAction.Retry })); }
        }
        public override UniTask<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("Auth only supports Retry.");
            return ExecuteAsync(context, token);
        }
    }
}