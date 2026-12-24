using System;
using System.ComponentModel;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Auth {
    public static class AuthSdk {
        private static AuthSession session;
        private static AuthHost host;
        internal static long NextGeneration(long floor = 0) { generation = Math.Max(generation, floor) + 1; return generation; }
        private static long generation;
        private static bool notSetUpReported;
        private static AuthState initial = AuthState.Initial();
        internal static readonly AuthBootStep boot = new();
        public static BootStep Boot => boot;
        /// <summary>True once the platform has answered the current session, signed in or not.</summary>
        public static bool IsReady => session is { Answered: true };
        public static AuthState State => session?.State ?? initial;
        /// <summary>Raised on the main thread when <see cref="State"/> changes. Nothing is replayed, so read State after subscribing.</summary>
        public static event Action<AuthState> StateChanged;
        internal static Func<IAuthPlatform> editorPlatform;
        internal static Func<IAuthPlatform> gameKitPlatform;
        /// <summary>The Editor's stand-in of Google's Play Games settings. False when the simulated device would not show them.</summary>
        internal static Func<UniTask<bool>> editorSignOutScreen;
        internal static Action editorStarted;
        internal static Action editorStopped;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            session = null; host = null; StateChanged = null; notSetUpReported = false; initial = AuthState.Initial(NextGeneration());
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Capture() { AuthThread.Capture(); }
        /// <summary>Signs the player in, showing the platform's sign-in UI when needed. Before Boot has run it waits for it.</summary>
        public static async UniTask<Result<AuthState, AuthCode>> ConnectAsync(CancellationToken token = default) {
            if (await WaitForSession(nameof(ConnectAsync), token) is { } failure) return failure;
            return await Connect(true, token);
        }
        /// <summary>For the game's Sign Out button. Before Boot has run it waits for it.<br/>
        /// iOS signs out at once: the game stops using Game Center, also after a restart, until <see cref="ConnectAsync"/>.<br/>
        /// Android keeps the sign-in of every game itself, so only the player can end it: the device's dialog shows the way and opens Google's Play Games settings. The call completes when the player is back, with the state read again. Still <see cref="AuthStatus.SignedIn"/> means that they stayed or picked another account.</summary>
        /// <remarks>Google does not document the link to its settings. Canceling the token ends only this wait; the screen stays open.</remarks>
        public static async UniTask<Result<AuthState, AuthCode>> SignOutAsync(CancellationToken token = default) {
            if (await WaitForSession(nameof(SignOutAsync), token) is { } failure) return failure;
            if (session.SignsOutInGame) session.SignOut();
            else {
                var shown = await SignOutPage.OpenAsync(token);
                if (!shown.IsSuccess) return Result<AuthState, AuthCode>.Failure(shown.Code, shown.Error);
                if (session != null) await AuthThread.Wait(session.RefreshAsync(), token);
            }
            return Result<AuthState, AuthCode>.Success(State, AuthCode.Success);
        }
        // Also the boot step's entry: it must not wait for its own Boot.
        internal static async UniTask<Result<AuthState, AuthCode>> Connect(bool manual, CancellationToken token) {
            await UniTask.SwitchToMainThread(token);
            if (session == null) {
                var created = Adopt(new AuthSession(CreatePlatform(), generation));
                var owner = new GameObject("RiseOn Auth"); UnityEngine.Object.DontDestroyOnLoad(owner); host = owner.AddComponent<AuthHost>();
                if (Application.isEditor) editorStarted?.Invoke();
                if (!ReferenceEquals(session, created)) return Result<AuthState, AuthCode>.Failure(AuthCode.StaleSession, new ResultError("Connect", "This session ended during startup. Retry."));
            }
            return await AuthThread.Wait(session.Connect(manual), token);

            static IAuthPlatform CreatePlatform() {
                switch (Application.platform) {
                    case RuntimePlatform.WindowsEditor: case RuntimePlatform.OSXEditor: case RuntimePlatform.LinuxEditor:
                        return editorPlatform?.Invoke() ?? throw new InvalidOperationException("Select an Auth Editor simulation profile.");
                    case RuntimePlatform.Android:
#if UNITY_ANDROID
                        if (string.IsNullOrWhiteSpace(GooglePlayGames.PlayGamesSettings.LoadInstance()?.AppId)) {
                            if (!notSetUpReported) { notSetUpReported = true; UnityEngine.Debug.LogWarning("RiseOn Auth: " + NotSetUpPlatform.Message + "; local play remains available. Achievements stay local; leaderboards and friends are unavailable."); }
                            return new NotSetUpPlatform();
                        }
                        return new AndroidAuth();
#else
                        throw new InvalidOperationException("The Android adapter is not compiled.");
#endif
                    case RuntimePlatform.IPhonePlayer:
#if UNITY_IOS
                        return gameKitPlatform?.Invoke() ?? throw new InvalidOperationException("Install Apple GameKit 4.1.0 and Core 3.3.0 before building iOS. See the Auth installation instructions.");
#else
                        throw new InvalidOperationException("The GameKit adapter is not compiled.");
#endif
                    default: UnityEngine.Debug.LogError("RiseOn Auth: this platform is unsupported; only Android and iOS have native authentication."); return new UnsupportedPlatform();
                }
            }
        }
        /// <summary>Consumer adapters await this immediately before a service operation; it reads native identity without sign-in UI.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static async UniTask<Result<AuthState, AuthCode>> ValidateSessionAsync(long sessionGeneration, CancellationToken token = default) {
            if (await WaitForSession(nameof(ValidateSessionAsync), token) is { } failure) return failure;
            return await AuthThread.Wait(session.ValidateAsync(sessionGeneration).AsTask(), token);
        }
        internal static async UniTask<Result<AuthPhoto, AuthCode>> LoadPhotoAsync(AuthPlayer player, CancellationToken token) {
            await UniTask.SwitchToMainThread(token);
            if (session == null) return Result<AuthPhoto, AuthCode>.Failure(AuthCode.StaleSession, new ResultError("LoadPhoto", "This session has ended. Use the player from the current AuthSdk.State."));
            return await AuthThread.Wait(session.LoadPhoto(player).AsTask(), token);
        }
        // Null once a session exists. Otherwise Boot finished without one, and this says why.
        private static async UniTask<Result<AuthState, AuthCode>> WaitForSession(string operation, CancellationToken token) {
            await UniTask.SwitchToMainThread(token);
            if (session != null) return null;
            BootResult outcome;
            try { outcome = await boot.WhenReady(token); }
            catch (InvalidOperationException error) { return Result<AuthState, AuthCode>.Failure(AuthCode.NotStarted, new ResultError(operation, error.Message, exception: error)); }
            if (session != null) return null;
            var reason = outcome.Failure?.Message ?? outcome.Reason ?? outcome.Outcome.ToString();
            var code = outcome.Outcome switch { BootOutcome.NotApplicable => AuthCode.Unsupported, BootOutcome.Failed or BootOutcome.Degraded => AuthCode.Configuration, _ => AuthCode.NotStarted };
            return Result<AuthState, AuthCode>.Failure(code,
                new ResultError(operation, "Auth did not start (" + reason + "). Check the Auth step in the boot profile and BootstrapSdk.Report."));
        }
        // Makes this the running session and forwards its changes to StateChanged.
        private static AuthSession Adopt(AuthSession value) {
            session = value;
            // Version 0 is the blank state a new session starts with, not a change.
            value.Observe(state => { if (state.Version > 0) Raise(state); });
            return value;
        }
        private static void Raise(AuthState state) {
            if (StateChanged is not { } handlers) return;
            foreach (Action<AuthState> handler in handlers.GetInvocationList()) {
                // A handler may move the state on or end the session; every subscriber has then been given the newer one.
                if (!ReferenceEquals(State, state)) return;
                try { handler(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
        }
        internal static void Resume() { if (session != null) _ = session.RefreshAsync(); }
        internal static void Destroyed(AuthHost owner) { if (host == owner) Shutdown(); }
        internal static void Shutdown() {
            if (Application.isEditor) editorStopped?.Invoke();
            var stopped = session; session = null;
            var owner = host; host = null;
            var reset = initial = AuthState.Initial(NextGeneration());
            stopped?.Dispose();
            if (owner != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(owner.gameObject); else UnityEngine.Object.DestroyImmediate(owner.gameObject); }
            // A waiter released by the disposal may already have started a newer session.
            Raise(reset);
        }
    }
}