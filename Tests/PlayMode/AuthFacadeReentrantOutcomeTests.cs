using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrap;
using RiseOn.Core;

namespace RiseOn.Auth.Tests {
    internal sealed class AuthFacadeReentrantOutcomeTests {
        private Func<IAuthPlatform> factory;
        private Action started, stopped;
        private Action<AuthState> subscription;
        [SetUp] public void Setup() {
            Assert.That(SynchronizationContext.Current?.GetType().FullName, Is.EqualTo("UnityEngine.UnitySynchronizationContext"));
            AuthThread.Capture(); factory = AuthSdk.editorPlatform; started = AuthSdk.editorStarted; stopped = AuthSdk.editorStopped;
            AuthSdk.editorStarted = null; AuthSdk.editorStopped = null; AuthSdk.Shutdown();
        }
        [TearDown] public void Cleanup() {
            AuthSdk.StateChanged -= subscription; AuthSdk.Shutdown(); AuthSdk.editorPlatform = factory; AuthSdk.editorStarted = started; AuthSdk.editorStopped = stopped;
        }
        [Test] public void FacadeRejectsReentrantRetirement(
            [Values(false, true)] bool boot, [Values(false, true)] bool changed,
            [Values("shutdown", "replacement", "signout", "account")] string transition) {
            var platform = new FakePlatform(); AuthSdk.editorPlatform = () => platform;
            if (!boot) {
                var initialize = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); platform.Complete(new());
                Assert.That(initialize.IsCompleted, Is.True); Assert.That(initialize.Result.Outcome, Is.EqualTo(BootOutcome.Degraded));
            }
            var callbacks = 0; Task<BootResult> replacement = null;
            subscription = state => {
                if (state.Self?.Id != "a" || callbacks != 0) return;
                ++callbacks;
                if (transition is "shutdown" or "replacement") {
                    AuthSdk.Shutdown();
                    if (transition == "replacement") {
                        var next = new FakePlatform(); AuthSdk.editorPlatform = () => next;
                        replacement = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); next.Complete(new("new"));
                    }
                } else platform.Emit(transition == "signout" ? new NativeState() : new NativeState("b"));
            };
            AuthSdk.StateChanged += subscription;
            var bootCall = boot ? AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask() : null;
            var connectCall = boot ? null : AuthSdk.SignInAsync().AsTask();
            if (changed) platform.Emit(new("a")); else platform.Complete(new("a"));
            Assert.That(callbacks, Is.EqualTo(1));
            if (boot) {
                Assert.That(bootCall.IsCompleted, Is.True);
                TestContext.WriteLine($"boot={boot};changed={changed};transition={transition};outcome={bootCall.Result.Outcome}");
                Assert.That(bootCall.Result.Outcome, Is.EqualTo(BootOutcome.Failed));
            } else {
                Assert.That(connectCall.IsCompleted, Is.True);
                TestContext.WriteLine($"boot={boot};changed={changed};transition={transition};success={connectCall.Result.IsSuccess};code={connectCall.Result.Code}");
                Assert.That(connectCall.Result.IsSuccess, Is.False); Assert.That(connectCall.Result.Code, Is.EqualTo(AuthCode.StaleSession));
                Assert.That(connectCall.Result.TryGetValue(out var returned), Is.False); Assert.That(returned, Is.Null);
            }
            if (transition == "replacement") {
                Assert.That(replacement.IsCompleted, Is.True); Assert.That(replacement.Result.Outcome, Is.EqualTo(BootOutcome.Succeeded));
                Assert.That(AuthSdk.State.Self.Id, Is.EqualTo("new"));
            } else if (transition == "shutdown") Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.NotStarted));
            else Assert.That(AuthSdk.State.Self?.Id, Is.EqualTo(transition == "signout" ? null : "b"));
        }
        private sealed class FakePlatform : IAuthPlatform {
            private Action<NativeState> changed;
            private Action<NativeState> pending;
            private NativeState state = new();
            public AuthPlatform Platform => AuthPlatform.Android;
            public event Action<NativeState> Changed { add { changed += value; } remove { changed -= value; } }
            public bool? Choice { get; set; }
            public void Connect(bool manual, Action<NativeState> completed) { pending = completed; }
            internal void Complete(NativeState value) { state = value; pending(value); }
            internal void Emit(NativeState value) { state = value; changed?.Invoke(value); }
            public NativeState Read() { return state; }
            public UniTask<NativeState> Refresh() { return UniTask.FromResult(state); }
            public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { throw new InvalidOperationException("No real SDK calls in lifecycle regressions."); }
            public void Dispose() { }
        }
    }
}