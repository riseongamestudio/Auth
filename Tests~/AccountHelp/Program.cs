using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEngine;

internal static class Program {
    private static int checks;
    private static void Check(bool value, string name) { if (!value) throw new Exception(name); ++checks; }
    public static async Task<int> Main() {
        try { await Run(); return 0; } catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    private static async Task Run() {
        SynchronizationContext.SetSynchronizationContext(new InlineContext()); AuthThread.Capture();
        int calls = 0;
        UniTask<Result<AuthAccountHelpPresentation, AuthCode>> Launch(AuthPlatform platform, string url) {
            ++calls;
            Check(url.StartsWith("https://support.", StringComparison.Ordinal), "official HTTPS URL");
            return UniTask.FromResult(Route(AuthAccountHelpPresentation.Overlay));
        }
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        var threw = false;
        try { await AccountHelp.OpenAsync(AuthPlatform.Android, canceled.Token, Launch); } catch (OperationCanceledException) { threw = true; }
        Check(threw && calls == 0, "pre-cancel never launches");
        var unsupported = await AccountHelp.OpenAsync(AuthPlatform.Unsupported, default, Launch);
        Check(unsupported.Code == AuthCode.Unsupported && calls == 0, "unsupported never opens browser");
        foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
            var result = await AccountHelp.OpenAsync(platform, default, Launch);
            Check(result.IsSuccess && result.Value == AuthAccountHelpPresentation.Overlay, "launch works without auth Boot");
        }
        Check(AccountHelp.Url(AuthPlatform.Android) == "https://support.google.com/googleplay/answer/14754238", "Android exact account help");
        Check(AccountHelp.Url(AuthPlatform.IOS) == "https://support.apple.com/guide/iphone/iph3b2f23e83/ios", "iOS exact account help");
        var unavailable = await AccountHelp.OpenAsync(AuthPlatform.Android, default, (_, _) => throw new InvalidOperationException("native missing"));
        Check(unavailable.Code == AuthCode.Unavailable && unavailable.Error.Operation == "OpenAccountHelp", "native failure is returned");
        var pending = new UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>>();
        using var cancellation = new CancellationTokenSource();
        var waiter = AccountHelp.OpenAsync(AuthPlatform.Android, cancellation.Token, (_, _) => pending.Task);
        cancellation.Cancel(); threw = false;
        try { await waiter; } catch (OperationCanceledException) { threw = true; }
        Check(threw && pending.Task.Status == UniTaskStatus.Pending, "cancel waiter leaves native UI alone");
        Check(pending.TrySetResult(Route(AuthAccountHelpPresentation.Overlay)), "late native completion remains valid");
        var fallback = await AccountHelp.OpenAsync(AuthPlatform.IOS, default, (_, _) => UniTask.FromResult(Route(AuthAccountHelpPresentation.SystemBrowser)));
        Check(fallback.IsSuccess && fallback.Value == AuthAccountHelpPresentation.SystemBrowser, "fallback route retained");
        Application.isEditor = true; Application.platform = RuntimePlatform.Android;
        Check(AccountHelpNative.Platform == AuthPlatform.Unsupported, "Editor never opens native account help");
        Application.isEditor = false;
#if UNITY_ANDROID
        Check(AccountHelpNative.Platform == AuthPlatform.Android, "Android Player platform");
        Check((await AccountHelpNative.OpenAsync(AuthPlatform.Android, AccountHelp.AndroidUrl)).Value == AuthAccountHelpPresentation.Overlay, "JNI proxy callback delivers on Auth main thread");
#elif UNITY_IOS
        Application.platform = RuntimePlatform.IPhonePlayer;
        Check(AccountHelpNative.Platform == AuthPlatform.IOS, "iOS Player platform");
        var ios = await AccountHelpNative.OpenAsync(AuthPlatform.IOS, AccountHelp.IosUrl);
        Check(!ios.IsSuccess && ios.Code == AuthCode.Unavailable && Application.opened == null, "missing Safari plugin reports unavailable without optimistic fallback");
#else
        Check((await AccountHelpNative.OpenAsync(AuthPlatform.Unsupported, "ignored")).Code == AuthCode.Unsupported, "unsupported adapter does not launch");
#endif
        Console.WriteLine($"Account help checks PASS: {checks}");
    }
    private static Result<AuthAccountHelpPresentation, AuthCode> Route(AuthAccountHelpPresentation route) => Result<AuthAccountHelpPresentation, AuthCode>.Success(route, AuthCode.Success);
    private sealed class InlineContext : SynchronizationContext {
        public override void Post(SendOrPostCallback callback, object state) => callback(state);
        public override void Send(SendOrPostCallback callback, object state) => callback(state);
    }
}