using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    internal sealed class SimulationPlatform : IAuthPlatform {
        private readonly AuthScenario scenario;
        private Action<NativeState> pending;
        private NativeState native = new();
        internal Func<UniTask<SimulatedAccount>> choose;
        private AuthSignInStandIn screen;
        private AuthGreetingStandIn greeting;
        private bool answered;
        private bool disposed;

        internal int Connects { get; private set; }
        internal bool Manual { get; private set; }
        public AuthPlatform Platform { get; }
        public event Action<NativeState> Changed;
        public bool? Choice { get => SignInChoice.Last; set => SignInChoice.Last = value; }

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        internal SimulationPlatform(AuthPlatform platform, AuthScenario scenario) {
            if (platform is not (AuthPlatform.Android or AuthPlatform.IOS)) throw new ArgumentOutOfRangeException(nameof(platform));
            Platform      = platform;
            this.scenario = scenario;
        }

        public void Connect(bool manual, Action<NativeState> completed) {
            ++Connects;
            Manual  = manual;
            pending = completed;
            if (scenario is AuthScenario.NoCallback) return;
            if (Application.isBatchMode) Finish();
            else EditorApplication.delayCall += Finish;

            void Finish() {
                if (disposed || pending == null) return;
                if (scenario is AuthScenario.Success && !manual && Device.SignedIn == null) Answer(SignedOut());
                else if (scenario is AuthScenario.Success && manual && Device.SignedIn == null && (choose != null || !Application.isBatchMode)) SignIn().Forget();
                else Complete(scenario);
            }
        }

        private async UniTaskVoid SignIn() {
            SimulatedAccount selected;
            if (choose != null) selected = await choose();
            else {
                screen = new AuthSignInStandIn();
                selected = await screen.ChooseAsync();
                screen = null;
            }
            if (disposed || pending == null) return;
            if (selected == null) { Complete(AuthScenario.Canceled); return; }
            if (!Device.accounts.Contains(selected)) { Complete(AuthScenario.Canceled); return; }
            Device.SignIn(selected);
            Answer(OnDevice());
        }

        internal bool IsWaiting => pending != null;

        internal void Complete(AuthScenario outcome) {
            if (disposed || pending == null) return;
            screen?.Cancel();
            if (outcome is AuthScenario.Success && Device.SignedIn == null && Device.accounts.Count > 0) Device.SignIn(Device.accounts[0]);
            Answer(outcome switch {
                AuthScenario.Success            => OnDevice(),
                AuthScenario.Canceled           => new(AuthCode.Canceled, new("Connect", "Simulation: platform UI canceled.", "Simulation", "Canceled")),
                AuthScenario.InternalError      => new(AuthCode.AuthenticationFailed, new("Connect", "Simulation: native InternalError; no missing-account inference.", "Simulation", "InternalError")),
                AuthScenario.NativeBusy         => new(AuthCode.Unavailable, new("Connect", "Simulation: native UI busy.", "Simulation", "Busy")),
                AuthScenario.ConfigurationError => new(AuthCode.Configuration, new("Connect", "Simulation: invalid configuration.", "Simulation", "Configuration")),
                _                               => native
            });
        }

        /// <summary>Tells the game when the account on the device is no longer the one it knows.</summary>
        internal void Follow() {
            if (disposed || !answered || pending != null) return;
            var now = OnDevice();
            if (now.id == native.id && now.name == native.name) return;
            native = now;
            Changed?.Invoke(native);
        }

        internal void Duplicate() { Changed?.Invoke(native); }
        public NativeState Read() { return native; }
        public UniTask<NativeState> Refresh() { return UniTask.FromResult(native); }
        public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }

        public void Dispose() {
            disposed = true;
            screen?.Cancel();
            greeting?.Dismiss();
            pending  = null;
            Changed  = null;
        }

        private void Answer(NativeState state) {
            native   = state;
            answered = true;
            var callback = pending;
            pending = null;
            callback(native);
            if (!disposed && !Application.isBatchMode && native.id != null) {
                greeting?.Dismiss();
                greeting = new AuthGreetingStandIn(native.name);
                greeting.PresentAsync().Forget();
            }
        }

        private NativeState OnDevice() => Device.SignedIn is { } account ? new(account.id, account.name) : SignedOut();

        // In the words of the real adapters.
        private NativeState SignedOut() => new(AuthCode.AuthenticationFailed, Platform is AuthPlatform.IOS
            ? new("ReadState", "Game Center is not authenticated. Sign in to Game Center in the device settings.")
            : new("ReadState", "Play Games is not authenticated.", "GooglePlayGames.AuthenticationResult", "NotAuthenticated"));
    }
}