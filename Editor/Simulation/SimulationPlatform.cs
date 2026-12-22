using System;
using System.IO;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    internal sealed class SimulationPlatform : IAuthPlatform {
        private readonly AuthScenario scenario;
        private Action<NativeState> pending;
        private NativeState native = new();
        private bool disposed;
        internal int Connects { get; private set; }
        internal bool Manual { get; private set; }
        public AuthPlatform Platform { get; }
        public event Action<NativeState> Changed;
        internal SimulationPlatform(AuthPlatform platform, AuthScenario scenario) {
            if (platform is not (AuthPlatform.Android or AuthPlatform.IOS)) throw new ArgumentOutOfRangeException(nameof(platform));
            Platform = platform; this.scenario = scenario;
        }
        public void Connect(bool manual, Action<NativeState> completed) {
            ++Connects; Manual = manual; pending = completed;
            if (scenario is AuthScenario.NoCallback) return;
            EditorApplication.delayCall += () => { if (!disposed) Complete(scenario); };
        }
        internal void Complete(AuthScenario outcome) {
            if (disposed || pending == null) return;
            native = outcome switch {
                AuthScenario.Success => new("simulation-self", "Simulated player"),
                AuthScenario.Canceled => new(AuthCode.Canceled, new("Connect", "Simulation: platform UI canceled.", "Simulation", "Canceled")),
                AuthScenario.InternalError => new(AuthCode.AuthenticationFailed, new("Connect", "Simulation: native InternalError; no missing-account inference.", "Simulation", "InternalError")),
                AuthScenario.NativeBusy => new(AuthCode.Unavailable, new("Connect", "Simulation: native UI busy.", "Simulation", "Busy")),
                AuthScenario.ConfigurationError => new(AuthCode.Configuration, new("Connect", "Simulation: invalid configuration.", "Simulation", "Configuration")),
                _ => native
            };
            var callback = pending; pending = null; callback?.Invoke(native);
        }
        internal void Switch() { native = new("simulation-other", "Other simulated player"); Changed?.Invoke(native); }
        internal void Lose() { native = new(AuthCode.AuthenticationFailed, new("AuthChanged", "Simulation: native authentication lost.")); Changed?.Invoke(native); }
        internal void Duplicate() { Changed?.Invoke(native); }
        public NativeState Read() { return native; }
        public UniTask<NativeState> Refresh() { return UniTask.FromResult(native); }
        public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success)); }
        public void Dispose() { disposed = true; pending = null; Changed = null; }
    }
}