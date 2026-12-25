using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Bootstrap;
using RiseOn.Bootstrap.Testing;
using RiseOn.Core;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.TestTools;

namespace RiseOn.Auth.Tests {
    internal sealed class AuthLifecycleTests {
        private Func<IAuthPlatform> factory;
        private Action started;
        private Action<AuthState> subscription;
        [SetUp] public void Setup() { AuthThread.Capture(); AuthSdk.Shutdown(); factory = AuthSdk.editorPlatform; started = AuthSdk.editorStarted; AuthSdk.editorStarted = null; }
        [TearDown] public void Cleanup() { AuthSdk.StateChanged -= subscription; AuthSdk.Shutdown(); AuthSdk.editorPlatform = factory; AuthSdk.editorStarted = started; }
        [UnityTest] public IEnumerator BootDegradesThenExplicitRetrySignsInAndRestartInvalidatesOldPlayer() {
            var fake = new Fake(); AuthSdk.editorPlatform = () => fake;
            var seen = new List<AuthStatus>();
            subscription = value => seen.Add(value.Status); AuthSdk.StateChanged += subscription; subscription(AuthSdk.State);
            var boot = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); fake.Complete(false);
            while (!boot.IsCompleted) yield return null;
            Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.Degraded)); Assert.That(boot.Result.AllowsDependents, Is.True);
            var retry = AuthSdk.SignInAsync().AsTask(); fake.Complete(true); while (!retry.IsCompleted) yield return null;
            var old = AuthSdk.State.Self;
            Assert.That(seen, Is.EqualTo(new[] { AuthStatus.NotStarted, AuthStatus.Connecting, AuthStatus.LocalOnly, AuthStatus.Connecting, AuthStatus.SignedIn }));
            AuthSdk.Shutdown(); var fresh = new Fake(); AuthSdk.editorPlatform = () => fresh;
            var restarted = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); fresh.Complete(true); while (!restarted.IsCompleted) yield return null;
            yield return null;
            Assert.That(AuthSdk.State.Generation, Is.GreaterThan(old.Generation)); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            Assert.That(seen.Count, Is.EqualTo(8), "The caller-owned subscription survives session restart.");
            Assert.That(seen[5], Is.EqualTo(AuthStatus.NotStarted)); Assert.That(seen[6], Is.EqualTo(AuthStatus.Connecting)); Assert.That(seen[7], Is.EqualTo(AuthStatus.SignedIn));
            var photo = old.LoadPhotoAsync().AsTask(); while (!photo.IsCompleted) yield return null;
            Assert.That(photo.Result.Code, Is.EqualTo(AuthCode.StaleSession));
        }
        [UnityTest] public IEnumerator SetupMistakeLetsTheGameGoOnAsGuest() {
            var fake = new Fake(); AuthSdk.editorPlatform = () => fake;
            var boot = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); fake.Fail(new(AuthCode.Configuration, new("Connect", "Game Center does not recognize this app.")));
            while (!boot.IsCompleted) yield return null;
            Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.Failed));
            Assert.That(boot.Result.Failure.CanRetry, Is.True);
            using var run = new BootHarness(new AuthBootStep()); run.Start();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("does not recognize this app"));
            for (var i = 0; i < 100 && fake.connects < 2; i++) { run.Tick(); yield return null; }
            fake.Fail(new(AuthCode.Configuration, new("Connect", "Game Center does not recognize this app.")));
            for (var i = 0; i < 100 && run.Snapshot.State is not BootRunState.Completed; i++) { run.Tick(); yield return null; }
            var result = run.Snapshot.Steps.Single().Result;
            Assert.That(result.Outcome, Is.EqualTo(BootOutcome.Degraded)); Assert.That(result.AllowsDependents, Is.True);
            Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.Failed)); Assert.That(AuthSdk.State.Code, Is.EqualTo(AuthCode.Configuration));
        }
        [UnityTest] public IEnumerator ManualConnectBeforeBootWaitsForBootWithoutCreatingNativeAdapter() {
            var created = false; AuthSdk.editorPlatform = () => { created = true; return new Fake(); };
            using var cancellation = new CancellationTokenSource();
            var connect = AuthSdk.SignInAsync(cancellation.Token).AsTask(); yield return null;
            Assert.That(connect.IsCompleted, Is.False); Assert.That(created, Is.False);
            cancellation.Cancel(); while (!connect.IsCompleted) yield return null;
            Assert.That(connect.Exception?.GetBaseException(), Is.InstanceOf<System.OperationCanceledException>()); Assert.That(created, Is.False);
        }
        [UnityTest] public IEnumerator CanceledBootBeforeStartupDoesNotReportUnsupported() {
            var created = false; AuthSdk.editorPlatform = () => { created = true; return new Fake(); };
            using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
            var boot = AuthSdk.Boot.ExecuteAsync(null, cancellation.Token).AsTask(); while (!boot.IsCompleted) yield return null;
            Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.Canceled)); Assert.That(created, Is.False);
        }
        [UnityTest] public IEnumerator BootSuccessAndCancellationDoNotCancelNativeOperation() {
            var fake = new Fake(); AuthSdk.editorPlatform = () => fake;
            using var cancellation = new CancellationTokenSource();
            var boot = AuthSdk.Boot.ExecuteAsync(null, cancellation.Token).AsTask(); cancellation.Cancel(); while (!boot.IsCompleted) yield return null;
            Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.Canceled)); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.Connecting));
            fake.Complete(true); yield return null; Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            var connected = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); while (!connected.IsCompleted) yield return null;
            Assert.That(connected.Result.Outcome, Is.EqualTo(BootOutcome.Succeeded)); Assert.That(fake.connects, Is.EqualTo(1));
        }

#if UNITY_EDITOR
        [UnityTest] public IEnumerator RealEditorSimulationCreatesToolkitOverlayAndClosesItsResources() {
            var settings = RiseOn.Auth.Editor.AuthSimulationSettings.instance;
            var before = UnityEditor.EditorJsonUtility.ToJson(settings);
            try {
                // The second round starts signed out, as the first one left the device.
                foreach (var signedOut in new[] { false, true }) {
                    settings.scenario = RiseOn.Auth.Editor.AuthScenario.Success;
                    if (!signedOut) settings.SignIn(settings.accounts[0]);
                    RiseOn.Auth.Editor.AuthSimulation.Install();
                    var connect = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask();
                    while (!connect.IsCompleted) yield return null;
                    Assert.That(AuthSdk.State.Status, Is.EqualTo(signedOut ? AuthStatus.LocalOnly : AuthStatus.SignedIn));
                    Assert.That(AuthSdk.State.Platform, Is.EqualTo(RiseOn.Auth.Editor.AuthSimulation.Platform));
                    if (signedOut) {
                        var asked = AuthSdk.SignInAsync().AsTask(); while (!asked.IsCompleted) yield return null;
                        Assert.That(AuthSdk.State.Self.Id, Is.EqualTo(settings.accounts[0].id));
                    }
                    var overlay = GameObject.Find("Social simulation dock (Editor only)");
                    Assert.That(overlay, Is.Not.Null); Assert.That(overlay.GetComponent<UnityEngine.UIElements.UIDocument>(), Is.Not.Null);
                    var generation = AuthSdk.State.Generation;
                    RiseOn.Auth.Editor.AuthSimulation.Current.Switch(); Assert.That(AuthSdk.State.Generation, Is.GreaterThan(generation));
                    settings.SignOut(); Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.LocalOnly));
                    AuthSdk.Shutdown(); yield return new WaitForSecondsRealtime(.3f);
                    var remaining = GameObject.Find("Social simulation dock (Editor only)");
                    Assert.That(remaining == null || !remaining.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Exists(button => button.text is "Auth"), Is.True);
                }
            } finally { UnityEditor.EditorJsonUtility.FromJsonOverwrite(before, settings); settings.Store(); }
        }
#endif
        [UnityTest] public IEnumerator UnsupportedAdapterKeepsBootNotApplicableAndRetriesUnsupported() {
            var created = 0; AuthSdk.editorPlatform = () => { created++; return new UnsupportedPlatform(); };
            for (var attempt = 0; attempt < 2; attempt++) {
                var boot = AuthSdk.Boot.ExecuteAsync(null, CancellationToken.None).AsTask(); while (!boot.IsCompleted) yield return null;
                Assert.That(boot.Result.Outcome, Is.EqualTo(BootOutcome.NotApplicable));
                var retry = AuthSdk.SignInAsync().AsTask(); while (!retry.IsCompleted) yield return null;
                Assert.That(retry.Result.Code, Is.EqualTo(AuthCode.Unsupported));
                Assert.That(AuthSdk.State.Platform, Is.EqualTo(AuthPlatform.Unsupported));
            }
            Assert.That(created, Is.EqualTo(1), "Retry must reuse the unsupported adapter without creating a native adapter.");
        }
#if UNITY_EDITOR
        [UnityTest] public IEnumerator RaisedDockSurvivesTabChangesNewEntriesAndSelectedTabDisposalUntilClosed() {
            using var keeper = RiseOn.Auth.Editor.SocialSimulationDock.Open("Keeper test", 30000);
            var first = RiseOn.Auth.Editor.SocialSimulationDock.Open("First test", 30001);
            var second = RiseOn.Auth.Editor.SocialSimulationDock.Open("Second test", 30002);
            RiseOn.Auth.Editor.SocialSimulationDock third = null;
            try {
                var document = GameObject.Find("Social simulation dock (Editor only)").GetComponent<UIDocument>();
                Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(30002));
                var button = document.rootVisualElement.Query<Button>().ToList().Find(value => value.text is "Bring controls forward");
                using (var click = NavigationSubmitEvent.GetPooled()) { click.target = button; button.SendEvent(click); }
                Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(32767));
                first.Activate(); Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(32767));
                Assert.That(first.Root.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(second.Root.style.display.value, Is.EqualTo(DisplayStyle.None));
                third = RiseOn.Auth.Editor.SocialSimulationDock.Open("Third test", 30003);
                Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(32767));
                third.Dispose(); third = null;
                Assert.That(document.panelSettings.sortingOrder, Is.EqualTo(32767));
            } finally { third?.Dispose(); second.Dispose(); first.Dispose(); }
            var kept = GameObject.Find("Social simulation dock (Editor only)").GetComponent<UIDocument>();
            Assert.That(keeper.Root.panel, Is.Not.Null);
            keeper.Activate(); Assert.That(keeper.Root.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(kept.panelSettings.sortingOrder, Is.EqualTo(32767));
            Assert.That(first.Root.parent, Is.Null); Assert.That(second.Root.parent, Is.Null);
            using (var reopened = RiseOn.Auth.Editor.SocialSimulationDock.Open("Reopened test", 30004)) {
                Assert.That(GameObject.Find("Social simulation dock (Editor only)").GetComponent<UIDocument>().panelSettings.sortingOrder, Is.EqualTo(32767), "The owned keeper keeps the raised dock alive while another tab is reopened.");
            }
            yield return null;
        }
#endif
        private sealed class Fake : IAuthPlatform {
            private NativeState native = new(); private Action<NativeState> pending;
            internal int connects;
            public AuthPlatform Platform => AuthPlatform.Android;
            public event Action<NativeState> Changed { add {} remove {} }
            public bool? Choice { get; set; }
            public void Connect(bool manual, Action<NativeState> callback) { ++connects; pending = callback; }
            internal void Complete(bool signedIn) { native = signedIn ? new("test-self") : new(AuthCode.Canceled, new("Connect", "test cancellation")); pending(native); }
            internal void Fail(NativeState state) { native = state; pending(native); }
            public NativeState Read() { return native; }
            public UniTask<NativeState> Refresh() { return UniTask.FromResult(native); }
            public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }
            public void Dispose() {}
        }
    }
}