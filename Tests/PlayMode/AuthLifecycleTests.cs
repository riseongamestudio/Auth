using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrapper;
using UnityEngine;
using UnityEngine.TestTools;

namespace RiseOn.Auth.Tests {
    internal sealed class AuthLifecycleTests {
        private Func<IAuthPlatform> factory;
        private Action started;
        [SetUp] public void Setup() { AuthThread.Capture(); AuthSdk.Shutdown(); factory = AuthSdk.editorPlatform; started = AuthSdk.editorStarted; AuthSdk.editorStarted = null; }
        [TearDown] public void Cleanup() { AuthSdk.Shutdown(); AuthSdk.editorPlatform = factory; AuthSdk.editorStarted = started; }
        [UnityTest] public IEnumerator BootDegradesThenExplicitRetrySignsInAndRestartInvalidatesOldPlayer() {
            var fake = new Fake(); AuthSdk.editorPlatform = () => fake;
            var seen = new List<AuthStatus>(); using var subscription = AuthSdk.ObserveState(value => seen.Add(value.Status));
            var boot = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None); fake.Complete(false);
            while (!boot.IsCompleted) yield return null;
            Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.Degraded)); Assert.That(boot.Result.AllowsDependents, Is.True);
            var retry = AuthSdk.ConnectAsync(); fake.Complete(true); while (!retry.IsCompleted) yield return null;
            var old = AuthSdk.State.Self;
            Assert.That(seen, Is.EqualTo(new[] { AuthStatus.NotStarted, AuthStatus.Connecting, AuthStatus.LocalOnly, AuthStatus.Connecting, AuthStatus.SignedIn }));
            AuthSdk.Shutdown(); var fresh = new Fake(); AuthSdk.editorPlatform = () => fresh;
            var restarted = AuthSdk.ConnectAsync(); fresh.Complete(true); while (!restarted.IsCompleted) yield return null;
            yield return null;
            Assert.That(AuthSdk.State.Generation, Is.GreaterThan(old.Generation)); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            var photo = old.LoadPhotoAsync(); while (!photo.IsCompleted) yield return null;
            Assert.That(photo.Result.Error.Code, Is.EqualTo(AuthCode.StaleSession));
        }
        [UnityTest] public IEnumerator BootSuccessAndCancellationDoNotCancelNativeOperation() {
            var fake = new Fake(); AuthSdk.editorPlatform = () => fake;
            using var cancellation = new CancellationTokenSource();
            var boot = AuthSdk.Boot.ExecuteAsync(null, cancellation.Token); cancellation.Cancel(); while (!boot.IsCompleted) yield return null;
            Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.Canceled)); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.Connecting));
            fake.Complete(true); yield return null; Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            var connected = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None); while (!connected.IsCompleted) yield return null;
            Assert.That(connected.Result.Outcome, Is.EqualTo(BootOutcome.Succeeded)); Assert.That(fake.connects, Is.EqualTo(1));
        }

#if UNITY_EDITOR
        [UnityTest] public IEnumerator RealEditorSimulationCreatesToolkitOverlayAndClosesItsResources() {
            var settings = RiseOn.Auth.Editor.AuthSimulationSettings.instance;
            var oldScenario = settings.scenario; var oldPlatform = settings.platform;
            try {
                foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                    settings.platform = platform; settings.scenario = RiseOn.Auth.Editor.AuthScenario.Success;
                    RiseOn.Auth.Editor.AuthSimulation.Install();
                    var connect = AuthSdk.ConnectAsync();
                    while (!connect.IsCompleted) yield return null;
                    Assert.That(connect.Result.Value.Status, Is.EqualTo(AuthStatus.SignedIn));
                    Assert.That(connect.Result.Value.Platform, Is.EqualTo(platform));
                    var overlay = GameObject.Find("Auth simulation (Editor only)");
                    Assert.That(overlay, Is.Not.Null); Assert.That(overlay.GetComponent<UnityEngine.UIElements.UIDocument>(), Is.Not.Null);
                    var generation = AuthSdk.State.Generation;
                    RiseOn.Auth.Editor.AuthSimulation.Current.Switch(); Assert.That(AuthSdk.State.Generation, Is.GreaterThan(generation));
                    RiseOn.Auth.Editor.AuthSimulation.Current.Lose(); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.LocalOnly));
                    AuthSdk.Shutdown(); yield return new WaitForSecondsRealtime(.3f);
                    Assert.That(GameObject.Find("Auth simulation (Editor only)"), Is.Null);
                }
            } finally { settings.scenario = oldScenario; settings.platform = oldPlatform; }
        }
#endif
        private sealed class Fake : IAuthPlatform {
            private NativeState native = new(); private Action<NativeState> pending;
            internal int connects;
            public AuthPlatform Platform => AuthPlatform.Android;
            public event Action<NativeState> Changed { add {} remove {} }
            public void Connect(bool manual, Action<NativeState> callback) { ++connects; pending = callback; }
            internal void Complete(bool signedIn) { native = signedIn ? new("test-self") : new(error: new(AuthCode.Canceled,"Connect",Platform,"test cancellation")); pending(native); }
            public NativeState Read() { return native; }
            public Task<NativeState> Refresh() { return Task.FromResult(native); }
            public Task<Result<AuthPhoto>> LoadPhoto(AuthPlayer player) { return Task.FromResult(Result<AuthPhoto>.Success(null)); }
            public void Dispose() {}
        }
    }
}