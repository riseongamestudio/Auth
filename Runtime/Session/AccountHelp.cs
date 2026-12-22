using System;
using System.Threading;
using System.Threading.Tasks;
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

        internal static async Task<AuthResult<AuthAccountHelpPresentation>> OpenAsync(AuthPlatform platform, CancellationToken token,
            Func<AuthPlatform, string, Task<AuthResult<AuthAccountHelpPresentation>>> launch) {
            if (token.IsCancellationRequested) return Failure(platform, AuthCode.Canceled, "The waiter was canceled before opening account help.");
            var url = Url(platform);
            if (url == null) return Failure(platform, AuthCode.Unsupported, "Account help is supported on Android and iOS Players.");
            PlannedLeave.Next();
            try {
                return await AuthThread.Wait(launch(platform, url), token, platform, Operation);
            } catch (Exception error) {
                return Failure(platform, AuthCode.Unavailable, "Could not open account help: " + error.Message);
            }
        }

        internal static AuthResult<AuthAccountHelpPresentation> Failure(AuthPlatform platform, AuthCode code, string message) =>
            AuthResult<AuthAccountHelpPresentation>.Failure(new AuthError(code, Operation, platform, message));
    }
}