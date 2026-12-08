using System;
using System.Collections.Generic;
using RiseOn.Utils.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthSettingsProvider : SettingsProvider {
        internal const string Path = "Project/RiseOn/Auth";
        private Vector2 scroll;
        private List<SettingsIssue> issues;
        private VisualElement root;
        internal AuthSettingsProvider() : base(Path, SettingsScope.Project) { label = "Auth"; }
        [SettingsProvider] private static SettingsProvider Create() { return new AuthSettingsProvider(); }
        [MenuItem("RiseOn/Auth/Settings")] internal static void Open() { SettingsService.OpenProjectSettings(Path); }
        public override void OnActivate(string searchContext, VisualElement rootElement) {
            root = rootElement; Refresh();
            EditorApplication.projectChanged += Refresh; Undo.undoRedoPerformed += Refresh;
        }
        public override void OnDeactivate() {
            EditorApplication.projectChanged -= Refresh; Undo.undoRedoPerformed -= Refresh; root = null;
        }
        private void Refresh() {
            issues = AuthValidation.Issues(EditorUserBuildSettings.activeBuildTarget);
            root?.MarkDirtyRepaint();
        }
        public override void OnGUI(string searchContext) { Draw(ref scroll, issues ?? AuthValidation.Issues(EditorUserBuildSettings.activeBuildTarget)); }
        internal static void Draw(ref Vector2 scroll, List<SettingsIssue> issues) {
            var previous = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(EditorGUIUtility.currentViewWidth * .4f, 100, 150);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            SettingsIssue.Draw(issues);
            using (var section = Section.Foldout("Auth.Platform", "Platform setup", "Use the vendor's own project settings.")) {
                if (section.Open) {
                    EditorGUILayout.HelpBox("Auth connects through AuthSdk.Boot. Only the platform provides sign-in UI. Profile suppression defers profile creation, not automatic sign-in, welcome UI, or Play Games history.", MessageType.Info);
                    if (GUILayout.Button("Open Google Play Games setup")) AuthValidation.OpenGoogle();
                    if (GUILayout.Button("Open Apple Build Settings")) AuthValidation.OpenApple();
                    if (GUILayout.Button("Check setup")) { issues.Clear(); issues.AddRange(AuthValidation.Issues(EditorUserBuildSettings.activeBuildTarget)); }
                }
            }
            using (var section = Section.Foldout("Auth.Boot", "Boot", "Add AuthSdk.Boot once to your explicit boot plan.")) {
                if (section.Open) {
                    EditorGUILayout.HelpBox("Add AuthSdk.Boot once to the boot plan. LocalOnly completes as Degraded and keeps local play available.", MessageType.Info);
                    if (GUILayout.Button("Open boot plan")) SettingsService.OpenProjectSettings("Project/RiseOn/Bootstrapper");
                }
            }
            using (var section = Section.Foldout("Auth.Simulation", "Editor simulation", "Fixtures stay in Library/RiseOn/AuthSimulation and never enter builds.")) {
                if (section.Open) {
                    var fixture = AuthSimulationSettings.instance;
                    ChoiceFieldUtils.Value(new GUIContent("Platform"), new[] { ("Android", AuthPlatform.Android), ("iOS", AuthPlatform.IOS) }, fixture.platform, value => Change(fixture, () => fixture.platform = value));
                    ChoiceFieldUtils.Enum(new GUIContent("Next connection"), fixture.scenario, value => Change(fixture, () => fixture.scenario = value));
                    EditorGUI.BeginChangeCheck();
                    var order = EditorGUILayout.IntField(new GUIContent("Overlay order", "Native simulation range: 30000–32767."), fixture.sortingOrder);
                    if (EditorGUI.EndChangeCheck()) Change(fixture, () => fixture.sortingOrder = Mathf.Clamp(order, 30000, 32767));
                    EditorGUILayout.HelpBox("Fixtures apply to the next session. Enter Play Mode and run AuthSdk.Boot to show the simulation controls. ConnectAsync retries an existing session.", MessageType.Info);
                    if (EditorApplication.isPlaying && GUILayout.Button("Reset simulated session")) AuthSimulation.Reset();
                }
            }
            EditorGUILayout.EndScrollView(); EditorGUIUtility.labelWidth = previous;

            static void Change(AuthSimulationSettings fixture, Action action) { Undo.RecordObject(fixture, "Change Auth simulation"); action(); fixture.Store(); }
        }

    }
}