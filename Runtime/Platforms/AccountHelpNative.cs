﻿﻿using System;
using System.Threading.Tasks;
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

        internal static Task<AuthResult<AuthAccountHelpPresentation>> OpenAsync(AuthPlatform platform, string url) {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (platform == AuthPlatform.Android) {
                var completion = new TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>>();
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
                var completion = new TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>>();
                pending.Add(request, completion);
                try { RiseOnAuthPresentAccountHelp(url, request, nativeCallback); }
                catch (Exception) {
                    pending.Remove(request);
                    completion.TrySetResult(AccountHelp.Failure(platform, AuthCode.Unavailable, "The native account-help browser could not be launched. Verify the iOS plugin is included."));
                }
                return completion.Task;
            }
#endif
            return Task.FromResult(AccountHelp.Failure(platform, AuthCode.Unsupported, "Account help requires a native Android or iOS Player."));
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        // The Java UI-thread runnable retains this proxy until its single completion.
        private sealed class Callback : AndroidJavaProxy {
            private readonly TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>> completion;
            internal Callback(TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>> completion) : base("com.riseon.auth.AccountHelpBridge$Callback") { this.completion = completion; }
            [UnityEngine.Scripting.Preserve]
            public void complete(int route, string message) {
                AuthThread.Post(() => completion.TrySetResult(route == 1 || route == 2
                    ? AuthResult<AuthAccountHelpPresentation>.Success(route == 1 ? AuthAccountHelpPresentation.Overlay : AuthAccountHelpPresentation.SystemBrowser)
                    : AccountHelp.Failure(AuthPlatform.Android, AuthCode.Unavailable, message ?? "No browser accepted account help.")));
            }
        }
#endif
#if UNITY_IOS && !UNITY_EDITOR
        private delegate void NativeCallback(long request, int route);
        private static readonly NativeCallback nativeCallback = Complete;
        private static readonly Dictionary<long, TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>>> pending = new();
        private static long nextRequest;
        [AOT.MonoPInvokeCallback(typeof(NativeCallback))]
        private static void Complete(long request, int route) {
            AuthThread.Post(() => {
                if (!pending.TryGetValue(request, out var completion)) return;
                pending.Remove(request);
                completion.TrySetResult(route == 1 || route == 2
                    ? AuthResult<AuthAccountHelpPresentation>.Success(route == 1 ? AuthAccountHelpPresentation.Overlay : AuthAccountHelpPresentation.SystemBrowser)
                    : AccountHelp.Failure(AuthPlatform.IOS, AuthCode.Unavailable, route < 0
                        ? "Account help requires an active app without another native presentation. Close it and try again."
                        : "No browser accepted account help."));
            });
        }
        [DllImport("__Internal")]
        private static extern void RiseOnAuthPresentAccountHelp(string url, long request, NativeCallback completed);
#endif
    }
}