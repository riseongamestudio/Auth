﻿﻿using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using RiseOn.Auth.Editor;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Auth.Tests {
    // No vendor/project writes: every test uses a local backend and restores registry ownership.
    public sealed class AuthAiContractTests {
        IIssueProvider[] savedProviders;
        ICoreAction[] savedActions;
        FakeBackend backend;
        internal const string Manifest = "<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><meta-data android:name='com.google.android.gms.games.APP_ID' android:value='123456789'/><meta-data android:name='private-sentinel' android:value='DO-NOT-RETURN'/></application></manifest>";

        [SetUp] public void SetUp() {
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(AuthAiProvider).TypeHandle);
            savedProviders = ProviderRegistry.Providers.ToArray(); savedActions = ProviderRegistry.Actions.ToArray();
            ProviderRegistry.ResetForTests(); _ = ProviderRegistry.Actions;
            backend = new FakeBackend();
            var actions = new List<ICoreAction>();
            ProviderRegistry.Register<AuthProfilePolicyInput>(new AuthProfilePolicyAction(backend), actions);
            ProviderRegistry.Register(new AuthAiProvider(backend), actions.ToArray());
        }
        [TearDown] public void TearDown() {
            ProviderRegistry.ResetForTests(); _ = ProviderRegistry.Actions;
            foreach (var provider in savedProviders) if (!ProviderRegistry.TryGetProvider(provider.Id, out _)) ProviderRegistry.Register(provider);
            foreach (var action in savedActions) if (!ProviderRegistry.TryGetAction(action.Descriptor.id, out _)) ProviderRegistry.Register(action);
        }
        static ActionPlan Preview(string policy = "Defer") => IssueService.Preview(AuthAiProvider.PolicyAction, "{\"policy\":\"" + policy + "\"}");
        static ActionResult Apply(ActionPlan plan) => IssueService.ApplyPlan(plan, plan.revision);

        [Test] public void DiscoveryIsTypedBoundedAndSecretSafe() {
            Assert.That(ProviderRegistry.TryGetProvider("auth", out _), Is.True);
            var actions = IssueService.DescribeActions("auth");
            Assert.That(actions.Count, Is.EqualTo(1));
            Assert.That(ProviderRegistry.TryGetAction(AuthAiProvider.PolicyAction, out var action), Is.True);
            Assert.That(action, Is.InstanceOf<ITypedCoreAction>());
            var schema = JObject.Parse(action.Descriptor.inputSchema);
            Assert.That(schema.Properties().Select(p => p.Name), Is.EqualTo(new[] { "policy" }));
            Assert.That((bool)schema["policy"]["required"], Is.True);
            Assert.That(schema["policy"]["enum"].Values<string>(), Is.EqualTo(new[] { "GoogleDefault", "Defer" }));
            Assert.That(action.Descriptor.headless, Is.True);
            Assert.That(action.Descriptor.requiresRecompile, Is.False);
            Assert.That(action.Descriptor.undo, Is.True);
            var issues = IssueService.Collect(BuildTarget.Android, "auth", includeInfo: true);
            Assert.That(issues.complete, Is.True);
            Assert.That(issues.issues.Single().ruleId, Is.EqualTo("auth.setup.profile-policy"));
            Assert.That(issues.issues[0].fixes.Single().inputJson, Is.Null); // no default consent
            Assert.That((IssueService.PreviewFix(issues.issues[0].id, AuthAiProvider.PolicyAction, "{}") as ActionResult)?.status, Is.EqualTo("invalidInput"));
            AssertSafe(JsonConvert.SerializeObject(issues));
            Assert.That(backend.Writes, Is.Zero);
        }

        [TestCase("{}")]
        [TestCase("{\"policy\":null}")]
        [TestCase("{\"policy\":0}")]
        [TestCase("{\"policy\":\"0\"}")]
        [TestCase("{\"Policy\":\"Defer\"}")]
        [TestCase("{\"policy\":\"Defer\",\"$type\":\"System.Object\"}")]
        [TestCase("{\"policy\":\"Other\"}")]
        [TestCase("{\"policy\":\"Defer\",\"path\":\"Assets/other\"}")]
        [TestCase("{\"policy\":\"Defer\",\"appId\":\"secret\"}")]
        [TestCase("{\"policy\":\"Defer\",\"policy\":\"GoogleDefault\"}")]
        [TestCase("[]")]
        public void InvalidInputCannotPreview(string json) {
            Assert.Throws<ArgumentException>(() => IssueService.Preview(AuthAiProvider.PolicyAction, json));
            Assert.That(backend.Writes, Is.Zero);
        }

        [Test] public void PreviewIsReadOnlyAndOnlyReturnsHashes() {
            var before = backend.Text;
            var plan = Preview();
            Assert.That(backend.Text, Is.EqualTo(before)); Assert.That(backend.Writes, Is.Zero);
            Assert.That(plan.changes.Single().path, Is.EqualTo(AuthValidation.Manifest));
            Assert.That(plan.changes[0].beforeHash, Is.EqualTo(AuthSetupSnapshot.Hash(before)));
            Assert.That(plan.preparationJson.Length, Is.EqualTo(64));
            AssertSafe(JsonConvert.SerializeObject(plan));
        }

        [Test] public void ApplyReadbackNoOpAndGoogleDefaultPreserveOtherMetadata() {
            var result = Apply(Preview());
            Assert.That(result.status, Is.EqualTo("applied")); Assert.That(result.changed, Is.True);
            Assert.That(result.undo, Is.True); Assert.That(backend.Writes, Is.EqualTo(1));
            Assert.That(AuthProfilePolicy.TryRead(XDocument.Parse(backend.Text), out var policy, out _), Is.True);
            Assert.That(policy, Is.EqualTo(AuthProfileCreation.Defer));
            Assert.That(backend.Text.Contains("DO-NOT-RETURN"), Is.True);
            Assert.That(result.changes.Single().afterHash, Is.EqualTo(AuthSetupSnapshot.Hash(backend.Text)));
            var bytes = backend.Text;
            var noOpPlan = Preview(); Assert.That(noOpPlan.changes, Is.Empty);
            Assert.That(Apply(noOpPlan).status, Is.EqualTo("noOp"));
            Assert.That(backend.Text, Is.EqualTo(bytes)); Assert.That(backend.Writes, Is.EqualTo(1));
            Assert.That(Apply(Preview("GoogleDefault")).status, Is.EqualTo("applied"));
            Assert.That(backend.Text.Contains(AuthProfilePolicy.Metadata), Is.False);
            Assert.That(Apply(Preview("GoogleDefault")).status, Is.EqualTo("noOp"));
            AssertSafe(JsonConvert.SerializeObject(result));
        }

        [Test] public void LiteralFalseIsCanonicalizedByOwningPolicy() {
            backend.Text = backend.Text.Replace("</application>", "<meta-data android:name='" + AuthProfilePolicy.Metadata + "' android:value='false'/></application>");
            Assert.That(Apply(Preview("GoogleDefault")).status, Is.EqualTo("applied"));
            Assert.That(backend.Text.Contains(AuthProfilePolicy.Metadata), Is.False);
        }

        [TestCase("manifest")]
        [TestCase("appId")]
        [TestCase("minSdk")]
        [TestCase("encoding")]
        public void SnapshotChangesAreStaleEvenWithAnUnchangedGlobalRevision(string change) {
            var plan = Preview();
            if (change == "manifest") backend.Text += "\n";
            if (change == "appId") backend.AppId = "222222222";
            if (change == "minSdk") backend.MinSdk = 25;
            if (change == "encoding") backend.RawHash = "different-raw-bytes";
            Assert.That(Apply(plan).status, Is.EqualTo("stalePlan")); Assert.That(backend.Writes, Is.Zero);
        }

        [Test] public void ChangedInputOrPreparationIsRejectedByCorePlanHash() {
            var input = Preview(); input.inputJson = "{\"policy\":\"GoogleDefault\"}";
            Assert.That(Apply(input).status, Is.EqualTo("invalidInput"));
            var preparation = Preview(); preparation.preparationJson = "forged";
            Assert.That(Apply(preparation).status, Is.EqualTo("invalidInput"));
            Assert.That(backend.Writes, Is.Zero);
        }

        [Test] public void WrongExpectedRevisionAndDirectWriteAreRejected() {
            var plan = Preview();
            Assert.That(IssueService.ApplyPlan(plan, "old-revision").status, Is.EqualTo("stalePlan"));
            Assert.Throws<InvalidOperationException>(() => new AuthProfilePolicyAction(backend).Apply(plan, plan.revision));
            Assert.That(backend.Writes, Is.Zero);
        }

        [TestCase("missing")]
        [TestCase("malformed")]
        [TestCase("duplicate-policy")]
        [TestCase("resource-policy")]
        [TestCase("missing-id")]
        [TestCase("mismatch-id")]
        [TestCase("min-sdk")]
        public void InvalidOrAbsentSetupIsDiagnosedWithoutRepair(string mode) {
            if (mode == "missing") { backend.Text = null; backend.AppId = null; }
            if (mode == "malformed") backend.Text = "<manifest>DO-NOT-RETURN";
            if (mode == "missing-id") backend.AppId = null;
            if (mode == "mismatch-id") backend.AppId = "999";
            if (mode == "min-sdk") backend.MinSdk = 23;
            if (mode == "duplicate-policy" || mode == "resource-policy") {
                var entry = "<meta-data android:name='" + AuthProfilePolicy.Metadata + "' " + (mode == "resource-policy" ? "android:resource='@string/private'" : "android:value='true'") + "/>";
                backend.Text = backend.Text.Replace("</application>", entry + (mode == "duplicate-policy" ? entry : "") + "</application>");
            }
            var before = backend.Text;
            var issues = IssueService.Collect(BuildTarget.Android, "auth", includeInfo: true);
            Assert.That(issues.issues, Is.Not.Empty); AssertSafe(JsonConvert.SerializeObject(issues));
            Assert.Throws<ArgumentException>(() => Preview());
            Assert.That(backend.Text, Is.EqualTo(before)); Assert.That(backend.Writes, Is.Zero);
            Assert.That(issues.issues.SelectMany(i => i.fixes), Is.Empty);
        }

        [Test] public void ScopeTargetInfoAndIosDoNotOfferAndroidWrites() {
            Assert.That(IssueService.Collect(BuildTarget.Android, "auth").issues, Is.Empty);
            Assert.That(IssueService.Collect(BuildTarget.Android, "auth", "settings", true).issues, Is.Empty);
            Assert.That(IssueService.Collect(BuildTarget.Android, "auth", "build", true).issues, Has.Count.EqualTo(1));
            backend.IosBlocking = true;
            var ios = IssueService.Collect(BuildTarget.iOS, "auth", includeInfo: true);
            Assert.That(ios.issues.Single().blocking, Is.True); Assert.That(ios.issues[0].fixes, Is.Empty);
            Assert.That(IssueService.Collect(BuildTarget.NoTarget, "auth", includeInfo: true).issues, Has.Count.EqualTo(2));
            Assert.That(IssueService.Collect(BuildTarget.StandaloneWindows64, "auth", includeInfo: true).issues, Is.Empty);
        }

        [Test] public void VendorReadAndWriteExceptionsCannotLeakRawValues() {
            backend.ReadError = true;
            var issues = IssueService.Collect(BuildTarget.Android, "auth", includeInfo: true);
            Assert.That(issues.complete, Is.True); Assert.That(issues.issues.Single().ruleId, Is.EqualTo("auth.setup.read-failed"));
            AssertSafe(JsonConvert.SerializeObject(issues));
            AssertSafe(Assert.Throws<ArgumentException>(() => Preview()).Message);
            backend.ReadError = false; backend.WriteError = true;
            var result = Apply(Preview()); Assert.That(result.status, Is.EqualTo("partialFailure"));
            AssertSafe(JsonConvert.SerializeObject(result)); Assert.That(backend.Writes, Is.Zero);
        }

        [Test] public void RaceBeforeWriterAndFailedReadbackDoNotClaimSuccess() {
            backend.RaceOnWrite = true;
            Assert.That(Apply(Preview()).status, Is.EqualTo("stalePlan")); Assert.That(backend.Writes, Is.Zero);
            backend.RaceOnWrite = false; backend.BadReadback = true;
            var result = Apply(Preview());
            Assert.That(result.status, Is.EqualTo("partialFailure")); Assert.That(result.changed, Is.True);
            AssertSafe(JsonConvert.SerializeObject(result));
        }

        [Test] public void ImportFailureAfterWriteReportsObservedChangeWithoutLeaking() {
            backend.ThrowAfterWrite = true;
            var result = Apply(Preview());
            Assert.That(result.status, Is.EqualTo("partialFailure"));
            Assert.That(result.changed, Is.True); Assert.That(backend.Writes, Is.EqualTo(1));
            AssertSafe(JsonConvert.SerializeObject(result));
        }

        static void AssertSafe(string json) {
            Assert.That(json, Does.Not.Contain("DO-NOT-RETURN"));
            Assert.That(json, Does.Not.Contain("123456789"));
            Assert.That(json, Does.Not.Contain("<manifest"));
            Assert.That(json, Does.Not.Contain("private-sentinel"));
        }
        sealed class FakeBackend : IAuthSetupBackend {
            internal string Text = Manifest, AppId = "123456789", RawHash;
            internal int MinSdk = 24, Writes;
            internal bool ReadError, WriteError, IosBlocking, RaceOnWrite, BadReadback, ThrowAfterWrite;
            public AuthSetupSnapshot Read(BuildTarget target) {
                if (ReadError) throw new IOException("DO-NOT-RETURN: raw vendor settings");
                if (target != BuildTarget.Android) return new AuthSetupSnapshot { Blocking = IosBlocking };
                var state = AuthSetupSnapshot.Android(AppId, Text, MinSdk); state.RawManifestHash = RawHash; return state;
            }
            public void Apply(AuthProfileCreation policy, string expectedManifest) {
                if (WriteError) throw new IOException("DO-NOT-RETURN: write error");
                if (RaceOnWrite) Text += "\n";
                if (Text != expectedManifest) throw new IOException("DO-NOT-RETURN: changed");
                var document = XDocument.Parse(Text, LoadOptions.PreserveWhitespace);
                AuthValidation.Apply(document, policy);
                Text = document.ToString(); Writes++;
                if (ThrowAfterWrite) throw new IOException("DO-NOT-RETURN: import failed after replace");
                if (BadReadback) Text += "\n";
            }
        }
    }
}