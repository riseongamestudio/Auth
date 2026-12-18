﻿﻿using System;
using System.Threading.Tasks;

namespace RiseOn.Auth {
    internal sealed class NotSetUpPlatform : IAuthPlatform {
        internal const string Message = "Google Play Games is not set up in this build";
        public AuthPlatform Platform => AuthPlatform.Android;
        public event Action<NativeState> Changed { add { } remove { } }
        public NativeState Read() { return new(error: new(AuthCode.Configuration, "Connect", Platform, Message)); }
        public void Connect(bool manual, Action<NativeState> completed) { completed(Read()); }
        public Task<NativeState> Refresh() { return Task.FromResult(Read()); }
        public Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player) { return Task.FromResult(AuthResult<AuthPhoto>.Failure(Read().error)); }
        public void Dispose() { }
    }
}