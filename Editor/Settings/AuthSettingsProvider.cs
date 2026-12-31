using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Linq;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthSettingsProvider : SettingsProvider {
        internal const string Path = "Project/RiseOn/Auth";
        private Vector2 scroll;
        private List<SettingsIssue> issues;
        private VisualElement root;
        private string manifestSnapshot;
        private bool policyValid;
        private AuthProfileCreation profilePolicy;
        private readonly SettingsTree tree = new();
        private bool active;
        private long generation;
        internal AuthSettingsProvider() : base(Path, SettingsScope.Project) { label = "Auth"; }
        [SettingsProvider] private static SettingsProvider Create() { return new AuthSettingsProvider(); }
        [MenuItem("RiseOn/Auth", priority = 1000)] internal static void Open() { SettingsService.OpenProjectSettings(Path); }
        public override void OnActivate(string searchContext, VisualElement rootElement) {
            root = rootElement; active = true; Refresh();
            EditorApplication.projectChanged += Refresh; Undo.undoRedoPerformed += Refresh;
            EditorUserBuildSettings.activeBuildTargetChanged += Refresh;
        }
        public override void OnDeactivate() {
            EditorApplication.projectChanged -= Refresh; Undo.undoRedoPerformed -= Refresh;
            EditorUserBuildSettings.activeBuildTargetChanged -= Refresh;
            tree.Dispose();
            active = false; ++generation; root = null; manifestSnapshot = null; policyValid = false;
        }
        private void Refresh() {
            ++generation;
            issues = AuthValidation.Issues(EditorUserBuildSettings.activeBuildTarget);
            manifestSnapshot = null; policyValid = false;
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) {
                try {
                    manifestSnapshot = File.ReadAllText(AuthValidation.Manifest);
                    policyValid = AuthProfilePolicy.TryRead(XDocument.Parse(manifestSnapshot), out profilePolicy, out _);
                } catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Xml.XmlException) { }
            }
            root?.MarkDirtyRepaint();
        }
        public override void OnGUI(string searchContext) { Draw(ref scroll, issues ?? new List<SettingsIssue>()); }
        private void Draw(ref Vector2 scroll, List<SettingsIssue> issues) {
            using var page = SettingsPage.Begin();
            SettingsIssue.Draw(issues);
            RiseOn.Bootstrap.Editor.BootSettingsNavigation.DrawLink(AuthSdk.Boot);
            var settings = Find();
            if (!settings && HelpBoxUtility.Draw("A new player is signed in when the game starts. Create settings to let them start as a guest.", MessageType.Info, new GUIContent("Create settings"))) settings = LoadOrCreate();
            if (settings) {
                tree.Begin(settings).Children[nameof(AuthSettings.signInNewPlayers)].Draw();
                tree.End();
            }
            using (var section = Section.Foldout("Auth.Platform", "Platform setup", "Use the vendor's own project settings.")) {
                if (section.Open) {
                    EditorGUILayout.HelpBox("AuthSdk.Boot uses the platform sign-in flow. Google default permits automatic profile creation; Defer suppresses that prompt. Neither choice forces interactive sign-in on every launch. Checking setup preserves the manifest.", MessageType.Info);
                    if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android) {
                        using (new EditorGUI.DisabledScope(!policyValid)) {
                            var snapshot = manifestSnapshot; var epoch = generation;
                            ChoiceFieldUtility.Value(new GUIContent("Google profile creation", policyValid ? "Stored in Google's manifest." : "Unavailable or invalid manifest. Check setup."),
                                new[] { ("Google default", AuthProfileCreation.GoogleDefault), ("Defer", AuthProfileCreation.Defer) }, profilePolicy, value => Choose(value, snapshot, epoch));
                        }
                    }
                    if (GUILayout.Button("Open Google Play Games setup")) AuthValidation.OpenGoogle();
                    if (GUILayout.Button("Open Apple Build Settings")) AuthValidation.OpenApple();
                    if (GUILayout.Button("Check setup")) Refresh();
                }
            }

            using (var section = Section.Foldout("Auth.Simulation", "Editor simulation", "Fixtures stay in UserSettings/RiseOn/AuthSimulation and never enter builds.")) {
                if (section.Open) {
                    var fixture = AuthSimulationSettings.instance;
                    DrawAccounts(fixture);
                    ChoiceFieldUtility.Enum(new GUIContent("Next connection"), fixture.scenario, value => fixture.Change("Change Auth simulation", () => fixture.scenario = value));
                    EditorGUILayout.HelpBox("The simulated device follows the active build target. Account changes reach a running game at once. Next connection applies to the next session.", MessageType.Info);
                    if (EditorApplication.isPlaying) {
                        if (GUILayout.Button("Reset simulated session")) AuthSimulation.Reset();
                        using (new EditorGUI.DisabledScope(AuthSimulation.Current?.IsWaiting is not true)) {
                            if (GUILayout.Button("Answer waiting sign-in")) AuthSimulation.Current.Complete(AuthScenario.Success);
                            if (GUILayout.Button("Cancel waiting sign-in")) AuthSimulation.Current.Complete(AuthScenario.Canceled);
                        }
                        if (GUILayout.Button("Replay last account event")) AuthSimulation.Current?.Duplicate();
                    }
                }
            }

            static void DrawAccounts(AuthSimulationSettings device) {
                var choices = new List<(string, string)> { ("Nobody", "") };
                foreach (var account in device.accounts) choices.Add((account.name, account.id));
                ChoiceFieldUtility.Value(new GUIContent("Signed in", "Who the player is on the simulated device."), choices, device.SignedIn?.id ?? "", id => {
                    if (device.accounts.Find(account => account.id == id) is { } picked) device.SignIn(picked);
                    else device.SignOut();
                });
                SimulatedAccount removed = null;
                for (var i = 0; i < device.accounts.Count; i++) {
                    var account = device.accounts[i];
                    using var row = new EditorGUILayout.HorizontalScope();
                    EditorGUI.BeginChangeCheck();
                    var name = EditorGUILayout.DelayedTextField(new GUIContent(i == 0 ? "Accounts" : " ", "The accounts on the simulated device."), account.name).Trim();
                    if (EditorGUI.EndChangeCheck() && name.Length > 0) device.Rename(account, name);
                    if (GUILayout.Button(new GUIContent("Remove", "Removing the account in use signs it out."), GUILayout.Width(64))) removed = account;
                }
                if (removed != null) device.Remove(removed);
                using (new EditorGUILayout.HorizontalScope()) {
                    EditorGUILayout.PrefixLabel(" ");
                    if (GUILayout.Button("Add account")) device.Add();
                }
            }
        }

        internal static AuthSettings Find() => SettingsAssetUtility.Find<AuthSettings>(AuthSettings.ResourceName);
        internal static AuthSettings LoadOrCreate() => SettingsAssetUtility.LoadOrCreate<AuthSettings>(AuthSettings.ResourceName);

        private void Choose(AuthProfileCreation policy, string snapshot, long epoch) {
            try {
                if (!active || !policyValid || snapshot == null || snapshot != manifestSnapshot || epoch != generation)
                    throw new IOException("This Auth settings choice is stale. Reopen or check setup before choosing a policy.");
                AuthValidation.Apply(policy, snapshot);
            }
            catch (Exception error) { UnityEngine.Debug.LogException(error); }
            finally { if (active) Refresh(); }
        }
    }

    [CustomEditor(typeof(AuthSettings))]
    internal sealed class AuthSettingsInspector : SettingsAssetInspector {
        protected override string PagePath => AuthSettingsProvider.Path;
    }
}