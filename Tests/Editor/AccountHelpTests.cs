using Cysharp.Threading.Tasks;
using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

using RiseOn.Core;

namespace RiseOn.Auth.Tests {
    internal sealed class AccountHelpTests {
        [SetUp] public void Setup() { AuthThread.Capture(); }

        [Test] public async Task EditorDoesNotLaunchBrowserOrRequireBoot() {
            var result = await AuthSdk.OpenAccountHelpAsync();
            Assert.That(result.Code, Is.EqualTo(AuthCode.Unsupported));
            Assert.That(result.Error.Operation, Is.EqualTo("OpenAccountHelp"));
        }

        [Test] public async Task CancellationBeforeDispatchPreventsBrowserLaunch() {
            using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
            int calls = 0;
            try {
                await AccountHelp.OpenAsync(AuthPlatform.Android, cancellation.Token, (_, _) => {
                    ++calls; throw new InvalidOperationException("Must not launch");
                });
                Assert.Fail("A canceled call must throw.");
            } catch (OperationCanceledException) { }
            Assert.That(calls, Is.Zero);
        }

        [Test] public async Task CancellationAfterDispatchLeavesNativePresentationAlive() {
            var native = new UniTaskCompletionSource<Result<AuthAccountHelpPresentation, AuthCode>>();
            using var cancellation = new CancellationTokenSource();
            var waiter = AccountHelp.OpenAsync(AuthPlatform.IOS, cancellation.Token, (_, _) => native.Task);
            cancellation.Cancel();
            try { await waiter; Assert.Fail("A canceled wait must throw."); } catch (OperationCanceledException) { }
            Assert.That(native.UnsafeGetStatus(), Is.EqualTo(UniTaskStatus.Pending));
            native.TrySetResult(Result<AuthAccountHelpPresentation, AuthCode>.Success(AuthAccountHelpPresentation.Overlay, AuthCode.Success));
            Assert.That((await native.Task).IsSuccess, Is.True);
        }

        [TestCase(AuthPlatform.Android, "https://support.google.com/googleplay/answer/14754238")]
        [TestCase(AuthPlatform.IOS, "https://support.apple.com/guide/iphone/iph3b2f23e83/ios")]
        public async Task PlatformUsesItsOwnOfficialAccountHelp(AuthPlatform platform, string url) {
            var result = await AccountHelp.OpenAsync(platform, default, (actualPlatform, actualUrl) => {
                Assert.That(actualPlatform, Is.EqualTo(platform)); Assert.That(actualUrl, Is.EqualTo(url));
                return UniTask.FromResult(Result<AuthAccountHelpPresentation, AuthCode>.Success(AuthAccountHelpPresentation.Overlay, AuthCode.Success));
            });
            Assert.That(result.IsSuccess, Is.True); Assert.That(result.Value, Is.EqualTo(AuthAccountHelpPresentation.Overlay));
        }

        [Test] public async Task UnavailableNativeBrowserReturnsActionableResult() {
            var result = await AccountHelp.OpenAsync(AuthPlatform.Android, default, (_, _) => throw new InvalidOperationException("No Activity"));
            Assert.That(result.Code, Is.EqualTo(AuthCode.Unavailable));
            StringAssert.Contains("No Activity", result.Error.Message);
        }
    }
}