using System;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Core;

namespace RiseOn.Auth.Tests {
    internal sealed class AccountTests {
        // What the device keeps while the game restarts.
        private static bool? kept;

        [SetUp] public void Setup() {
            AuthThread.Capture();
            kept = null;
        }

        [TearDown] public void Cleanup() { AuthSettings.Current = null; }

        // Before the first sign-in the project's setting decides, from then on the player.
        [Test] public void TheSettingIsForNewPlayersOnly([Values] bool signInNewPlayers, [Values(null, false, true)] bool? choice) {
            AuthSettings.Current = UnityEngine.ScriptableObject.CreateInstance<AuthSettings>();
            AuthSettings.Current.signInNewPlayers = signInNewPlayers;
            kept = choice;
            var device = new Device();
            using var session = new AuthSession(device);
            session.Connect(false);
            Assert.That(device.connects, Is.EqualTo(choice ?? signInNewPlayers ? 1 : 0));
        }

        [Test] public void AGuestWhoSignedInOnceIsSignedInAtTheNextStart() {
            AuthSettings.Current = UnityEngine.ScriptableObject.CreateInstance<AuthSettings>();
            AuthSettings.Current.signInNewPlayers = false;
            var device = new Device();
            using (var session = new AuthSession(device)) {
                session.Connect(true); device.Answer("a");
            }
            device = new Device();
            using (var session = new AuthSession(device)) {
                session.Connect(false); device.Answer("a");
                Assert.That(session.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            }
        }

        [Test] public void ASignOutStopsAskingAtOnceAndAfterARestart() {
            var device = new Device();
            using (var session = new AuthSession(device)) {
                session.Connect(false); device.Answer("a");
                var generation = session.State.Generation;
                session.SignOut();
                Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly));
                Assert.That(session.State.Self, Is.Null);
                Assert.That(session.State.Generation, Is.GreaterThan(generation));
                device.Emit("a"); session.RefreshAsync();
                Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly), "The device still has its player.");
            }

            device = new Device();
            using (var session = new AuthSession(device)) {
                var boot = session.Connect(false);
                Assert.That(boot.Result.Value.Status, Is.EqualTo(AuthStatus.LocalOnly));
                Assert.That(device.connects, Is.Zero);
            }
        }

        [Test] public void OnlyASignInThatWorkedEndsTheSignOut() {
            var device = new Device();
            using (var session = new AuthSession(device)) {
                session.SignOut();
                session.Connect(true); device.Answer(null);
                Assert.That(kept, Is.False);
                session.Connect(true); device.Answer("a");
                Assert.That(session.State.Status, Is.EqualTo(AuthStatus.SignedIn));
            }

            device = new Device();
            using (var session = new AuthSession(device)) {
                session.Connect(false);
                Assert.That(device.connects, Is.EqualTo(1));
            }
        }

        [Test] public void ASignOutDuringASignInWins() {
            var device = new Device();
            using var session = new AuthSession(device);
            var signIn = session.Connect(true);
            session.SignOut(); device.Answer("a");
            Assert.That(signIn.Result.Value.Status, Is.EqualTo(AuthStatus.LocalOnly));
            Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly));
        }

        [Test] public void ComingBackFromTheAccountSettingsSignsInAgain() {
            var device = new Device();
            using var session = new AuthSession(device);
            session.SignOut();
            var back = session.Return(); device.Answer("b");
            Assert.That(back.Result.Value.Self.Id, Is.EqualTo("b"));
            Assert.That(device.manual, Is.False, "The player may have signed out there, so no sign-in sheet.");
            Assert.That(kept, Is.True);
        }

        [Test] public void ComingBackSignedOutOfTheDeviceKeepsTheSignOut() {
            var device = new Device();
            using var session = new AuthSession(device);
            session.SignOut();
            session.Return(); device.Answer(null);
            Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly));
            Assert.That(kept, Is.False);
        }

        [TestCase("vi-VN", 1), TestCase("es", 2), TestCase("es-ES", 2), TestCase("es-MX", 3), TestCase("pt-PT", 5), TestCase("zh-CN", 19), TestCase("zh-Hans-HK", 19), TestCase("zh-TW", 20), TestCase("nn-NO", 28), TestCase("iw-IL", 31), TestCase("in-ID", 14), TestCase("sw-KE", 0)]
        public void TheGuideSpeaksTheDevicesLanguage(string tag, int place) { Assert.That(AccountGuide.Find(tag), Is.EqualTo(place)); }

        private sealed class Device : IAuthPlatform {
            private Action<NativeState> pending;
            private NativeState native = new();
            internal int connects;
            internal bool manual;
            public AuthPlatform Platform => AuthPlatform.IOS;
            public event Action<NativeState> Changed;
            public bool? Choice { get => kept; set => kept = value; }
            public void Connect(bool manual, Action<NativeState> completed) { ++connects; this.manual = manual; pending = completed; }
            internal void Answer(string id) { native = new(id); pending(native); }
            internal void Emit(string id) { native = new(id); Changed?.Invoke(native); }
            public NativeState Read() { return native; }
            public UniTask<NativeState> Refresh() { return UniTask.FromResult(native); }
            public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }
            public void Dispose() { }
        }
    }
}