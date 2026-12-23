using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Collections.Generic;
using System.Runtime.InteropServices;
#endif

namespace RiseOn.Auth {
    internal static class AccountHelpNative {
        internal static AuthPlatform Platform => Application.isEditor ? AuthPlatform.Unsupported : Application.platform switch {
            RuntimePlatform.Android => AuthPlatform.Android,
            RuntimePlatform.IPhonePlayer => AuthPlatform.IOS,
            _ => AuthPlatform.Unsupported
        };

        internal static UniTask<Result<AuthAccountHelpPresentation, AuthCode>> OpenAsync(AuthPlatform platform, string url) {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (platform == AuthPlatform.Android) {
                var completion = new UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>>();
                var callback = new Callback(completion);
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge = new AndroidJavaClass("com.riseon.auth.AccountHelpBridge");
                bridge.CallStatic("open", activity, url, callback);
                return completion.Task;
            }
#endif
#if UNITY_IOS && !UNITY_EDITOR
            if (platform == AuthPlatform.IOS) {
                var request = ++nextRequest;
                var completion = new UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>>();
                pending.Add(request, completion);
                try { RiseOnAuthPresentAccountHelp(url, request, nativeCallback); }
                catch (Exception) {
                    pending.Remove(request);
                    completion.TrySetResult(AccountHelp.Failure(AuthCode.Unavailable, "The native account-help browser could not be launched. Verify the iOS plugin is included."));
                }
                return completion.Task;
            }
#endif
            return UniTask.FromResult(AccountHelp.Failure(AuthCode.Unsupported, "Account help requires a native Android or iOS Player."));
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // The Java UI-thread runnable retains this proxy until its single completion.
        private sealed class Callback : AndroidJavaProxy {
            private readonly UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>> completion;
            internal Callback(UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>> completion) : base("com.riseon.auth.AccountHelpBridge$Callback") { this.completion = completion; }
            [UnityEngine.Scripting.Preserve]
            public void complete(int route, string message) {
                AuthThread.Post(() => completion.TrySetResult(route == 1 || route == 2
                    ? Result<AuthAccountHelpPresentation, AuthCode>.Success(route == 1 ? AuthAccountHelpPresentation.Overlay : AuthAccountHelpPresentation.SystemBrowser, AuthCode.Success)
                    : AccountHelp.Failure(AuthCode.Unavailable, string.IsNullOrWhiteSpace(message) ? "No browser accepted account help. Install or enable a browser." : message)));
            }
        }
#endif
#if UNITY_IOS && !UNITY_EDITOR
        private delegate void NativeCallback(long request, int route);
        private static readonly NativeCallback nativeCallback = Complete;
        private static readonly Dictionary<long, UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>>> pending = new();
        private static long nextRequest;
        [AOT.MonoPInvokeCallback(typeof(NativeCallback))]
        private static void Complete(long request, int route) {
            AuthThread.Post(() => {
                if (!pending.TryGetValue(request, out var completion)) return;
                pending.Remove(request);
                completion.TrySetResult(route == 1 || route == 2
                    ? Result<AuthAccountHelpPresentation, AuthCode>.Success(route == 1 ? AuthAccountHelpPresentation.Overlay : AuthAccountHelpPresentation.SystemBrowser, AuthCode.Success)
                    : AccountHelp.Failure(AuthCode.Unavailable, route < 0
                        ? "Account help needs the app in front with no native screen still opening or closing. Try again in a moment."
                        : "No browser accepted account help. Install or enable a browser."));
            });
        }
        [DllImport("__Internal")]
        private static extern void RiseOnAuthPresentAccountHelp(string url, long request, NativeCallback completed);
#endif
    }
}