﻿﻿using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace RiseOn.Auth.Tests {
    internal sealed class AccountHelpTests {
        [SetUp] public void Setup() { AuthThread.Capture(); }

        [Test] public async Task EditorDoesNotLaunchBrowserOrRequireBoot() {
            var result = await AuthSdk.OpenAccountHelpAsync();
            Assert.That(result.Error.Code, Is.EqualTo(AuthCode.Unsupported));
            Assert.That(result.Error.Operation, Is.EqualTo("OpenAccountHelp"));
        }

        [Test] public async Task CancellationBeforeDispatchPreventsBrowserLaunch() {
            using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
            int calls = 0;
            var result = await AccountHelp.OpenAsync(AuthPlatform.Android, cancellation.Token, (_, _) => {
                ++calls; throw new InvalidOperationException("Must not launch");
            });
            Assert.That(result.Error.Code, Is.EqualTo(AuthCode.Canceled)); Assert.That(calls, Is.Zero);
        }

        [Test] public async Task CancellationAfterDispatchLeavesNativePresentationAlive() {
            var native = new TaskCompletionSource<AuthResult<AuthAccountHelpPresentation>>();
            using var cancellation = new CancellationTokenSource();
            var waiter = AccountHelp.OpenAsync(AuthPlatform.IOS, cancellation.Token, (_, _) => native.Task);
            cancellation.Cancel();
            Assert.That((await waiter).Error.Code, Is.EqualTo(AuthCode.Canceled)); Assert.That(native.Task.IsCompleted, Is.False);
            native.SetResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.Overlay));
            Assert.That(native.Task.Result.Succeeded, Is.True);
        }

        [TestCase(AuthPlatform.Android, "https://support.google.com/googleplay/answer/14754238")]
        [TestCase(AuthPlatform.IOS, "https://support.apple.com/guide/iphone/iph3b2f23e83/ios")]
        public async Task PlatformUsesItsOwnOfficialAccountHelp(AuthPlatform platform, string url) {
            var result = await AccountHelp.OpenAsync(platform, default, (actualPlatform, actualUrl) => {
                Assert.That(actualPlatform, Is.EqualTo(platform)); Assert.That(actualUrl, Is.EqualTo(url));
                return Task.FromResult(AuthResult<AuthAccountHelpPresentation>.Success(AuthAccountHelpPresentation.Overlay));
            });
            Assert.That(result.Succeeded, Is.True); Assert.That(result.Value, Is.EqualTo(AuthAccountHelpPresentation.Overlay));
        }

        [Test] public async Task UnavailableNativeBrowserReturnsActionableResult() {
            var result = await AccountHelp.OpenAsync(AuthPlatform.Android, default, (_, _) => throw new InvalidOperationException("No Activity"));
            Assert.That(result.Error.Code, Is.EqualTo(AuthCode.Unavailable));
            StringAssert.Contains("No Activity", result.Error.Message);
        }
    }
}