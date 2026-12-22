using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal static class AccountHelp {
        internal const string AndroidUrl = "https://support.google.com/googleplay/answer/14754238";
        internal const string IosUrl = "https://support.apple.com/guide/iphone/iph3b2f23e83/ios";
        internal const string Operation = "OpenAccountHelp";

        internal static string Url(AuthPlatform platform) => platform switch {
            AuthPlatform.Android => AndroidUrl,
            AuthPlatform.IOS => IosUrl,
            _ => null
        };

        internal static async UniTask<Result<AuthAccountHelpPresentation, AuthCode>> OpenAsync(AuthPlatform platform, CancellationToken token,
            Func<AuthPlatform, string, UniTask<Result<AuthAccountHelpPresentation, AuthCode>>> launch) {
            token.ThrowIfCancellationRequested();
            var url = Url(platform);
            if (url == null) return Failure(AuthCode.Unsupported, "Account help is supported on Android and iOS Players.");
            PlannedLeave.Next();
            try {
                return await AuthThread.Wait(launch(platform, url).AsTask(), token);
            } catch (Exception error) when (error is not OperationCanceledException) {
                return Failure(AuthCode.Unavailable, "Could not open account help: " + error.Message, error);
            }
        }

        internal static Result<AuthAccountHelpPresentation, AuthCode> Failure(AuthCode code, string message, Exception exception = null) =>
            Result<AuthAccountHelpPresentation, AuthCode>.Failure(code, new ResultError(Operation, message, exception: exception));
    }
}