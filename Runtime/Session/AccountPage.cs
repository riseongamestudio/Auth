using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform;
using UnityEngine;

namespace RiseOn.Auth {
    /// <summary>
    /// Where the player changes the account they play with: Google's Play Games settings over the game on Android, or Google's instructions on a device that cannot show them, and Settings on iOS.
    /// </summary>
    internal static class AccountPage {
        private const string PlayGamesHelp = "https://support.google.com/googleplay/answer/14754238";
        // Google's screen closes by itself within a second when the device has no Google account, and says nothing about it. A player who is signed in has one, and may simply be quick.
        private const double ClosedByItself = 2;

        // A second tap waits for the screen that is already open.
        private static UniTaskCompletionSource<Result<AuthCode>> open;

        internal static UniTask<Result<AuthCode>> OpenAsync(CancellationToken token) {
            var screen = open;
            if (screen == null) {
                screen = open = new UniTaskCompletionSource<Result<AuthCode>>();
                Run(screen).Forget();
            }
            return screen.Task.AttachExternalCancellation(token);

            // Goes on when the caller stops waiting, as the screen stays open.
            static async UniTaskVoid Run(UniTaskCompletionSource<Result<AuthCode>> done) {
                var result = Result<AuthCode>.Success(AuthCode.Success);
                try {
                    if (!Application.isPlaying) result = Failure(AuthCode.Unsupported, "The account screen opens in Play mode only.");
                    else if (!await OpenScreenAsync()) result = PlatformSdk.IsIOS ? Failure(AuthCode.Unavailable, "The Game Center settings did not open.") : await OpenHelpAsync();
                } catch (Exception error) {
                    result = Failure(AuthCode.Unavailable, "The account screen could not open.", error);
                }
                if (open == done) open = null;
                done.TrySetResult(result);
            }
        }

        private static async UniTask<Result<AuthCode>> OpenHelpAsync() {
            var page = await PlatformSdk.OpenWebPageAsync(PlayGamesHelp);
            return page.IsSuccess ? Result<AuthCode>.Success(AuthCode.Success)
                : Failure(page.Code is PlatformCode.Unsupported ? AuthCode.Unsupported : AuthCode.Unavailable, page.Error.Message, page.Error.Exception);
        }

        private static Result<AuthCode> Failure(AuthCode code, string message, Exception error = null) =>
            Result<AuthCode>.Failure(code, new ResultError(nameof(AuthSdk.ManageAccountAsync), message, exception: error));

        /// <summary>False when the device could not show its own screen.</summary>
        private static UniTask<bool> OpenScreenAsync() {
            if (Application.isEditor) return AuthSdk.editorAccountScreen?.Invoke() ?? UniTask.FromResult(false);
            #if UNITY_ANDROID
            return OpenPlayGamesAsync();
            #elif UNITY_IOS
            return OpenGameCenterAsync();
            #else
            return UniTask.FromResult(false);
            #endif
        }

        #if UNITY_ANDROID
        private static async UniTask<bool> OpenPlayGamesAsync() {
            var started = Time.realtimeSinceStartupAsDouble;
            try {
                await PlatformSdk.LeaveAsync(() => {
                    using var unity    = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                    using var bridge   = new AndroidJavaClass("com.riseon.auth.AuthBridge");
                    bridge.CallStatic("openAccountSettings", activity);
                });
            } catch (AndroidJavaException error) {
                Debug.LogWarning($"{nameof(AuthSdk)}: the Play Games settings did not open, so the player gets Google's instructions. {error.Message}");
                return false;
            }
            return AuthSdk.State.Status is AuthStatus.SignedIn || Time.realtimeSinceStartupAsDouble - started > ClosedByItself;
        }
        #endif

        #if UNITY_IOS
        private static UniTaskCompletionSource<bool> settings;

        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void ROAuthOpenSettings(int gameCenter, Action<int> opened);

        // The player always gets the page or the way to it.
        private static async UniTask<bool> OpenGameCenterAsync() {
            if (await OpenSettingsAsync(true)) return true;
            if (await GameCenterGuide.ShowAsync(true) && !await OpenSettingsAsync(false)) await GameCenterGuide.ShowAsync(false);
            return true;
        }

        private static async UniTask<bool> OpenSettingsAsync(bool gameCenter) {
            settings = new UniTaskCompletionSource<bool>();
            var leave = PlatformSdk.LeaveAsync(() => ROAuthOpenSettings(gameCenter ? 1 : 0, Opened));
            if (!await settings.Task) return false;
            await leave;
            return true;
        }

        [AOT.MonoPInvokeCallback(typeof(Action<int>))]
        private static void Opened(int opened) { settings.TrySetResult(opened != 0); }
        #endif

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { open = null; }
    }
}