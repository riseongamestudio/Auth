using RiseOn.Core;

namespace RiseOn.Auth {
    public sealed class AuthState {
        public AuthStatus Status { get; }
        public AuthPlatform Platform { get; }
        public AuthPlayer Self { get; }
        /// <summary>Success unless <see cref="Error"/> is set.</summary>
        public AuthCode Code { get; }
        public ResultError Error { get; }
        public long Generation { get; }
        public long Version { get; }
        internal AuthState(AuthStatus status, AuthPlatform platform, AuthPlayer self, AuthCode code, ResultError error, long generation, long version) {
            Status = status; Platform = platform; Self = self; Code = code; Error = error; Generation = generation; Version = version;
        }
        internal static AuthState Initial(long generation = 0) { return new(AuthStatus.NotStarted, AuthPlatform.Unsupported, null, AuthCode.Success, null, generation, 0); }
    }
}