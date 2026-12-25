using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using NUnit.Framework;
using RiseOn.Auth.Editor;
using UnityEngine;

using RiseOn.Core;

namespace RiseOn.Auth.Tests {
    internal sealed class AuthSessionTests {
        private readonly List<AuthSession> sessions = new();
        [SetUp] public void Setup() { AuthThread.Capture(); }
        [TearDown] public void Cleanup() { foreach (var session in sessions) session.Dispose(); sessions.Clear(); }
        private AuthSession Create(out Fake platform) { platform = new Fake(); var session = new AuthSession(platform); sessions.Add(session); return session; }
        [Test] public void ObserverReplaysCurrentSnapshotAndDeduplicatesNativeEvents() {
            var session = Create(out var platform); var seen = new List<AuthState>();
            using var subscription = session.Observe(seen.Add);
            var task = session.Connect(false); platform.Complete(new("a"));
            platform.Emit(new("a"));
            Assert.That(task.Result.Value.Status, Is.EqualTo(AuthStatus.SignedIn));
            Assert.That(seen.Count, Is.EqualTo(3));
            var replay = new List<AuthState>(); using var late = session.Observe(replay.Add);
            Assert.That(replay, Is.EqualTo(new[] { session.State }));
        }
        [Test] public void ConcurrentConnectsShareOneNativeAttempt() {
            var session = Create(out var platform);
            var first = session.Connect(true); var second = session.Connect(true); var third = session.Connect(false);
            Assert.That(first, Is.SameAs(second)); Assert.That(first, Is.SameAs(third)); Assert.That(platform.connects, Is.EqualTo(1));
            platform.Complete(new("a")); Assert.That(first.Result.IsSuccess, Is.True);
        }
        [Test] public async Task ManualConnectDuringTheAutomaticOneShowsTheSheetOnlyWhenStillNeeded() {
            var session = Create(out var platform);
            _ = session.Connect(false); var tapped = session.Connect(true); platform.Complete(new("a"));
            Assert.That((await tapped).Value.Status, Is.EqualTo(AuthStatus.SignedIn)); Assert.That(platform.connects, Is.EqualTo(1));

            session = Create(out platform);
            _ = session.Connect(false); tapped = session.Connect(true); platform.Complete(new());
            for (int i = 0; i < 100 && platform.connects < 2; ++i) await Task.Yield();
            Assert.That(platform.connects, Is.EqualTo(2)); Assert.That(platform.manual, Is.True);
            platform.Complete(new("a")); Assert.That((await tapped).Value.Status, Is.EqualTo(AuthStatus.SignedIn));
        }
        [Test] public async Task CancelingWaiterLeavesNativeAttemptAndOtherWaiterAlive() {
            var session = Create(out var platform); using var cancellation = new CancellationTokenSource();
            var native = session.Connect(false); var waiter = AuthThread.Wait(native, cancellation.Token);
            cancellation.Cancel();
            try { await waiter; Assert.Fail("A canceled wait must throw."); } catch (OperationCanceledException) { }
            Assert.That(native.IsCompleted, Is.False);
            platform.Complete(new("a")); Assert.That((await native).Value.Status, Is.EqualTo(AuthStatus.SignedIn));
        }
        [TestCase(false)] [TestCase(true)] public async Task MissingAnswerEndsTheAttemptAndALateAnswerStillCounts(bool manual) {
            var limits = new List<(int limit, TaskCompletionSource<bool> passed)>();
            var platform = new Fake();
            using var session = new AuthSession(platform, 0, limit => { var passed = new TaskCompletionSource<bool>(); limits.Add((limit, passed)); return passed.Task; });
            var task = session.Connect(manual); var late = platform.pending;
            Assert.That(task.IsCompleted, Is.False); Assert.That(session.State.Status, Is.EqualTo(AuthStatus.Connecting));
            Assert.That(limits[0].limit, Is.EqualTo(manual ? AuthSession.ManualLimit : AuthSession.AutomaticLimit));
            limits[0].passed.SetResult(true);
            Assert.That((await task).Value.Status, Is.EqualTo(AuthStatus.LocalOnly)); Assert.That(session.State.Code, Is.EqualTo(AuthCode.Unavailable));
            platform.native = new("a"); late(platform.native);
            for (int i = 0; i < 100 && session.State.Status is not AuthStatus.SignedIn; ++i) await Task.Yield();
            Assert.That(session.State.Self.Id, Is.EqualTo("a"));
        }
        [Test] public async Task MissingAnswerToAReadFailsTheCallAndKeepsThePlayer() {
            var platform = new Fake(); bool expire = false;
            using var session = new AuthSession(platform, 0, _ => expire ? Task.CompletedTask : new TaskCompletionSource<bool>().Task);
            _ = session.Connect(false); platform.Complete(new("a"));
            platform.unanswered = new UniTaskCompletionSource<NativeState>(); expire = true;
            Assert.That((await session.ValidateAsync(session.State.Generation)).Code, Is.EqualTo(AuthCode.Unavailable));
            Assert.That(session.State.Self.Id, Is.EqualTo("a"));
            platform.unanswered = null;
            Assert.That((await session.ValidateAsync(session.State.Generation)).IsSuccess, Is.True);
        }
        [TestCase(AuthCode.Canceled)] [TestCase(AuthCode.AuthenticationFailed)] [TestCase(AuthCode.Unavailable)]
        public void RecoverableNativeFailureKeepsExactOutcomeAndLocalOnly(AuthCode code) {
            var session = Create(out var platform); var task = session.Connect(false);
            var error = new ResultError("Connect", "native", "Vendor", "42");
            platform.Complete(new(code, error)); Assert.That(task.Result.IsSuccess, Is.True);
            Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly)); Assert.That(session.State.Self, Is.Null); Assert.That(session.State.Error, Is.SameAs(error)); Assert.That(session.State.Code, Is.EqualTo(code));
        }
        [Test] public void ConfigurationFailureIsFailed() {
            var session = Create(out var platform); var task = session.Connect(false);
            platform.Complete(new(AuthCode.Configuration, new("Connect", "setup")));
            Assert.That(task.Result.IsSuccess, Is.False); Assert.That(session.State.Status, Is.EqualTo(AuthStatus.Failed));
        }
        [Test] public void NativeEventDuringConnectWinsOverOldCallback() {
            var session = Create(out var platform); var task = session.Connect(false); var old = platform.pending;
            platform.Emit(new("b")); var current = session.State;
            old(new("a")); Assert.That(session.State, Is.SameAs(current)); Assert.That(task.Result.Value.Self.Id, Is.EqualTo("b"));
        }
        [Test] public async Task AccountSwitchInvalidatesOldPlayerAndPreservesDuplicateGeneration() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new("a")); var old = session.State.Self;
            platform.Emit(new("b")); var generation = session.State.Generation; platform.Emit(new("b"));
            Assert.That(generation, Is.GreaterThan(old.Generation)); Assert.That(session.State.Generation, Is.EqualTo(generation));
            Assert.That((await session.LoadPhoto(old)).Code, Is.EqualTo(AuthCode.StaleSession));
        }
        [Test] public async Task LostAuthenticationClearsSelfAndResumeDoesNotOpenUi() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new("a")); var generation = session.State.Generation;
            platform.native = new(AuthCode.AuthenticationFailed, new("ReadState", "lost")); await session.RefreshAsync();
            Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly)); Assert.That(session.State.Self, Is.Null);
            Assert.That(session.State.Generation, Is.GreaterThan(generation)); Assert.That(platform.connects, Is.EqualTo(1));
        }
        [Test] public async Task ResumeReadsNativeIdentityInsteadOfCachedSelf() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new("a")); var generation = session.State.Generation;
            platform.native = new("b"); var result = await session.ValidateAsync(generation);
            Assert.That(result.Code, Is.EqualTo(AuthCode.StaleSession)); Assert.That(session.State.Self.Id, Is.EqualTo("b"));
        }
        [Test] public async Task AlreadySignedInConnectDoesNotPromptAgain() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new("a"));
            Assert.That((await session.Connect(true)).Value.Status, Is.EqualTo(AuthStatus.SignedIn)); Assert.That(platform.connects, Is.EqualTo(1));
        }
        [Test] public void RetryAfterCancelUsesExplicitManualAttempt() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new(AuthCode.Canceled, new("Connect", "cancel")));
            var retry = session.Connect(true); Assert.That(platform.manual, Is.True); platform.Complete(new("a")); Assert.That(retry.Result.IsSuccess, Is.True);
        }
        [Test] public async Task MissingPhotoSucceedsWithNull() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new("a"));
            var result = await session.LoadPhoto(session.State.Self); Assert.That(result.IsSuccess, Is.True); Assert.That(result.Value, Is.Null);
        }
        [Test] public async Task PhotoFromDifferentPlatformFailsBeforeNativeLoad() {
            var session = Create(out var platform); _ = session.Connect(false); platform.Complete(new("a"));
            var player = AuthPlayer.FromPlatformId(AuthPlatform.IOS, "b", session.State.Generation);
            Assert.That((await session.LoadPhoto(player)).Code, Is.EqualTo(AuthCode.InvalidPlayer)); Assert.That(platform.photos, Is.Zero);
        }
        [Test] public async Task IdentitySwitchWhilePhotoLoadsRejectsOldPhoto() {
            var session = Create(out var platform); var photo = new UniTaskCompletionSource<Result<AuthPhoto, AuthCode>>();
            _ = session.Connect(false); platform.Complete(new("a", photo: () => photo.Task));
            var task = session.LoadPhoto(session.State.Self); await Task.Yield(); await Task.Yield();
            platform.Emit(new("b")); photo.TrySetResult(Result<AuthPhoto, AuthCode>.Success(new(new byte[] {1,2}), AuthCode.Success));
            Assert.That((await task).Code, Is.EqualTo(AuthCode.StaleSession));
        }
        [Test] public async Task DisposalReleasesListenersAndCompletesPendingWaiter() {
            var session = Create(out var platform); var task = session.Connect(false); var late = platform.pending;
            session.Dispose(); late(new("a"));
            Assert.That((await task).Code, Is.EqualTo(AuthCode.StaleSession)); Assert.That(platform.Listeners, Is.Zero); Assert.That(platform.disposed, Is.True);
        }
        [Test] public void ObserverDisposalStopsDeliveryAndSupportsReentrantSubscription() {
            var session = Create(out var platform); var seen = 0; var second = 0; IDisposable nested = null;
            var subscription = session.Observe(value => { ++seen; if (value.Status is AuthStatus.Connecting) nested = session.Observe(_ => ++second); });
            _ = session.Connect(false); subscription.Dispose(); platform.Complete(new("a")); nested?.Dispose();
            Assert.That(seen, Is.EqualTo(2)); Assert.That(second, Is.EqualTo(2));
        }
        [Test] public async Task WorkerCallbackIsDeliveredOnUnityMainThread() {
            var session = Create(out var platform); var main = Environment.CurrentManagedThreadId; var delivered = 0;
            using var subscription = session.Observe(_ => delivered = Environment.CurrentManagedThreadId);
            var pending = session.Connect(false); var callback = platform.pending;
            await Task.Run(() => callback(new("a"))); await pending;
            Assert.That(delivered, Is.EqualTo(main));
        }
        [Test] public void MalformedNativePlayerIsConfigurationFailure() {
            var session = Create(out var platform); var task = session.Connect(false); platform.Complete(new(" "));
            Assert.That(task.Result.Code, Is.EqualTo(AuthCode.Configuration));
        }
        [Test] public void PhotoCopiesManagedBytes() {
            var data = new byte[] { 1,2,3 }; var photo = new AuthPhoto(data); data[0] = 9; Assert.That(photo.Png.Span[0], Is.EqualTo(1));
        }
        [Test] public void InvalidPlatformIdentityIsRejected() {
            Assert.Throws<ArgumentException>(() => AuthPlayer.FromPlatformId(AuthPlatform.Unsupported, "a", 0));
            Assert.Throws<ArgumentException>(() => AuthPlayer.FromPlatformId(AuthPlatform.Android, " ", 0));
        }
        [Test] public void ApplyOnlyChangesOwnedMetadataAndIsIdempotent() {
            var document = XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><meta-data android:name='other' android:value='keep'/></application></manifest>");
            AuthValidation.Apply(document, AuthProfileCreation.Defer); var once = document.ToString(); AuthValidation.Apply(document, AuthProfileCreation.Defer);
            Assert.That(document.ToString(), Is.EqualTo(once)); Assert.That(AuthValidation.Suppressed(document), Is.True); Assert.That(once, Does.Contain("keep"));
        }
        [Test] public void PolicyRejectsDuplicatesAndMissingVendorManifest() {
            var document = XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><meta-data android:name='"+AuthValidation.Suppression+"' android:value='false'/><meta-data android:name='"+AuthValidation.Suppression+"' android:value='true'/></application></manifest>");
            Assert.That(AuthValidation.Suppressed(document), Is.False); var before = document.ToString(); Assert.Throws<InvalidOperationException>(() => AuthValidation.Apply(document, AuthProfileCreation.Defer)); Assert.That(document.ToString(), Is.EqualTo(before));
            Assert.Throws<InvalidOperationException>(() => AuthValidation.Apply(XDocument.Parse("<manifest/>"), AuthProfileCreation.Defer));
        }
        [Test] public void GetterDoesNotStartAuthentication() {
            Assert.That(AuthSdk.State.Status, Is.EqualTo(AuthStatus.NotStarted));
        }

        [Test] public void ReentrantRetryDoesNotReplaceThePreviousCallersOutcome() {
            var session = Create(out var platform);
            using var observer = session.Observe(value => { if (value.Status is AuthStatus.LocalOnly) _ = session.Connect(true); });
            var first = session.Connect(false); platform.Complete(new(AuthCode.Canceled, new("Connect", "cancel")));
            Assert.That(first.Result.Value.Status, Is.EqualTo(AuthStatus.LocalOnly)); Assert.That(session.State.Status, Is.EqualTo(AuthStatus.Connecting));
        }
        [Test] public void AppIdValidationDetectsExternalVendorManifestChanges() {
            var source = XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><meta-data android:name='com.google.android.gms.games.APP_ID' android:value='\\u0031234'/></application></manifest>");
            Assert.That(AuthValidation.MatchesAppId(source,"1234"), Is.True); Assert.That(AuthValidation.MatchesAppId(source,"9999"), Is.False);
        }
        [TestCase(false)] [TestCase(true)] public void ManifestApplySupportsUndoAndPreservesUnrelatedContent(bool useDefault) {
            var path = AuthValidation.Manifest;
            var existed = System.IO.File.Exists(path); var original = existed ? System.IO.File.ReadAllBytes(path) : null;
            var before = "<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><meta-data android:name='other' android:value='keep'/>" + (useDefault ? "<meta-data android:name='" + AuthValidation.Suppression + "' android:value='true'/>" : "") + "</application></manifest>";
            try {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); System.IO.File.WriteAllText(path,before);
                UnityEditor.Undo.IncrementCurrentGroup(); AuthValidation.Apply(useDefault ? AuthProfileCreation.GoogleDefault : AuthProfileCreation.Defer);
                Assert.That(UnityEditor.Undo.GetCurrentGroupName(), Is.EqualTo(useDefault ? AuthActions.UseGoogleDefault : AuthActions.DeferProfileCreation));
                Assert.That(AuthValidation.Suppressed(XDocument.Load(path)), Is.EqualTo(!useDefault));
                UnityEditor.Undo.PerformUndo(); Assert.That(System.IO.File.ReadAllText(path), Is.EqualTo(before));
                UnityEditor.Undo.PerformRedo(); Assert.That(AuthValidation.Suppressed(XDocument.Load(path)), Is.EqualTo(!useDefault));
            } finally {
                foreach (var owner in Resources.FindObjectsOfTypeAll<AuthManifestEdit>()) { UnityEditor.Undo.ClearUndo(owner); UnityEngine.Object.DestroyImmediate(owner); }
                if (existed) System.IO.File.WriteAllBytes(path,original); else if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                UnityEditor.AssetDatabase.Refresh();
            }
        }
        [Test] public void MissingApplePackagesBlockIosBuildWithInstallAction() {
            var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
            if (System.Array.Exists(packages, package => package.name is "com.apple.unityplugin.gamekit")) Assert.Ignore("This check requires the Windows/Android dependency closure without Apple SDKs.");
            var issues = AuthValidation.Issues(UnityEditor.BuildTarget.iOS);
            Assert.That(issues.Exists(issue => issue.Blocking && issue.Message.Contains("com.apple.unityplugin.gamekit 4.1.0") && issue.Message.Contains("https://upm.riseongamestudio.com") && issue.Message.Contains("com.apple.unityplugin") && issue.Message.Contains("com.apple.unityplugin.core 3.3.0") && issue.Message.Contains("Windows simulation does not need")), Is.True);
        }
        private sealed class Fake : IAuthPlatform {
            private Action<NativeState> changed;
            internal Action<NativeState> pending;
            internal NativeState native = new();
            internal int connects, photos;
            internal bool manual, disposed;
            internal int Listeners => changed?.GetInvocationList().Length ?? 0;
            public AuthPlatform Platform => AuthPlatform.Android;
            public event Action<NativeState> Changed { add { changed += value; } remove { changed -= value; } }
            public bool? Choice { get; set; }
            public void Connect(bool manual, Action<NativeState> completed) { ++connects; this.manual = manual; pending = completed; }
            internal void Complete(NativeState value) { native = value; pending(value); }
            internal void Emit(NativeState value) { native = value; changed?.Invoke(value); }
            public NativeState Read() { return native; }
            internal UniTaskCompletionSource<NativeState> unanswered;
            public UniTask<NativeState> Refresh() { return unanswered?.Task ?? UniTask.FromResult(native); }
            public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { ++photos; return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }
            public void Dispose() { disposed = true; }
        }
    }
}