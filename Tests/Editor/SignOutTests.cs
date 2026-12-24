using System;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Auth.Tests {
    internal sealed class SignOutTests {
        private bool had;

        [SetUp] public void Setup() {
            AuthThread.Capture();
            had = PlayerPrefs.HasKey(AuthSession.SignedOutKey);
            PlayerPrefs.DeleteKey(AuthSession.SignedOutKey);
        }

        [TearDown] public void Cleanup() {
            if (had) PlayerPrefs.SetInt(AuthSession.SignedOutKey, 1);
            else PlayerPrefs.DeleteKey(AuthSession.SignedOutKey);
        }

        [Test] public void OnIOSTheGameStopsAskingAtOnceAndAfterARestart() {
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
                Assert.That(PlayerPrefs.HasKey(AuthSession.SignedOutKey), Is.True);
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

        [TestCase("vi-VN", 1), TestCase("es", 2), TestCase("es-ES", 2), TestCase("es-MX", 3), TestCase("pt-PT", 5), TestCase("zh-CN", 19), TestCase("zh-Hans-HK", 19), TestCase("zh-TW", 20), TestCase("nn-NO", 28), TestCase("iw-IL", 31), TestCase("in-ID", 14), TestCase("sw-KE", 0)]
        public void TheGuideSpeaksTheDevicesLanguage(string tag, int place) { Assert.That(SignOutGuide.Find(tag), Is.EqualTo(place)); }

        private sealed class Device : IAuthPlatform {
            private Action<NativeState> pending;
            private NativeState native = new();
            internal int connects;
            public AuthPlatform Platform => AuthPlatform.IOS;
            public event Action<NativeState> Changed;
            public void Connect(bool manual, Action<NativeState> completed) { ++connects; pending = completed; }
            internal void Answer(string id) { native = new(id); pending(native); }
            internal void Emit(string id) { native = new(id); Changed?.Invoke(native); }
            public NativeState Read() { return native; }
            public UniTask<NativeState> Refresh() { return UniTask.FromResult(native); }
            public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }
            public void Dispose() { }
        }
    }
}