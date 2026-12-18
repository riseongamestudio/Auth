﻿﻿using System;
using System.IO;
using System.Threading.Tasks;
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
                AuthScenario.Canceled => new(error: new(AuthCode.Canceled, "Connect", Platform, "Simulation: platform UI canceled.", "Simulation", "Canceled")),
                AuthScenario.InternalError => new(error: new(AuthCode.AuthenticationFailed, "Connect", Platform, "Simulation: native InternalError; no missing-account inference.", "Simulation", "InternalError")),
                AuthScenario.NativeBusy => new(error: new(AuthCode.Unavailable, "Connect", Platform, "Simulation: native UI busy.", "Simulation", "Busy")),
                AuthScenario.ConfigurationError => new(error: new(AuthCode.Configuration, "Connect", Platform, "Simulation: invalid configuration.", "Simulation", "Configuration")),
                _ => native
            };
            var callback = pending; pending = null; callback?.Invoke(native);
        }
        internal void Switch() { native = new("simulation-other", "Other simulated player"); Changed?.Invoke(native); }
        internal void Lose() { native = new(error: new(AuthCode.AuthenticationFailed, "AuthChanged", Platform, "Simulation: native authentication lost.")); Changed?.Invoke(native); }
        internal void Duplicate() { Changed?.Invoke(native); }
        public NativeState Read() { return native; }
        public Task<NativeState> Refresh() { return Task.FromResult(native); }
        public Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player) { return Task.FromResult(AuthResult<AuthPhoto>.Success(null)); }
        public void Dispose() { disposed = true; pending = null; Changed = null; }
    }
}