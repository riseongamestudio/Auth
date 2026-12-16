using System;
using System.Threading.Tasks;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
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
                int route;
                try { route = RiseOnAuthOpenAccountHelp(url); }
                catch (DllNotFoundException) { route = 0; }
                catch (EntryPointNotFoundException) { route = 0; }
                if (route == 1) return Task.FromResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.Overlay));
                if (route < 0) return Task.FromResult(AccountHelp.Failure(platform, AuthCode.Unavailable, "Another native presentation is active. Close it before opening account help."));
                Application.OpenURL(url);
                return Task.FromResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.SystemBrowser));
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
        [DllImport("__Internal")]
        private static extern int RiseOnAuthOpenAccountHelp(string url);
#endif
    }
}