using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Auth {
    internal sealed class AuthSession : IDisposable {
        // The platforms promise no answer: GameKit may never call back after the player dismissed its sheet.
        // A manual sign-in gets longer because the player may be typing a password. An answer that comes later still counts.
        internal const int AutomaticLimit = 10000, ManualLimit = 60000, ReadLimit = 10000, PhotoLimit = 30000;
        // iOS has one Game Center player for the whole device and knows nothing about a sign-in per game: a game is signed in only because it asks. So signing out means that the game stops asking, and remembers it.
        private bool signedOut;
        private readonly Func<int, Task> delay;
        private readonly IAuthPlatform adapter;
        private readonly List<Observer> observers = new();
        private const string Ended = "This session ended before the call finished. Read AuthSdk.State and retry.";
        private readonly TaskCompletionSource<bool> stopped = new();
        private TaskCompletionSource<Result<AuthState, AuthCode>> pending;
        private Task<bool> refreshing;
        private long attempt;
        private bool disposed, pendingManual;
        internal AuthState State { get; private set; }
        internal bool Answered { get; private set; }
        internal AuthSession(IAuthPlatform adapter, long generation = 0, Func<int, Task> delay = null) {
            this.adapter = adapter; this.delay = delay ?? Task.Delay; State = AuthState.Initial(generation);
            signedOut = !(adapter.Choice ?? AuthSettings.Current.signInNewPlayers);
            adapter.Changed += Changed;
        }
        /// <summary>False where there is nothing to sign in to.</summary>
        internal bool HasAccounts => adapter is not (UnsupportedPlatform or NotSetUpPlatform);
        internal void SignOut() {
            if (disposed) return;
            signedOut = true;
            adapter.Choice = false;
            ++attempt;
            var completion = pending; pending = null;
            var state = StaySignedOut(); completion?.TrySetResult(Outcome(state));
        }
        /// <summary>After the player was where the account changes. A game they had signed out of signs in again, as they went there to pick an account.</summary>
        internal async Task<Result<AuthState, AuthCode>> Return() {
            if (!signedOut) { await RefreshAsync(); return Outcome(); }
            signedOut = false;
            return await Connect(false);
        }
        private AuthState StaySignedOut() {
            return Publish(AuthStatus.LocalOnly, null, AuthCode.Canceled, new("SignOut", "The player is not signed in to this game. SignInAsync signs in."),
                State.Status is AuthStatus.SignedIn ? AuthSdk.NextGeneration(State.Generation) : State.Generation);
        }
        internal IDisposable Observe(Action<AuthState> callback) {
            var observer = new Observer(callback, () => observers.RemoveAll(item => item.Disposed));
            observers.Add(observer); observer.Deliver(State); return observer;
        }
        internal Task<Result<AuthState, AuthCode>> Connect(bool manual) {
            if (disposed) return Task.FromResult(Failure(AuthCode.StaleSession, "Connect", Ended));
            if (pending != null) return manual && !pendingManual ? AfterAutomatic(this, pending.Task) : pending.Task;
            if (signedOut && !manual) return Task.FromResult(Outcome(StaySignedOut()));
            signedOut = false;
            pendingManual = manual;
            var completion = new TaskCompletionSource<Result<AuthState, AuthCode>>();
            pending = completion;
            Start(this, manual, completion).Forget();
            return completion.Task;

            // The player asked for the sign-in sheet; an automatic attempt that fails quietly is not the answer to that.
            static async Task<Result<AuthState, AuthCode>> AfterAutomatic(AuthSession context, Task<Result<AuthState, AuthCode>> automatic) {
                var result = await automatic;
                return context.disposed || context.State.Status is AuthStatus.SignedIn ? result : await context.Connect(true);
            }
            static async UniTaskVoid Start(AuthSession context, bool manual, TaskCompletionSource<Result<AuthState, AuthCode>> completion) {
                if (context.State.Status is AuthStatus.SignedIn) {
                    await context.RefreshAsync();
                    if (context.disposed || context.pending != completion) return;
                    if (context.State.Status is AuthStatus.SignedIn) { context.pending = null; completion.TrySetResult(context.Outcome()); return; }
                }
                var stamp = ++context.attempt;
                context.Publish(AuthStatus.Connecting, null, AuthCode.Success, null);
                if (context.disposed || stamp != context.attempt) return;
                using var leave = PlannedLeave.Begin();
                try { context.adapter.Connect(manual, value => AuthThread.Post(() => Complete(context, stamp, value))); }
                catch (Exception error) { Complete(context, stamp, context.Fault(error, "Connect")); }
                if (completion.Task.IsCompleted) return;
                await Task.WhenAny(completion.Task, context.delay(manual ? ManualLimit : AutomaticLimit));
                if (context.pending == completion) Complete(context, stamp, new(AuthCode.Unavailable, context.NoAnswer("Connect")));

                static void Complete(AuthSession context, long stamp, NativeState native) {
                    if (context.disposed || stamp != context.attempt) return;
                    if (context.pending == null) { _ = context.RefreshAsync(); return; }
                    var completion = context.pending; context.pending = null;
                    var state = context.Apply(native); completion.TrySetResult(context.Outcome(state));
                }
            }
        }

        private void Changed(NativeState native) {
            AuthThread.Post(() => {
                if (disposed || signedOut) return;
                ++attempt;
                var completion = pending; pending = null;
                var state = Apply(native); completion?.TrySetResult(Outcome(state));
            });
        }
        // False when the platform gave no answer. The state then stays as it was.
        internal Task<bool> RefreshAsync() {
            if (disposed || signedOut || State.Status is AuthStatus.NotStarted or AuthStatus.Connecting) return Task.FromResult(true);
            return refreshing ??= Refresh(this);

            static async Task<bool> Refresh(AuthSession context) {
                // Yield once so a synchronous native read cannot leave a completed task cached forever.
                await Task.Yield();
                var stamp = context.attempt;
                if (context.disposed) { context.refreshing = null; return true; }
                try {
                    var read = context.adapter.Refresh().AsTask();
                    if (await Task.WhenAny(read, context.stopped.Task, context.delay(ReadLimit)) != read) return context.disposed;
                    var native = await read;
                    if (!context.disposed && stamp == context.attempt) context.Apply(native);
                } catch (Exception error) { if (!context.disposed && stamp == context.attempt) context.Apply(context.Fault(error, "ReadState")); }
                finally { context.refreshing = null; }
                return true;
            }
        }
        internal async UniTask<Result<AuthState, AuthCode>> ValidateAsync(long generation) {
            bool answered = await RefreshAsync();
            if (disposed || State.Generation != generation) return Failure(AuthCode.StaleSession, "ValidateSession", "The signed-in player changed or the session ended. Use the player from the current AuthSdk.State.");
            if (State.Status is not AuthStatus.SignedIn) return State.Error != null ? Result<AuthState, AuthCode>.Failure(State.Code, State.Error) : Failure(AuthCode.NotStarted, "ValidateSession", "No player is signed in. Call AuthSdk.SignInAsync.");
            return answered ? Result<AuthState, AuthCode>.Success(State, AuthCode.Success) : Result<AuthState, AuthCode>.Failure(AuthCode.Unavailable, NoAnswer("ValidateSession"));
        }
        internal async UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) {
            if (player.Platform != adapter.Platform) return PhotoFailure(AuthCode.InvalidPlayer, new("LoadPhoto", "This player belongs to " + player.Platform + ", but the session is on " + adapter.Platform + "."));
            var valid = await ValidateAsync(player.Generation);
            if (!valid.IsSuccess) return PhotoFailure(valid.Code, valid.Error);
            Result<AuthPhoto, AuthCode> result;
            try {
                var operation = (player.photo != null ? player.photo() : adapter.LoadPhoto(player)).AsTask();
                if (await Task.WhenAny(operation, stopped.Task, delay(PhotoLimit)) != operation) return disposed ? PhotoFailure(AuthCode.StaleSession, new("LoadPhoto", Ended)) : PhotoFailure(AuthCode.Unavailable, NoAnswer("LoadPhoto"));
                result = await operation;
            } catch (Exception error) { var fault = Fault(error, "LoadPhoto"); result = PhotoFailure(fault.code, fault.error); }
            valid = await ValidateAsync(player.Generation);
            return valid.IsSuccess ? result : PhotoFailure(valid.Code, valid.Error);

            static Result<AuthPhoto, AuthCode> PhotoFailure(AuthCode code, ResultError error) => Result<AuthPhoto, AuthCode>.Failure(code, error);
        }
        private AuthState Apply(NativeState native) {
            if (native == null) native = new(AuthCode.Configuration, new("NativeState", "The platform returned no player state. Check the platform setup."));
            else if (native.id != null && string.IsNullOrWhiteSpace(native.id)) native = new(AuthCode.Configuration, new("NativeState", "The platform returned a player without an ID. Check the platform setup."));
            var status = adapter is NotSetUpPlatform ? AuthStatus.LocalOnly : native.code is AuthCode.Configuration ? AuthStatus.Failed : native.id != null ? AuthStatus.SignedIn : AuthStatus.LocalOnly;
            // Only a sign-in that worked counts, so a canceled one does not bring the sign-in sheet back at the next start.
            if (status is AuthStatus.SignedIn && adapter.Choice is not true) adapter.Choice = true;
            var generation = State.Generation;
            if (State.Self?.Id != native.id || (State.Status is AuthStatus.SignedIn && status is not AuthStatus.SignedIn)) generation = AuthSdk.NextGeneration(generation);
            var player = native.id == null ? null : new AuthPlayer(adapter.Platform, native.id, native.name, generation, native.photo);
            return Publish(status, player, native.code, native.error, generation);
        }
        private AuthState Publish(AuthStatus status, AuthPlayer self, AuthCode code, ResultError error, long? generation = null) {
            if (status is not AuthStatus.Connecting) Answered = true;
            if (State.Status == status && State.Platform == adapter.Platform && State.Self?.Id == self?.Id && State.Self?.DisplayName == self?.DisplayName && State.Code == code && Same(State.Error, error)) return State;
            State = new(status, adapter.Platform, self, code, error, generation ?? State.Generation, State.Version + 1);
            var snapshot = State;
            foreach (var observer in observers.ToArray()) observer.Deliver(snapshot);
            return snapshot;

            static bool Same(ResultError a, ResultError b) => a == null || b == null ? a == b : a.Operation == b.Operation && a.Message == b.Message && a.VendorDomain == b.VendorDomain && a.VendorCode == b.VendorCode;
        }
        private Result<AuthState, AuthCode> Outcome(AuthState state = null) { state ??= State; if (disposed || state.Generation != State.Generation) return Failure(AuthCode.StaleSession, "Connect", Ended); return state.Status is AuthStatus.Failed || state.Code is AuthCode.Unsupported ? Result<AuthState, AuthCode>.Failure(state.Code, state.Error) : Result<AuthState, AuthCode>.Success(state, AuthCode.Success); }
        private ResultError NoAnswer(string operation) { return new(operation, "The platform did not answer in time. Check the connection and retry."); }
        private static Result<AuthState, AuthCode> Failure(AuthCode code, string operation, string message) { return Result<AuthState, AuthCode>.Failure(code, new(operation, message)); }
        private NativeState Fault(Exception error, string operation) {
            var message = string.IsNullOrWhiteSpace(error.Message) ? "The " + adapter.Platform + " adapter failed. Check the platform setup." : error.Message;
            return new(AuthCode.Configuration, new(operation, message, vendorCode: error.GetType().FullName, exception: error));
        }
        public void Dispose() {
            if (disposed) return;
            disposed = true; ++attempt; adapter.Changed -= Changed; adapter.Dispose(); stopped.TrySetResult(true);
            pending?.TrySetResult(Failure(AuthCode.StaleSession, "Shutdown", Ended)); pending = null;
            foreach (var observer in observers.ToArray()) observer.Dispose(); observers.Clear();
        }
        private sealed class Observer : IDisposable {
            private readonly Action<AuthState> callback;
            private readonly Action remove;
            private long version = -1;
            internal bool Disposed { get; private set; }
            internal Observer(Action<AuthState> callback, Action remove) { this.callback = callback ?? throw new ArgumentNullException(nameof(callback)); this.remove = remove; }
            internal void Deliver(AuthState value) {
                if (Disposed || value.Version <= version) return;
                version = value.Version;
                try { callback(value); } catch (Exception error) { UnityEngine.Debug.LogException(error); }
            }
            public void Dispose() { Disposed = true; remove(); }
        }
    }
}