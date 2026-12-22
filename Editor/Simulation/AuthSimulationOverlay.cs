using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthSimulationOverlay : IDisposable {
        private static readonly List<AuthSimulationOverlay> instances = new();
        private static AuthSimulationOverlay active;
        private Action<AuthState> subscription;
        private SocialSimulationDock dock;
        private Label state;
        private bool exiting;
        private bool disposed;
        private float opacity;
        private double lastFrame;
        internal static void Show() {
            if (!Application.isPlaying) return;
            if (active != null) { active.dock.Activate(); return; }
            active = new AuthSimulationOverlay(); instances.Add(active); Build(active);

            static void Build(AuthSimulationOverlay context) {
                context.dock = SocialSimulationDock.Open("Auth", AuthSimulationSettings.instance.sortingOrder);
                var root = context.dock.Root;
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
                context.subscription = value => context.state.text = $"{value.Platform} · {value.Status}\nGeneration {value.Generation} · Version {value.Version}\n{value.Error}";
                AuthSdk.StateChanged += context.subscription; context.subscription(AuthSdk.State);
                context.lastFrame = EditorApplication.timeSinceStartup;
                EditorApplication.update += context.Update;
                static void Add(VisualElement root, string text, Action action) { root.Add(new Button(() => { try { action(); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }) { text = text }); }
            }
        }
        internal static void Close() {
            if (active == null) return;
            active.exiting = true; AuthSdk.StateChanged -= active.subscription; active.subscription = null;
            active.dock?.Root.SetEnabled(false); active = null;
        }
        internal static void Stop() { foreach (var overlay in instances.ToArray()) overlay.Dispose(); }
        private void Update() {
            if (!dock.IsAlive || !Application.isPlaying) { Dispose(); return; }
            var now = EditorApplication.timeSinceStartup;
            opacity = Mathf.MoveTowards(opacity, exiting ? 0 : 1, (float)(now - lastFrame) * 5); lastFrame = now;
            dock.Root.style.opacity = opacity;
            if (exiting && opacity <= 0) Dispose();
        }
        public void Dispose() {
            if (disposed) return;
            disposed = true; EditorApplication.update -= Update; AuthSdk.StateChanged -= subscription; instances.Remove(this);
            if (active == this) active = null;
            dock.Dispose();
        }
    }
}