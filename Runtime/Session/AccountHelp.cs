using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform;

namespace RiseOn.Auth {
    internal static class AccountHelp {
        internal const string AndroidUrl = "https://support.google.com/googleplay/answer/14754238";
        internal const string IosUrl = "https://support.apple.com/guide/iphone/iph3b2f23e83/ios";

        internal static async UniTask<Result<AuthCode>> OpenAsync(CancellationToken token) {
            var page = await PlatformSdk.OpenWebPageAsync(PlatformSdk.IsIOS ? IosUrl : AndroidUrl, token);
            if (page.IsSuccess) return Result<AuthCode>.Success(AuthCode.Success);
            var code = page.Code is PlatformCode.Unsupported ? AuthCode.Unsupported : AuthCode.Unavailable;
            return Result<AuthCode>.Failure(code, new ResultError(nameof(AuthSdk.OpenAccountHelpAsync), page.Error.Message, exception: page.Error.Exception));
        }
    }
}