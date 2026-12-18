﻿﻿using System;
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
            using (var section = Section.Foldout("Auth.Boot", "Bootstrap", "Add AuthSdk.Boot once to your explicit boot plan.")) {
                if (section.Open) {
                    EditorGUILayout.HelpBox("Add AuthSdk.Boot once to the boot plan. LocalOnly completes as Degraded and keeps local play available.", MessageType.Info);
                    if (GUILayout.Button("Open Bootstrap")) { SettingsService.OpenProjectSettings("Project/RiseOn/Bootstrap"); GUIUtility.ExitGUI(); }
                }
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

            using (var section = Section.Foldout("Auth.Simulation", "Editor simulation", "Fixtures stay in Library/RiseOn/AuthSimulation and never enter builds.")) {
                if (section.Open) {
                    var fixture = AuthSimulationSettings.instance;
                    ChoiceFieldUtility.Value(new GUIContent("Platform"), new[] { ("Android", AuthPlatform.Android), ("iOS", AuthPlatform.IOS) }, fixture.platform, value => Change(fixture, () => fixture.platform = value));
                    ChoiceFieldUtility.Enum(new GUIContent("Next connection"), fixture.scenario, value => Change(fixture, () => fixture.scenario = value));
                    EditorGUI.BeginChangeCheck();
                    var order = EditorGUILayout.IntField(new GUIContent("Overlay order", "Native simulation range: 30000–32767."), fixture.sortingOrder);
                    if (EditorGUI.EndChangeCheck()) Change(fixture, () => fixture.sortingOrder = Mathf.Clamp(order, 30000, 32767));
                    EditorGUILayout.HelpBox("Fixtures apply to the next session. Enter Play Mode and run AuthSdk.Boot to show the simulation controls. ConnectAsync retries an existing session.", MessageType.Info);
                    if (EditorApplication.isPlaying && GUILayout.Button("Reset simulated session")) AuthSimulation.Reset();
                }
            }

            static void Change(AuthSimulationSettings fixture, Action action) { Undo.RecordObject(fixture, "Change Auth simulation"); action(); fixture.Store(); }
        }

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
}