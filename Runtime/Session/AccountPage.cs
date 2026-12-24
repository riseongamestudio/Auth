using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using RiseOn.Platform;
using UnityEngine;

namespace RiseOn.Auth {
    /// <summary>
    /// Where the player changes the account they play with, over the game: Google's Play Games settings on Android, or Google's instructions on a device that cannot show them.<br/>
    /// iOS has no such screen for games, so there it is a panel of this pack with the player, their Game Center profile, and the device's Game Center settings.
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
                    else if (!await OpenScreenAsync()) result = PlatformSdk.IsIOS ? Failure(AuthCode.Unavailable, "There was no screen to show the account panel on.") : await OpenHelpAsync();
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
        private static UniTaskCompletionSource<bool> panel;

        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void ROAuthShowAccount([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string words, Action<int> closed);

        private static async UniTask<bool> OpenGameCenterAsync() {
            // The way to the device's settings and back is part of the same visit.
            using var leave = PlannedLeave.Begin();
            panel = new UniTaskCompletionSource<bool>();
            ROAuthShowAccount(GameCenterWords.Table, Closed);
            return await panel.Task;
        }

        [AOT.MonoPInvokeCallback(typeof(Action<int>))]
        private static void Closed(int shown) { panel.TrySetResult(shown != 0); }
        #endif

        // Static state outlives a play session when the Editor skips the domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { open = null; }
    }
}