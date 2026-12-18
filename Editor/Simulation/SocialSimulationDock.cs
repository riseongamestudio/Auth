﻿﻿using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    // Dependent packs opt into one Editor-only surface; each owns its controls and lifecycle.
    internal sealed class SocialSimulationDock : IDisposable {
        private static readonly List<SocialSimulationDock> entries = new();
        private static GameObject host;
        private static PanelSettings panel;
        private static VisualElement tabs;
        private static ScrollView body;
        private static SocialSimulationDock selected;
        private static bool raised;
        private readonly Button tab;
        private readonly int order;
        internal VisualElement Root { get; } = new();
        internal bool IsAlive => host != null;
        private SocialSimulationDock(string name, int order) {
            this.order = Mathf.Clamp(order, 30000, 32767);
            tab = new Button(Activate) { text = name, tooltip = "Select " + name + " simulation controls" };
            tab.style.flexGrow = 1; tab.style.flexBasis = 0;
            tabs.Add(tab); body.Add(Root); entries.Add(this); Activate();
        }
        internal static SocialSimulationDock Open(string name, int order) {
            if (host == null) {
                raised = false;
                host = new GameObject("Social simulation dock (Editor only)"); UnityEngine.Object.DontDestroyOnLoad(host);
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Packages/com.riseon.auth/Editor/Simulation/AuthSimulation.tss");
                var document = host.AddComponent<UIDocument>(); document.panelSettings = panel;
                var root = document.rootVisualElement;
                root.pickingMode = PickingMode.Ignore;
                var dock = new VisualElement { name = "social-simulation-dock", pickingMode = PickingMode.Position };
                dock.style.position = Position.Absolute; dock.style.left = 12; dock.style.top = 12;
                dock.style.width = 420; dock.style.maxWidth = Length.Percent(95); dock.style.maxHeight = Length.Percent(92);
                dock.style.paddingLeft = dock.style.paddingRight = dock.style.paddingTop = dock.style.paddingBottom = 10;
                dock.style.backgroundColor = EditorGUIUtility.isProSkin ? new Color(.16f, .16f, .16f, .98f) : new Color(.9f, .9f, .9f, .98f);
                dock.style.color = EditorGUIUtility.isProSkin ? Color.white : Color.black;
                dock.AddToClassList(EditorGUIUtility.isProSkin ? "social-simulation-dark" : "social-simulation-light");
                dock.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Packages/com.riseon.auth/Editor/Simulation/SocialSimulationDock.uss"));
                RiseOn.Core.UIToolkitTheme.Apply(dock, EditorGUIUtility.isProSkin);
                root.Add(dock);
                tabs = new VisualElement { name = "simulation-tabs" }; tabs.style.flexDirection = FlexDirection.Row; dock.Add(tabs);
                dock.Add(new Button(() => { raised = true; panel.sortingOrder = 32767; }) { text = "Bring controls forward", tooltip = "Raise this simulation dock to order 32767" });
                body = new ScrollView(ScrollViewMode.Vertical); body.style.flexShrink = 1; dock.Add(body);
            }
            return new SocialSimulationDock(name, order);
        }
        internal void Activate() {
            selected = this; panel.sortingOrder = raised ? 32767 : order;
            foreach (var entry in entries) {
                entry.Root.style.display = entry == this ? DisplayStyle.Flex : DisplayStyle.None;
                entry.tab.style.borderBottomWidth = entry == this ? 3 : 0;
                entry.tab.style.borderBottomColor = EditorGUIUtility.isProSkin ? new Color(.35f, .65f, 1) : new Color(.1f, .35f, .65f);
                entry.tab.tooltip = entry == this ? "Selected simulation" : "Select simulation controls";
            }
        }
        public void Dispose() {
            Root.RemoveFromHierarchy(); tab.RemoveFromHierarchy(); entries.Remove(this);
            if (entries.Count > 0) { if (selected == this) entries[0].Activate(); return; }
            selected = null; raised = false;
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
            if (panel != null) UnityEngine.Object.DestroyImmediate(panel);
            host = null; panel = null; tabs = null; body = null;
        }
    }
}