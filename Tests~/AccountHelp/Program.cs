﻿﻿using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Auth;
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
        Task<AuthResult<AuthAccountHelpPresentation>> Launch(AuthPlatform platform, string url) {
            ++calls;
            Check(url.StartsWith("https://support.", StringComparison.Ordinal), "official HTTPS URL");
            return Task.FromResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.Overlay));
        }
        using var canceled = new CancellationTokenSource(); canceled.Cancel();
        var before = await AccountHelp.OpenAsync(AuthPlatform.Android, canceled.Token, Launch);
        Check(before.Error.Code == AuthCode.Canceled && calls == 0, "pre-cancel never launches");
        var unsupported = await AccountHelp.OpenAsync(AuthPlatform.Unsupported, default, Launch);
        Check(unsupported.Error.Code == AuthCode.Unsupported && calls == 0, "unsupported never opens browser");
        foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
            var result = await AccountHelp.OpenAsync(platform, default, Launch);
            Check(result.Succeeded && result.Value == AuthAccountHelpPresentation.Overlay, "launch works without auth Boot");
        }
        Check(AccountHelp.Url(AuthPlatform.Android) == "https://support.google.com/googleplay/answer/14754238", "Android exact account help");
        Check(AccountHelp.Url(AuthPlatform.IOS) == "https://support.apple.com/guide/iphone/iph3b2f23e83/ios", "iOS exact account help");
        var unavailable = await AccountHelp.OpenAsync(AuthPlatform.Android, default, (_, _) => throw new InvalidOperationException("native missing"));
        Check(unavailable.Error.Code == AuthCode.Unavailable && unavailable.Error.Operation == "OpenAccountHelp", "native failure is returned");
        var pending = new TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>>();
        using var cancellation = new CancellationTokenSource();
        var waiter = AccountHelp.OpenAsync(AuthPlatform.Android, cancellation.Token, (_, _) => pending.Task);
        cancellation.Cancel(); Check((await waiter).Error.Code == AuthCode.Canceled && !pending.Task.IsCompleted, "cancel waiter leaves native UI alone");
        pending.SetResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.Overlay));
        Check(pending.Task.Result.Succeeded, "late native completion remains valid");
        var fallback = await AccountHelp.OpenAsync(AuthPlatform.IOS, default, (_, _) => Task.FromResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.SystemBrowser)));
        Check(fallback.Succeeded && fallback.Value == AuthAccountHelpPresentation.SystemBrowser, "fallback route retained");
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
        Check(!ios.Succeeded && ios.Error.Code == AuthCode.Unavailable && Application.opened == null, "missing Safari plugin reports unavailable without optimistic fallback");
#else
        Check((await AccountHelpNative.OpenAsync(AuthPlatform.Unsupported, "ignored")).Error.Code == AuthCode.Unsupported, "unsupported adapter does not launch");
#endif
        Console.WriteLine($"Account help checks PASS: {checks}");
    }
    private sealed class InlineContext : SynchronizationContext {
        public override void Post(SendOrPostCallback callback, object state) => callback(state);
        public override void Send(SendOrPostCallback callback, object state) => callback(state);
    }
}