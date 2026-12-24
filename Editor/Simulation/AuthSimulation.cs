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

        // False where the device shows nothing: Google's screen closes at once without an account, and Apple's needs a signed-in player.
        private static async UniTask<bool> OpenAccountSettings() {
            var device  = AuthSimulationSettings.instance;
            var android = Platform is AuthPlatform.Android;
            if (android ? device.accounts.Count == 0 : device.SignedIn == null) return false;
            // Batch mode has nobody to close the screen.
            if (Application.isBatchMode) return true;
            await (android ? new PlayGamesSettingsStandIn().ShowAsync() : new GameCenterStandIn().ShowAsync());
            return true;
        }

        private static void Stop() { AuthSdk.Shutdown(); AuthSimulationOverlay.Stop(); Current = null; }
        internal static void Reset() { AuthSdk.Shutdown(); Current = null; Install(); }
    }
}