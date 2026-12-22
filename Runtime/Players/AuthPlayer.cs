using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    public sealed class AuthPlayer {
        public AuthPlatform Platform { get; }
        public string Id { get; }
        public string DisplayName { get; }
        public long Generation { get; }
        internal readonly Func<UniTask<Result<AuthPhoto, AuthCode>>> photo;
        internal AuthPlayer(AuthPlatform platform, string id, string displayName, long generation, Func<UniTask<Result<AuthPhoto, AuthCode>>> photo = null) {
            Platform = platform; Id = id; DisplayName = displayName; Generation = generation; this.photo = photo;
        }
        /// <summary>Use only opaque IDs received from this platform's SDK in the current session.<br/>
        /// A consumer adapter may supply a managed photo loader; it owns and releases its native handle after the await.</summary>
        public static AuthPlayer FromPlatformId(AuthPlatform platform, string id, long generation, string displayName = null, Func<UniTask<Result<AuthPhoto, AuthCode>>> loadPhoto = null) {
            if (platform is not (AuthPlatform.Android or AuthPlatform.IOS) || string.IsNullOrWhiteSpace(id)) throw new ArgumentException("A platform player ID is required.");
            return new(platform, id, displayName, generation, loadPhoto);
        }
        /// <summary>Canceling the waiter does not cancel a native photo request. A missing photo succeeds with null.</summary>
        public UniTask<Result<AuthPhoto, AuthCode>> LoadPhotoAsync(CancellationToken token = default) { return AuthSdk.LoadPhotoAsync(this, token); }
    }
}