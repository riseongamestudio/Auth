using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthSimulationOverlay : IDisposable {
        private static readonly List<AuthSimulationOverlay> instances = new();
        private static AuthSimulationOverlay active;
        private IDisposable subscription;
        private GameObject host;
        private UIDocument document;
        private PanelSettings panel;
        private Label state;
        private bool exiting;
        private bool disposed;
        private float opacity;
        private double lastFrame;
        internal static void Show() {
            if (!Application.isPlaying || active != null) return;
            active = new AuthSimulationOverlay(); instances.Add(active); Build(active);

            static void Build(AuthSimulationOverlay context) {
                // Editor assemblies cannot supply attached MonoBehaviours; only Unity's runtime UIDocument is attached.
                context.host = new GameObject("Auth simulation (Editor only)"); UnityEngine.Object.DontDestroyOnLoad(context.host);
                context.panel = ScriptableObject.CreateInstance<PanelSettings>();
                context.panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Packages/com.riseon.auth/Editor/Simulation/AuthSimulation.tss");
                context.panel.sortingOrder = AuthSimulationSettings.instance.sortingOrder;
                context.document = context.host.AddComponent<UIDocument>(); context.document.panelSettings = context.panel;
                var root = context.document.rootVisualElement;
                root.style.position = Position.Absolute; root.style.left = 12; root.style.top = 12; root.style.width = 280;
                root.style.paddingLeft = root.style.paddingRight = root.style.paddingTop = root.style.paddingBottom = 10;
                root.style.backgroundColor = EditorGUIUtility.isProSkin ? new Color(.16f,.16f,.16f,.97f) : new Color(.9f,.9f,.9f,.97f);
                root.style.color = EditorGUIUtility.isProSkin ? Color.white : Color.black;
                root.style.opacity = 0;
                root.Add(new Label("AUTH SIMULATION · Editor only"));
                context.state = new Label(); context.state.style.whiteSpace = WhiteSpace.Normal; root.Add(context.state);
                Add(root, "Connect / retry", async () => { await AuthSdk.ConnectAsync(); });
                Add(root, "Complete pending: success", () => AuthSimulation.Current?.Complete(AuthScenario.Success));
                Add(root, "Complete pending: cancel", () => AuthSimulation.Current?.Complete(AuthScenario.Canceled));
                Add(root, "Switch simulated account", () => AuthSimulation.Current?.Switch());
                Add(root, "Lose authentication", () => AuthSimulation.Current?.Lose());
                Add(root, "Replay duplicate event", () => AuthSimulation.Current?.Duplicate());
                Add(root, "Hide simulation controls", Close);
                context.subscription = AuthSdk.ObserveState(value => context.state.text = $"{value.Platform} · {value.Status}\nGeneration {value.Generation} · Version {value.Version}\n{value.Error}");
                context.lastFrame = EditorApplication.timeSinceStartup;
                EditorApplication.update += context.Update;
                static void Add(VisualElement root, string text, Action action) { root.Add(new Button(() => { try { action(); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }) { text = text }); }
            }
        }
        internal static void Close() {
            if (active == null) return;
            active.exiting = true; active.subscription?.Dispose(); active.subscription = null;
            active.document?.rootVisualElement.SetEnabled(false); active = null;
        }
        internal static void Stop() { foreach (var overlay in instances.ToArray()) overlay.Dispose(); }
        private void Update() {
            if (host == null || !Application.isPlaying) { Dispose(); return; }
            var now = EditorApplication.timeSinceStartup;
            opacity = Mathf.MoveTowards(opacity, exiting ? 0 : 1, (float)(now - lastFrame) * 5); lastFrame = now;
            document.rootVisualElement.style.opacity = opacity;
            if (exiting && opacity <= 0) Dispose();
        }
        public void Dispose() {
            if (disposed) return;
            disposed = true; EditorApplication.update -= Update; subscription?.Dispose(); instances.Remove(this);
            if (active == this) active = null;
            if (host != null) Destroy(host);
            if (panel != null) Destroy(panel);
            static void Destroy(UnityEngine.Object value) { if (Application.isPlaying) UnityEngine.Object.Destroy(value); else UnityEngine.Object.DestroyImmediate(value); }
        }
    }
}