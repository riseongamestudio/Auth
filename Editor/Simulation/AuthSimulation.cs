using System;
using System.IO;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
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
            AuthSdk.editorAccountScreen = OpenAccountScreen;
            AuthSdk.editorStopped = AuthSimulationOverlay.Close;
        }

        // False on Android without an account, where Google's screen closes at once and the player gets the web page.
        private static async UniTask<bool> OpenAccountScreen() {
            var android = Platform is AuthPlatform.Android;
            if (android && AuthSimulationSettings.instance.accounts.Count == 0) return false;
            // Batch mode has nobody to close the screen.
            if (Application.isBatchMode) return true;
            if (android) await new PlayGamesSettingsStandIn().ShowAsync();
            else if (await GameCenterGuide.ShowAsync(true)) await new GameCenterSettingsStandIn().ShowAsync();
            return true;
        }

        private static void Stop() { AuthSdk.Shutdown(); AuthSimulationOverlay.Stop(); Current = null; }
        internal static void Reset() { AuthSdk.Shutdown(); Current = null; Install(); }
    }
}