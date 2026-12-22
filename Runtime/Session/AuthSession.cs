using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal sealed class AuthSession : IDisposable {
        // The platforms promise no answer: GameKit may never call back after the player dismissed its sheet.
        // A manual sign-in gets longer because the player may be typing a password. An answer that comes later still counts.
        internal const int AutomaticLimit = 10000, ManualLimit = 60000, ReadLimit = 10000, PhotoLimit = 30000;
        private readonly Func<int, Task> delay;
        private readonly IAuthPlatform adapter;
        private readonly List<Observer> observers = new();
        private readonly TaskCompletionSource<bool> stopped = new();
        private TaskCompletionSource<AuthResult<AuthState>> pending;
        private Task<bool> refreshing;
        private long attempt;
        private bool disposed, pendingManual;
        internal AuthState State { get; private set; }
        internal AuthSession(IAuthPlatform adapter, long generation = 0, Func<int, Task> delay = null) {
            this.adapter = adapter; this.delay = delay ?? Task.Delay; State = AuthState.Initial(generation);
            adapter.Changed += Changed;
        }
        internal IDisposable Observe(Action<AuthState> callback) {
            var observer = new Observer(callback, () => observers.RemoveAll(item => item.Disposed));
            observers.Add(observer); observer.Deliver(State); return observer;
        }
        internal Task<AuthResult<AuthState>> Connect(bool manual) {
            if (disposed) return Task.FromResult(AuthResult<AuthState>.Failure(Error(AuthCode.StaleSession, "Connect")));
            if (pending != null) return manual && !pendingManual ? AfterAutomatic(this, pending.Task) : pending.Task;
            pendingManual = manual;
            var completion = new TaskCompletionSource<AuthResult<AuthState>>();
            pending = completion;
            _ = Start(this, manual, completion);
            return completion.Task;

            // The player asked for the sign-in sheet; an automatic attempt that fails quietly is not the answer to that.
            static async Task<AuthResult<AuthState>> AfterAutomatic(AuthSession context, Task<AuthResult<AuthState>> automatic) {
                var result = await automatic;
                return context.disposed || context.State.Status is AuthStatus.SignedIn ? result : await context.Connect(true);
            }
            static async Task Start(AuthSession context, bool manual, TaskCompletionSource<AuthResult<AuthState>> completion) {
                if (context.State.Status is AuthStatus.SignedIn) {
                    await context.RefreshAsync();
                    if (context.disposed || context.pending != completion) return;
                    if (context.State.Status is AuthStatus.SignedIn) { context.pending = null; completion.TrySetResult(context.Outcome()); return; }
                }
                var stamp = ++context.attempt;
                context.Publish(AuthStatus.Connecting, null, null);
                if (context.disposed || stamp != context.attempt) return;
                using var leave = PlannedLeave.Begin();
                try { context.adapter.Connect(manual, value => AuthThread.Post(() => Complete(context, stamp, value))); }
                catch (Exception error) { Complete(context, stamp, context.Fault(error, "Connect")); }
                if (completion.Task.IsCompleted) return;
                await Task.WhenAny(completion.Task, context.delay(manual ? ManualLimit : AutomaticLimit));
                if (context.pending == completion) Complete(context, stamp, new(error: context.NoAnswer("Connect")));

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
                if (disposed) return;
                ++attempt;
                var completion = pending; pending = null;
                var state = Apply(native); completion?.TrySetResult(Outcome(state));
            });
        }
        // False when the platform gave no answer. The state then stays as it was.
        internal Task<bool> RefreshAsync() {
            if (disposed || State.Status is AuthStatus.NotStarted or AuthStatus.Connecting) return Task.FromResult(true);
            return refreshing ??= Refresh(this);

            static async Task<bool> Refresh(AuthSession context) {
                // Yield once so a synchronous native read cannot leave a completed task cached forever.
                await Task.Yield();
                var stamp = context.attempt;
                if (context.disposed) { context.refreshing = null; return true; }
                try {
                    var read = context.adapter.Refresh();
                    if (await Task.WhenAny(read, context.stopped.Task, context.delay(ReadLimit)) != read) return context.disposed;
                    var native = await read;
                    if (!context.disposed && stamp == context.attempt) context.Apply(native);
                } catch (Exception error) { if (!context.disposed && stamp == context.attempt) context.Apply(context.Fault(error, "ReadState")); }
                finally { context.refreshing = null; }
                return true;
            }
        }
        internal async Task<AuthResult<AuthState>> ValidateAsync(long generation) {
            bool answered = await RefreshAsync();
            if (disposed || State.Generation != generation) return AuthResult<AuthState>.Failure(Error(AuthCode.StaleSession, "ValidateSession"));
            if (State.Status is not AuthStatus.SignedIn) return AuthResult<AuthState>.Failure(State.Error ?? Error(AuthCode.NotStarted, "ValidateSession"));
            return answered ? AuthResult<AuthState>.Success(State) : AuthResult<AuthState>.Failure(NoAnswer("ValidateSession"));
        }
        internal async Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player) {
            if (player.Platform != adapter.Platform) return AuthResult<AuthPhoto>.Failure(Error(AuthCode.InvalidPlayer, "LoadPhoto"));
            var valid = await ValidateAsync(player.Generation);
            if (!valid.Succeeded) return AuthResult<AuthPhoto>.Failure(valid.Error);
            AuthResult<AuthPhoto> result;
            try {
                var operation = player.photo != null ? player.photo() : adapter.LoadPhoto(player);
                if (await Task.WhenAny(operation, stopped.Task, delay(PhotoLimit)) != operation) return AuthResult<AuthPhoto>.Failure(disposed ? Error(AuthCode.StaleSession, "LoadPhoto") : NoAnswer("LoadPhoto"));
                result = await operation;
            } catch (Exception error) { result = AuthResult<AuthPhoto>.Failure(Fault(error, "LoadPhoto").error); }
            valid = await ValidateAsync(player.Generation);
            return valid.Succeeded ? result : AuthResult<AuthPhoto>.Failure(valid.Error);
        }
        private AuthState Apply(NativeState native) {
            if (native == null || (native.id != null && string.IsNullOrWhiteSpace(native.id))) native = new(error: Error(AuthCode.Configuration, "NativeState"));
            var status = adapter is NotSetUpPlatform ? AuthStatus.LocalOnly : native.error?.Code is AuthCode.Configuration ? AuthStatus.Failed : native.id != null ? AuthStatus.SignedIn : AuthStatus.LocalOnly;
            var generation = State.Generation;
            if (State.Self?.Id != native.id || (State.Status is AuthStatus.SignedIn && status is not AuthStatus.SignedIn)) generation = AuthSdk.NextGeneration(generation);
            var player = native.id == null ? null : new AuthPlayer(adapter.Platform, native.id, native.name, generation, native.photo);
            return Publish(status, player, native.error, generation);
        }
        private AuthState Publish(AuthStatus status, AuthPlayer self, AuthError error, long? generation = null) {
            if (State.Status == status && State.Platform == adapter.Platform && State.Self?.Id == self?.Id && State.Self?.DisplayName == self?.DisplayName && (State.Error == null ? error == null : State.Error.Same(error))) return State;
            State = new(status, adapter.Platform, self, error, generation ?? State.Generation, State.Version + 1);
            var snapshot = State;
            foreach (var observer in observers.ToArray()) observer.Deliver(snapshot);
            return snapshot;
        }
        private AuthResult<AuthState> Outcome(AuthState state = null) { state ??= State; if (disposed || state.Generation != State.Generation) return AuthResult<AuthState>.Failure(Error(AuthCode.StaleSession, "Connect")); return state.Status is AuthStatus.Failed || state.Error?.Code is AuthCode.Unsupported ? AuthResult<AuthState>.Failure(state.Error) : AuthResult<AuthState>.Success(state); }
        private AuthError NoAnswer(string operation) { return new(AuthCode.Unavailable, operation, adapter.Platform, "The platform did not answer in time."); }
        private AuthError Error(AuthCode code, string operation) { return new(code, operation, adapter.Platform, code.ToString()); }
        private NativeState Fault(Exception error, string operation) { return new(error: new(AuthCode.Configuration, operation, adapter.Platform, error.Message, error.GetType().FullName)); }
        public void Dispose() {
            if (disposed) return;
            disposed = true; ++attempt; adapter.Changed -= Changed; adapter.Dispose(); stopped.TrySetResult(true);
            pending?.TrySetResult(AuthResult<AuthState>.Failure(Error(AuthCode.StaleSession, "Shutdown"))); pending = null;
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