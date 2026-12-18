﻿﻿using System;
using System.Threading.Tasks;

namespace RiseOn.Auth {
    internal sealed class UnsupportedPlatform : IAuthPlatform {
        public AuthPlatform Platform => AuthPlatform.Unsupported;
        public event Action<NativeState> Changed { add { } remove { } }
        public NativeState Read() { return new(error: new(AuthCode.Unsupported, "Connect", Platform, "This platform is not supported.")); }
        public void Connect(bool manual, Action<NativeState> completed) { completed(Read()); }
        public Task<NativeState> Refresh() { return Task.FromResult(Read()); }
        public Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player) { return Task.FromResult(AuthResult<AuthPhoto>.Failure(Read().error)); }
        public void Dispose() { }
    }
}