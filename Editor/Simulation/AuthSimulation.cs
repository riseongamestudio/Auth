using System;
using System.IO;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    [InitializeOnLoad]
    internal static class AuthSimulation {
        internal static SimulationPlatform Current { get; private set; }

        /// <summary>The active build target's, as every stand-in is.</summary>
        internal static AuthPlatform Platform => EditorUserBuildSettings.activeBuildTarget is BuildTarget.Android ? AuthPlatform.Android : AuthPlatform.IOS;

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
            AuthSdk.editorPlatform = () => Current = new SimulationPlatform(Platform, AuthSimulationSettings.instance.scenario);
            AuthSdk.editorStarted = AuthSimulationOverlay.Show;
            AuthSdk.editorAccountSettings = OpenAccountSettings;
            AuthSdk.editorStopped = AuthSimulationOverlay.Close;
        }

        // False where the player gets the web page: on iOS 26 and newer, and on Android without an account, where Google's screen closes at once.
        private static async UniTask<bool> OpenAccountSettings() {
            if (Platform is not AuthPlatform.Android || AuthSimulationSettings.instance.accounts.Count == 0) return false;
            // Batch mode has nobody to close the screen.
            if (Application.isBatchMode) return true;
            await new PlayGamesSettingsStandIn().ShowAsync();
            return true;
        }

        private static void Stop() { AuthSdk.Shutdown(); AuthSimulationOverlay.Stop(); Current = null; }
        internal static void Reset() { AuthSdk.Shutdown(); Current = null; Install(); }
    }
}