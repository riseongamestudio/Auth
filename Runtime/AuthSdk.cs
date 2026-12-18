﻿﻿using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrap;
using UnityEngine;

namespace RiseOn.Auth {
    public static class AuthSdk {
        private static AuthSession session;
        private static AuthHost host;
        internal static long NextGeneration(long floor = 0) { generation = Math.Max(generation, floor) + 1; return generation; }
        private static readonly List<Subscription> subscriptions = new();
        private static long generation;
        private static bool notSetUpReported;
        private static AuthState initial = AuthState.Initial();
        internal static readonly AuthBootStep boot = new();
        public static BootStep Boot => boot;
        public static AuthState State => session?.State ?? initial;
        internal static Func<IAuthPlatform> editorPlatform;
        internal static Func<IAuthPlatform> gameKitPlatform;
        internal static Action editorStarted;
        internal static Action editorStopped;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() {
            session = null; host = null; subscriptions.Clear(); notSetUpReported = false; initial = AuthState.Initial(NextGeneration());
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Capture() { AuthThread.Capture(); }
        public static IDisposable ObserveState(Action<AuthState> callback) {
            return AuthThread.Call<IDisposable>(() => {
                var subscription = new Subscription(callback);
                subscriptions.Add(subscription);
                if (session != null) subscription.Attach(session); else subscription.Deliver(initial);
                return subscription;
            });
        }
        public static Task<AuthResult<AuthState>> ConnectAsync(CancellationToken token = default) { return Connect(true, token); }
        /// <summary>Opens the platform's official account-management instructions. Completion acknowledges overlay dispatch or a successful system-browser open, not that a page loaded or the account changed.</summary>
        /// <remarks>Does not require Boot or sign in. Cancellation after dispatch cancels only the waiter; it does not close the browser.</remarks>
        public static Task<AuthResult<AuthAccountHelpPresentation>> OpenAccountHelpAsync(CancellationToken token = default) {
            return AuthThread.Run(() => AccountHelp.OpenAsync(AccountHelpNative.Platform, token, AccountHelpNative.OpenAsync));
        }
        internal static Task<AuthResult<AuthState>> Connect(bool manual, CancellationToken token) {
            return AuthThread.Run(() => {
                if (token.IsCancellationRequested) return Task.FromResult(AuthResult<AuthState>.Failure(new AuthError(AuthCode.Canceled, "Connect", State.Platform, "The waiter was canceled.")));
                if (session == null && manual) return Task.FromResult(AuthResult<AuthState>.Failure(new AuthError(AuthCode.NotStarted, "Connect", State.Platform, "Run AuthSdk.Boot first.")));
                if (session == null) {
                    session = new AuthSession(CreatePlatform(), generation);
                    var owner = new GameObject("RiseOn Auth"); UnityEngine.Object.DontDestroyOnLoad(owner); host = owner.AddComponent<AuthHost>();
                    var created = session;
                    foreach (var observer in subscriptions.ToArray()) {
                        if (!ReferenceEquals(session, created)) break;
                        observer.Attach(created);
                    }
                    if (!ReferenceEquals(session, created)) return StartupRetired(created);
                    if (Application.isEditor) editorStarted?.Invoke();
                    if (!ReferenceEquals(session, created)) return StartupRetired(created);
                }
                return AuthThread.Wait(session.Connect(manual), token, State.Platform, "Connect");
            });

            static Task<AuthResult<AuthState>> StartupRetired(AuthSession retired) => Task.FromResult(AuthResult<AuthState>.Failure(new AuthError(AuthCode.StaleSession, "Connect", retired.State.Platform, "This session ended during startup.")));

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
        public static Task<AuthResult<AuthState>> ValidateSessionAsync(long sessionGeneration, CancellationToken token = default) {
            return AuthThread.Run(() => session == null
                ? Task.FromResult(AuthResult<AuthState>.Failure(new AuthError(AuthCode.NotStarted, "ValidateSession", State.Platform, "Run AuthSdk.Boot first.")))
                : AuthThread.Wait(session.ValidateAsync(sessionGeneration), token, State.Platform, "ValidateSession"));
        }
        internal static Task<AuthResult<AuthPhoto>> LoadPhotoAsync(AuthPlayer player, CancellationToken token) {
            return AuthThread.Run(() => {
                if (token.IsCancellationRequested) return Task.FromResult(AuthResult<AuthPhoto>.Failure(new AuthError(AuthCode.Canceled, "LoadPhoto", player.Platform, "The waiter was canceled.")));
                return session == null ? Task.FromResult(AuthResult<AuthPhoto>.Failure(new AuthError(AuthCode.StaleSession, "LoadPhoto", player.Platform, "This session has ended."))) : AuthThread.Wait(session.LoadPhoto(player), token, player.Platform, "LoadPhoto");
            });
        }
        internal static void Resume() { if (session != null) _ = session.RefreshAsync(); }
        internal static void Destroyed(AuthHost owner) { if (host == owner) Shutdown(); }
        internal static void Shutdown() {
            if (Application.isEditor) editorStopped?.Invoke();
            var stopped = session; session = null;
            var owner = host; host = null;
            var reset = initial = AuthState.Initial(NextGeneration());
            foreach (var observer in subscriptions.ToArray()) observer.Detach();
            stopped?.Dispose();
            if (owner != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(owner.gameObject); else UnityEngine.Object.DestroyImmediate(owner.gameObject); }
            foreach (var observer in subscriptions.ToArray()) {
                // An observer may synchronously start a newer session while receiving reset.
                if (session != null || !ReferenceEquals(initial, reset)) break;
                observer.Deliver(reset);
            }
        }
        private sealed class Subscription : IDisposable {
            private readonly Action<AuthState> callback;
            private IDisposable attached;
            private bool disposed;
            private AuthState delivered;
            internal Subscription(Action<AuthState> callback) { this.callback = callback ?? throw new ArgumentNullException(nameof(callback)); }
            internal void Detach() { attached?.Dispose(); attached = null; }
            internal void Attach(AuthSession value) {
                if (disposed) return;
                Detach();
                var next = value.Observe(Deliver);
                if (disposed || !ReferenceEquals(session, value)) next.Dispose(); else attached = next;
            }
            internal void Deliver(AuthState state) { if (!disposed && (delivered == null || delivered.Version != state.Version || delivered.Generation != state.Generation || delivered.Status != state.Status || delivered.Platform != state.Platform)) { delivered = state; try { callback(state); } catch (Exception error) { UnityEngine.Debug.LogException(error); } } }
            public void Dispose() { AuthThread.Post(() => { disposed = true; Detach(); subscriptions.Remove(this); }); }
        }
    }
}