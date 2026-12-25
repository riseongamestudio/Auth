using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using GooglePlayGames;
using GooglePlayGames.Editor;
using Newtonsoft.Json;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Auth.Editor {
    public enum AuthSetupProfilePolicy { GoogleDefault, Defer }

    [Serializable]
    public sealed class AuthProfilePolicyInput {
        [JsonProperty(Required = Required.Always)] public AuthSetupProfilePolicy policy;
    }

    // The AI boundary never returns vendor values, XML, exception text, or SettingsIssue callbacks.
    internal interface IAuthSetupBackend {
        AuthSetupSnapshot Read(BuildTarget target);
        void Apply(AuthProfileCreation policy, string expectedManifest);
    }

    internal sealed class AuthSetupSnapshot {
        internal string ManifestText, AppId, RawManifestHash;
        internal int MinSdk;
        internal bool ReadFailed, Blocking, NotConfigured;
        internal bool PolicyValid;
        internal AuthProfileCreation Policy;
        internal bool CanSetPolicy => !ReadFailed && !Blocking && !NotConfigured && PolicyValid && ManifestText != null;
        internal string ManifestHash => RawManifestHash ?? (ManifestText == null ? null : Hash(ManifestText));
        internal string Fingerprint => Hash((ManifestText == null ? "missing" : "present:" + ManifestHash) + "\n" + AppId + "\n" + MinSdk + "\n" + ReadFailed + ":" + Blocking + ":" + NotConfigured + ":" + PolicyValid);
        internal static string Hash(string value) => Hash(Encoding.UTF8.GetBytes(value));
        internal static string Hash(byte[] value) {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(value)).Replace("-", "").ToLowerInvariant();
        }
        internal static AuthSetupSnapshot Android(string appId, string manifest, int minSdk) {
            var state = new AuthSetupSnapshot { AppId = appId, ManifestText = manifest, MinSdk = minSdk };
            try {
                var document = manifest == null ? null : XDocument.Parse(manifest, LoadOptions.PreserveWhitespace);
                var issues = AuthValidation.AndroidIssues(appId, document, false);
                state.Blocking = minSdk < 24 || issues.Any(issue => issue.Blocking);
                state.NotConfigured = AuthValidation.IsNotSetUp(appId, document);
                state.PolicyValid = AuthProfilePolicy.TryRead(document, out state.Policy, out _);
            } catch (Exception error) when (IsReadError(error)) { state.ReadFailed = true; }
            return state;
        }
        internal static bool IsReadError(Exception error) => error is IOException or UnauthorizedAccessException or XmlException or InvalidOperationException or ArgumentException;
    }

    internal sealed class AuthSetupBackend : IAuthSetupBackend {
        public AuthSetupSnapshot Read(BuildTarget target) {
            try {
                if (target == BuildTarget.Android) {
                    byte[] bytes;
                    try { bytes = File.ReadAllBytes(AuthValidation.Manifest); }
                    catch (FileNotFoundException) { bytes = null; }
                    catch (DirectoryNotFoundException) { bytes = null; }
                    string manifest = null;
                    if (bytes != null) {
                        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true);
                        manifest = reader.ReadToEnd();
                    }
                    var state = AuthSetupSnapshot.Android(PlayGamesSettings.LoadInstance()?.AppId, manifest, (int)PlayerSettings.Android.minSdkVersion);
                    state.RawManifestHash = bytes == null ? null : AuthSetupSnapshot.Hash(bytes);
                    return state;
                }
                var issues = AuthValidation.Issues(target);
                return new AuthSetupSnapshot { Blocking = issues.Any(issue => issue.Blocking) };
            } catch (Exception) {
                // Vendor APIs may throw exceptions containing credentials or serialized settings.
                return new AuthSetupSnapshot { ReadFailed = true };
            }
        }
        public void Apply(AuthProfileCreation policy, string expectedManifest) => AuthValidation.Apply(policy, expectedManifest);
    }

    [InitializeOnLoad]
    internal sealed class AuthAiProvider : IIssueProvider {
        internal const string PolicyAction = "auth.google.profile-policy.set";
        readonly IAuthSetupBackend backend;
        static AuthAiProvider() {
            var backend = new AuthSetupBackend();
            var actions = new List<ICoreAction>();
            ProviderRegistry.Register<AuthProfilePolicyInput>(new AuthProfilePolicyAction(backend), actions);
            AuthSettingsAction.Register(actions);
            AuthSimulationAction.Register(actions);
            ProviderRegistry.Register(new AuthAiProvider(backend), actions.ToArray());
        }
        internal AuthAiProvider(IAuthSetupBackend backend) { this.backend = backend; }
        public string Id => "auth";
        public string DisplayName => "RiseOn Auth";
        public IEnumerable<IssueDescriptor> Collect(IssueCollectContext context) {
            var targets = context.Target == BuildTarget.NoTarget ? new[] { BuildTarget.Android, BuildTarget.iOS } : new[] { context.Target };
            foreach (var target in targets) {
                if (target != BuildTarget.Android && target != BuildTarget.iOS) continue;
                AuthSetupSnapshot state;
                try { state = backend.Read(target); } catch (Exception) { state = new AuthSetupSnapshot { ReadFailed = true }; }
                var name = target.ToString();
                if (state.ReadFailed) yield return Issue("read-failed", target, true, "Auth setup could not be read. Check the vendor setup and manifest locally; no vendor values are returned.");
                else {
                    if (state.Blocking) yield return Issue("invalid", target, true, "Auth " + name + " setup requires attention in vendor setup or Player settings. Run the owning Auth validation locally.");
                    if (target == BuildTarget.Android && state.NotConfigured) yield return Issue("not-configured", target, false, "Google Play Games is not configured. Local play remains available; vendor registration is an external step.");
                    if (target == BuildTarget.Android && state.PolicyValid) {
                        var issue = Issue("profile-policy", target, false, "Google profile creation policy: " + state.Policy + ". This policy does not start interactive sign-in.");
                        if (state.CanSetPolicy) issue.fixes.Add(new IssueFix(PolicyAction, IssueFixKind.Mutation));
                        yield return issue;
                    }
                }
            }
        }
        static IssueDescriptor Issue(string rule, BuildTarget target, bool blocking, string message) => new(
            "auth/setup/" + rule + "/" + target.ToString().ToLowerInvariant(), "auth.setup." + rule,
            blocking ? IssueSeverity.Error : IssueSeverity.Info, blocking, target.ToString(), message);
    }

    internal sealed class AuthProfilePolicyAction : ICoreAction {
        readonly IAuthSetupBackend backend;
        public ActionDescriptor Descriptor { get; } = new() {
            id = AuthAiProvider.PolicyAction, description = "Choose Google profile creation policy explicitly: GoogleDefault or Defer",
            kind = ActionKind.Mutation, headless = true, undo = true,
            sideEffects = "Changes only profile creation metadata in the existing Google Android manifest through AuthManifestEdit; imports that manifest. No sign-in or vendor registration."
        };
        internal AuthProfilePolicyAction(IAuthSetupBackend backend) { this.backend = backend; }
        static AuthProfileCreation Parse(string json) {
            var input = ActionInput.Parse<AuthProfilePolicyInput>(json);
            if (!Enum.IsDefined(typeof(AuthSetupProfilePolicy), input.policy)) throw new ArgumentException("policy must be GoogleDefault or Defer.");
            return input.policy == AuthSetupProfilePolicy.Defer ? AuthProfileCreation.Defer : AuthProfileCreation.GoogleDefault;
        }
        static string After(AuthSetupSnapshot state, AuthProfileCreation policy) {
            var document = XDocument.Parse(state.ManifestText, LoadOptions.PreserveWhitespace);
            var before = document.ToString();
            AuthValidation.Apply(document, policy);
            // Match AuthManifestEdit's exact no-op behavior, preserving original bytes when unchanged.
            var after = document.ToString();
            return after == before ? state.ManifestText : after;
        }
        public ActionPlan Preview(string inputJson) {
            var policy = Parse(inputJson);
            AuthSetupSnapshot state;
            try { state = backend.Read(BuildTarget.Android); }
            catch (Exception) { throw new ArgumentException("Auth setup could not be read. Check setup locally before previewing."); }
            if (!state.CanSetPolicy) throw new ArgumentException("Complete valid Google Android setup (including API 24+) before choosing a policy. Vendor registration is an external step.");
            var after = After(state, policy);
            var plan = new ActionPlan { actionId = Descriptor.id, inputJson = inputJson, revision = Revision.Current(), preparationJson = state.Fingerprint };
            if (after != state.ManifestText) plan.changes.Add(Change(state, after));
            return plan;
        }
        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            IssueService.RequireMutation();
            if (plan == null || plan.actionId != Descriptor.id || plan.revision != expectedRevision || expectedRevision != Revision.Current()) return Error("stalePlan");
            var policy = Parse(plan.inputJson);
            bool wrote = false;
            string intendedAfter = null;
            try {
                var state = backend.Read(BuildTarget.Android);
                if (state.Fingerprint != plan.preparationJson) return Error("stalePlan");
                if (!state.CanSetPolicy) return Error("needsInput");
                var after = intendedAfter = After(state, policy);
                if (after == state.ManifestText) return new ActionResult { status = "noOp" };
                backend.Apply(policy, state.ManifestText); wrote = true;
                var readback = backend.Read(BuildTarget.Android);
                if (!readback.CanSetPolicy || readback.Policy != policy || readback.ManifestText != after || readback.ManifestHash != AuthSetupSnapshot.Hash(after)) return Error("partialFailure", true);
                return new ActionResult { status = "applied", changed = true, undo = true, changes = new List<FileChange> { Change(state, after) } };
            } catch (Exception) {
                // Includes expected-snapshot failures from AuthManifestEdit. Never relay exception messages.
                try {
                    var actual = backend.Read(BuildTarget.Android);
                    // Import/Undo may fail after the file replacement. Report the observed write.
                    if (intendedAfter != null && actual.ManifestHash == AuthSetupSnapshot.Hash(intendedAfter)) return Error("partialFailure", true);
                    if (!wrote && actual.Fingerprint != plan.preparationJson) return Error("stalePlan");
                } catch (Exception) { }
                return Error("partialFailure", wrote);
            }
        }
        static FileChange Change(AuthSetupSnapshot before, string after) => new(AuthValidation.Manifest, before.ManifestHash, AuthSetupSnapshot.Hash(after), "modify");
        static ActionResult Error(string code, bool changed = false) => new() { status = code, errorCode = code, changed = changed, message = "Auth policy operation did not complete. Check setup locally and preview again." };
    }
}