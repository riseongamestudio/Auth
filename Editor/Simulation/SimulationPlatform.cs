using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEditor;

namespace RiseOn.Auth.Editor {
    internal sealed class SimulationPlatform : IAuthPlatform {
        private readonly AuthScenario scenario;
        private Action<NativeState> pending;
        private NativeState native = new();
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
            EditorApplication.delayCall += () => {
                if (disposed || pending == null) return;
                // Only a sign-in that the player asked for signs somebody in.
                if (scenario is AuthScenario.Success && !manual && Device.SignedIn == null) Answer(SignedOut());
                else Complete(scenario);
            };
        }

        internal void Complete(AuthScenario outcome) {
            if (disposed || pending == null) return;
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
            if (disposed || !answered) return;
            var now = OnDevice();
            if (now.id == native.id && now.name == native.name) return;
            native = now;
            Changed?.Invoke(native);
        }

        /// <summary>Signs in with the next account of the device.</summary>
        internal void Switch() {
            var accounts = Device.accounts;
            if (accounts.Count > 0) Device.SignIn(accounts[(accounts.IndexOf(Device.SignedIn) + 1) % accounts.Count]);
        }

        internal void Duplicate() { Changed?.Invoke(native); }
        public NativeState Read() { return native; }
        public UniTask<NativeState> Refresh() { return UniTask.FromResult(native); }
        public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }

        public void Dispose() {
            disposed = true;
            pending  = null;
            Changed  = null;
        }

        private void Answer(NativeState state) {
            native   = state;
            answered = true;
            var callback = pending;
            pending = null;
            callback(native);
        }

        private NativeState OnDevice() => Device.SignedIn is { } account ? new(account.id, account.name) : SignedOut();

        // In the words of the real adapters.
        private NativeState SignedOut() => new(AuthCode.AuthenticationFailed, Platform is AuthPlatform.IOS
            ? new("ReadState", "Game Center is not authenticated. Sign in to Game Center in the device settings.")
            : new("ReadState", "Play Games is not authenticated.", "GooglePlayGames.AuthenticationResult", "NotAuthenticated"));
    }
}