﻿﻿using System;

namespace RiseOn.Auth {
    public sealed class AuthState {
        public AuthStatus Status { get; }
        public AuthPlatform Platform { get; }
        public AuthPlayer Self { get; }
        public AuthError Error { get; }
        public long Generation { get; }
        public long Version { get; }
        internal AuthState(AuthStatus status, AuthPlatform platform, AuthPlayer self, AuthError error, long generation, long version) {
            Status = status; Platform = platform; Self = self; Error = error; Generation = generation; Version = version;
        }
        internal static AuthState Initial(long generation = 0) { return new(AuthStatus.NotStarted, AuthPlatform.Unsupported, null, null, generation, 0); }
    }
}