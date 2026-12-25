using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

using RiseOn.Core;

namespace RiseOn.Auth.Tests {
    internal sealed class AuthReentrantOutcomeTests {
        private readonly List<AuthSession> sessions = new();
        [SetUp] public void Setup() {
            Assert.That(SynchronizationContext.Current?.GetType().FullName, Is.EqualTo("UnityEngine.UnitySynchronizationContext"));
            AuthThread.Capture();
        }
        [TearDown] public void Cleanup() { foreach (var session in sessions) session.Dispose(); sessions.Clear(); }
        private AuthSession Create(out FakePlatform platform) { platform = new FakePlatform(); var session = new AuthSession(platform); sessions.Add(session); return session; }
        [TestCase(false, "shutdown")] [TestCase(false, "replacement")] [TestCase(false, "signout")] [TestCase(false, "account")] [TestCase(false, "roundtrip")]
        [TestCase(true, "shutdown")] [TestCase(true, "replacement")] [TestCase(true, "signout")] [TestCase(true, "account")] [TestCase(true, "roundtrip")]
        public void DetachedConnectRejectsReentrantRetirement(bool changed, string transition) {
            var session = Create(out var platform); AuthSession replacement = null;
            Task<Result<AuthState, AuthCode>> replacementCall = null; var callbacks = 0; var retiredGeneration = -1L;
            using var subscription = session.Observe(state => {
                if (state.Self?.Id != "a" || callbacks != 0) return;
                ++callbacks; retiredGeneration = state.Generation;
                if (transition is "shutdown" or "replacement") {
                    session.Dispose();
                    if (transition == "replacement") {
                        replacement = Create(out var next); replacementCall = replacement.Connect(false); next.Complete(new("new"));
                    }
                } else {
                    platform.Emit(transition == "signout" ? new NativeState() : new NativeState("b"));
                    if (transition == "roundtrip") platform.Emit(new("a"));
                }
            });
            var call = session.Connect(false); var oldCallback = platform.pending;
            if (changed) platform.Emit(new("a")); else platform.Complete(new("a"));
            Assert.That(callbacks, Is.EqualTo(1));
            Assert.That(call.IsCompleted, Is.True, "The detached caller must terminate synchronously.");
            var result = call.GetAwaiter().GetResult();
            TestContext.WriteLine($"changed={changed};transition={transition};success={result.IsSuccess};code={result.Code};returned={(result.IsSuccess ? result.Value.Self?.Id : null)};generation={retiredGeneration};current={session.State.Generation}");
            Assert.That(result.IsSuccess, Is.False, "An observer retired the published authorization before Connect returned.");
            Assert.That(result.Code, Is.EqualTo(AuthCode.StaleSession));
            Assert.That(result.TryGetValue(out var returned), Is.False); Assert.That(returned, Is.Null);
            if (transition is "shutdown" or "replacement") {
                Assert.That(platform.listeners, Is.Zero); Assert.That(platform.disposed, Is.True);
                var stopped = session.State; oldCallback(new("late")); Assert.That(session.State, Is.SameAs(stopped));
                if (replacement != null) {
                    Assert.That(replacementCall.IsCompleted, Is.True); Assert.That(replacementCall.Result.Value.Self.Id, Is.EqualTo("new"));
                    Assert.That(replacement.State.Self.Id, Is.EqualTo("new"));
                }
            } else {
                Assert.That(session.State.Generation, Is.GreaterThan(retiredGeneration));
                Assert.That(session.State.Self?.Id, Is.EqualTo(transition == "signout" ? null : transition == "roundtrip" ? "a" : "b"));
            }
        }
        [TestCase(false)] [TestCase(true)] public void SameGenerationRetryKeepsLocalOnlyOutcome(bool changed) {
            var session = Create(out var platform); Task<Result<AuthState, AuthCode>> retry = null;
            using var subscription = session.Observe(state => { if (state.Status == AuthStatus.LocalOnly) retry = session.Connect(true); });
            var call = session.Connect(false); var error = new ResultError("Connect", "canceled");
            if (changed) platform.Emit(new(AuthCode.Canceled, error)); else platform.Complete(new(AuthCode.Canceled, error));
            Assert.That(call.IsCompleted, Is.True); Assert.That(call.Result.IsSuccess, Is.True);
            Assert.That(call.Result.Value.Status, Is.EqualTo(AuthStatus.LocalOnly)); Assert.That(call.Result.Value.Error, Is.SameAs(error)); Assert.That(call.Result.Value.Code, Is.EqualTo(AuthCode.Canceled));
            Assert.That(session.State.Status, Is.EqualTo(AuthStatus.Connecting)); Assert.That(platform.connects, Is.EqualTo(2));
            Assert.That(retry.IsCompleted, Is.False); Assert.That(platform.manual, Is.True);
            Assert.That(call.Result.Value.Generation, Is.EqualTo(session.State.Generation));
        }
        [TestCase(false)] [TestCase(true)] public void OrdinaryConnectStillReturnsCurrentPlayer(bool changed) {
            var session = Create(out var platform); var call = session.Connect(false);
            if (changed) platform.Emit(new("a")); else platform.Complete(new("a"));
            Assert.That(call.IsCompleted, Is.True); Assert.That(call.Result.IsSuccess, Is.True);
            Assert.That(call.Result.Value, Is.SameAs(session.State)); Assert.That(call.Result.Value.Self.Id, Is.EqualTo("a"));
            Assert.That(platform.connects, Is.EqualTo(1));
        }
        [TestCase(false)] [TestCase(true)] public void SameIdentityProfileUpdateDoesNotRetireAuthorization(bool changed) {
            var session = Create(out var platform); var notifications = 0;
            using var subscription = session.Observe(state => { if (state.Self?.Id == "a" && notifications++ == 0) platform.Emit(new("a", "updated")); });
            var call = session.Connect(false);
            if (changed) platform.Emit(new("a", "original")); else platform.Complete(new("a", "original"));
            Assert.That(call.IsCompleted, Is.True); Assert.That(call.Result.IsSuccess, Is.True);
            Assert.That(call.Result.Value.Generation, Is.EqualTo(session.State.Generation));
            Assert.That(call.Result.Value.Self.Id, Is.EqualTo(session.State.Self.Id));
            Assert.That(session.State.Self.DisplayName, Is.EqualTo("updated"));
        }
        [Test] public void ConnectingObserverStopsBeforeNativeDispatch() {
            var session = Create(out var platform);
            using var subscription = session.Observe(state => { if (state.Status == AuthStatus.Connecting) session.Dispose(); });
            var call = session.Connect(false);
            Assert.That(call.IsCompleted, Is.True); Assert.That(call.Result.Code, Is.EqualTo(AuthCode.StaleSession));
            Assert.That(platform.connects, Is.Zero); Assert.That(platform.listeners, Is.Zero);
        }
        private sealed class FakePlatform : IAuthPlatform {
            private Action<NativeState> changed;
            internal Action<NativeState> pending;
            private NativeState state = new();
            internal int connects;
            internal bool disposed, manual;
            internal int listeners => changed?.GetInvocationList().Length ?? 0;
            public AuthPlatform Platform => AuthPlatform.Android;
            public event Action<NativeState> Changed { add { changed += value; } remove { changed -= value; } }
            public bool? Choice { get; set; }
            public void Connect(bool manual, Action<NativeState> completed) { ++connects; this.manual = manual; pending = completed; }
            internal void Complete(NativeState value) { state = value; pending(value); }
            internal void Emit(NativeState value) { state = value; changed?.Invoke(value); }
            public NativeState Read() { return state; }
            public UniTask<NativeState> Refresh() { return UniTask.FromResult(state); }
            public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { throw new InvalidOperationException("Photo SDK calls are outside these regressions."); }
            public void Dispose() { disposed = true; }
        }
    }
}