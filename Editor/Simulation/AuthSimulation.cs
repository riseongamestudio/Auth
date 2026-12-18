﻿﻿using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    [InitializeOnLoad]
    internal static class AuthSimulation {
        internal static SimulationPlatform Current { get; private set; }
        static AuthSimulation() {
            Install();
            EditorApplication.playModeStateChanged += Changed;
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            Undo.undoRedoPerformed += SaveUndo;

            static void SaveUndo() {
                var fixture = AuthSimulationSettings.instance;
                if (EditorUtility.IsDirty(fixture)) fixture.Store();
            }

            static void Changed(PlayModeStateChange change) {
                if (change is PlayModeStateChange.ExitingPlayMode) Stop();
                if (change is PlayModeStateChange.EnteredPlayMode) Install();
            }
        }

        internal static void Install() {
            AuthSdk.editorPlatform = () => Current = new SimulationPlatform(AuthSimulationSettings.instance.platform, AuthSimulationSettings.instance.scenario);
            AuthSdk.editorStarted = AuthSimulationOverlay.Show;
            AuthSdk.editorStopped = AuthSimulationOverlay.Close;
        }
        private static void Stop() { AuthSdk.Shutdown(); AuthSimulationOverlay.Stop(); Current = null; }
        internal static void Reset() { AuthSdk.Shutdown(); Current = null; Install(); }
    }
}