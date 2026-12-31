using System;
using System.Collections;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Auth.Editor;
using UnityEditor;
using UnityEngine.TestTools;

namespace RiseOn.Auth.Tests {
    internal sealed class SignInDecisionTests {
        private string snapshot;
        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;
        [SetUp] public void Setup() {
            snapshot = EditorJsonUtility.ToJson(Device);
            Device.accounts = new() { new("first", "First player"), new("second", "Second player") };
            Device.signedIn = "";
        }
        [TearDown] public void Cleanup() { EditorJsonUtility.FromJsonOverwrite(snapshot, Device); Device.Store(); }

        [UnityTest] public IEnumerator ManualSignInWaitsForTheChosenAccount() {
            foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                Device.signedIn = "";
                var decision = new UniTaskCompletionSource<SimulatedAccount>();
                var asked = false;
                NativeState result = null;
                using var adapter = new SimulationPlatform(platform, AuthScenario.Success) { choose = () => { asked = true; return decision.Task; } };
                adapter.Connect(true, value => result = value);
                yield return Wait(() => asked);
                Assert.That(result, Is.Null);
                decision.TrySetResult(Device.accounts[1]);
                yield return Wait(() => result != null);
                Assert.That(result?.id, Is.EqualTo("second"));
                Assert.That(Device.SignedIn, Is.SameAs(Device.accounts[1]));
            }
        }

        [UnityTest] public IEnumerator ClosingSignInReturnsCanceledWithoutSigningIn() {
            foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                NativeState result = null;
                using var adapter = new SimulationPlatform(platform, AuthScenario.Success) { choose = () => UniTask.FromResult<SimulatedAccount>(null) };
                adapter.Connect(true, value => result = value);
                yield return Wait(() => result != null);
                Assert.That(result?.code, Is.EqualTo(AuthCode.Canceled));
                Assert.That(Device.SignedIn, Is.Null);
            }
        }

        [UnityTest] public IEnumerator EmptyDeviceCanAddAnAccountBeforeAnswering() {
            foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                Device.accounts.Clear(); Device.signedIn = "";
                var decision = new UniTaskCompletionSource<SimulatedAccount>();
                var asked = false;
                NativeState result = null;
                using var adapter = new SimulationPlatform(platform, AuthScenario.Success) { choose = () => { asked = true; return decision.Task; } };
                adapter.Connect(true, value => result = value);
                yield return Wait(() => asked);
                Assert.That(result, Is.Null);
                var added = Device.Add();
                decision.TrySetResult(added);
                yield return Wait(() => result != null);
                Assert.That(result?.id, Is.EqualTo(added.id));
                Assert.That(Device.SignedIn, Is.SameAs(added));
            }
        }

        [UnityTest] public IEnumerator AutomaticSignInNeverAsksForAnAccount() {
            foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                NativeState result = null;
                using var adapter = new SimulationPlatform(platform, AuthScenario.Success) { choose = UnexpectedChoice };
                adapter.Connect(false, value => result = value);
                yield return Wait(() => result != null);
                Assert.That(result?.code, Is.EqualTo(AuthCode.AuthenticationFailed));
                Assert.That(Device.SignedIn, Is.Null);
            }
        }

        [UnityTest] public IEnumerator ManualSignInUsesTheDeviceAccountWithoutASheet() {
            Device.signedIn = "second";
            foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                NativeState result = null;
                using var adapter = new SimulationPlatform(platform, AuthScenario.Success) { choose = UnexpectedChoice };
                adapter.Connect(true, value => result = value);
                yield return Wait(() => result != null);
                Assert.That(result?.id, Is.EqualTo("second"));
            }
        }

        [UnityTest] public IEnumerator NativeFailuresNeverAskThePlayerToChooseTheirOutcome() {
            foreach (var platform in new[] { AuthPlatform.Android, AuthPlatform.IOS }) {
                foreach (var scenario in new[] { AuthScenario.Canceled, AuthScenario.InternalError, AuthScenario.NativeBusy, AuthScenario.ConfigurationError, AuthScenario.NoCallback }) {
                    NativeState result = null;
                    using var adapter = new SimulationPlatform(platform, scenario) { choose = UnexpectedChoice };
                    adapter.Connect(true, value => result = value);
                    yield return null;
                    if (scenario is AuthScenario.NoCallback) Assert.That(result, Is.Null);
                    else {
                        yield return Wait(() => result != null);
                        Assert.That(result.code, Is.Not.EqualTo(AuthCode.Success));
                    }
                    Assert.That(Device.SignedIn, Is.Null);
                }
            }
        }

        [UnityTest] public IEnumerator DisposingAWaitingSignInDiscardsTheDecision() {
            var decision = new UniTaskCompletionSource<SimulatedAccount>();
            var called = false;
            var asked = false;
            var adapter = new SimulationPlatform(AuthPlatform.Android, AuthScenario.Success) { choose = () => { asked = true; return decision.Task; } };
            adapter.Connect(true, _ => called = true);
            yield return Wait(() => asked);
            adapter.Dispose();
            decision.TrySetResult(Device.accounts[0]);
            yield return null;
            Assert.That(called, Is.False);
            Assert.That(Device.SignedIn, Is.Null);
        }

        private static IEnumerator Wait(Func<bool> ready) {
            for (var frame = 0; frame < 120 && !ready(); frame++) yield return null;
            Assert.That(ready(), Is.True, "The simulated platform did not answer within 120 frames.");
        }

        private static UniTask<SimulatedAccount> UnexpectedChoice() { throw new InvalidOperationException("This sign-in must not show a sheet."); }
    }
}