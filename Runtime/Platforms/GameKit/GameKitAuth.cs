#if UNITY_IOS
using System;
using Apple.Core.Runtime;
using Apple.GameKit;
using Cysharp.Threading.Tasks;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Auth {
    internal sealed class GameKitAuth : IAuthPlatform {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Install() { AuthSdk.gameKitPlatform = () => new GameKitAuth(); }
        private bool disposed;
        private bool listening;
        private NativeState last = new();
        public AuthPlatform Platform => AuthPlatform.IOS;
        public event Action<NativeState> Changed;
        public void Connect(bool manual, Action<NativeState> completed) {
            if (!listening) {
                GKLocalPlayer.AuthenticateUpdate += Updated;
                GKLocalPlayer.AuthenticateError += AuthenticationFailed;
                listening = true;
            }
            GKAccessPoint.Shared.IsActive = false;
            Authenticate(this, completed);

            static async void Authenticate(GameKitAuth context, Action<NativeState> completed) {
                NativeState state;
                try { await GKLocalPlayer.Authenticate(); state = context.Read(); }
                catch (GameKitException error) { state = Failed(error.NSError, "Connect"); }
                catch (Exception error) { state = new(AuthCode.Configuration, new("Connect", string.IsNullOrWhiteSpace(error.Message) ? "Game Center sign-in failed. Check the GameKit setup." : error.Message, vendorCode: error.GetType().FullName, exception: error)); }
                AuthThread.Post(() => { if (!context.disposed) { context.last = state; completed(state); } });
            }
        }
        private void Updated(GKLocalPlayer player) {
            AuthThread.Post(() => { if (!disposed) { GKAccessPoint.Shared.IsActive = false; last = Read(); Changed?.Invoke(last); } });
        }
        private void AuthenticationFailed(NSError error) {
            // Copy managed error data before the vendor can release its callback-owned NSError.
            var state = Failed(error, "Connect");
            AuthThread.Post(() => { if (!disposed) { last = state; Changed?.Invoke(state); } });
        }
        public NativeState Read() {
            var player = GKLocalPlayer.Local;
            return player.IsAuthenticated ? new(player.GamePlayerId, player.DisplayName) : last.error != null ? new(last.code, last.error) : new(AuthCode.AuthenticationFailed, new("ReadState", "Game Center is not authenticated. Sign in to Game Center in the device settings."));
        }
        public UniTask<NativeState> Refresh() { return UniTask.FromResult(Read()); }
        public async UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) {
            if (GKLocalPlayer.Local.GamePlayerId != player.Id) return Result<AuthPhoto, AuthCode>.Failure(AuthCode.InvalidPlayer, new("LoadPhoto", "A nonlocal Game Center player requires its owning adapter's photo loader."));
            Texture2D texture = null;
            try {
                texture = await GKLocalPlayer.Local.LoadPhoto(GKPlayer.PhotoSize.Normal);
                return Result<AuthPhoto, AuthCode>.Success(texture == null ? null : new AuthPhoto(texture.EncodeToPNG()), AuthCode.Success);
            } catch (GameKitException error) { var failed = Failed(error.NSError, "LoadPhoto"); return Result<AuthPhoto, AuthCode>.Failure(failed.code, failed.error); }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }
        private static NativeState Failed(NSError error, string operation) {
            var code = AuthCode.AuthenticationFailed;
            if (error.Domain == GKErrorDomain.Name) {
                code = (GKErrorCode)error.Code switch {
                    GKErrorCode.Cancelled => AuthCode.Canceled,
                    GKErrorCode.GameUnrecognized or GKErrorCode.InvalidParameter => AuthCode.Configuration,
                    GKErrorCode.InvalidPlayer or GKErrorCode.PlayerNotFound => AuthCode.InvalidPlayer,
                    GKErrorCode.PlayerPhotoFailure => AuthCode.PhotoFailed,
                    _ => AuthCode.AuthenticationFailed
                };
            }
            var message = string.IsNullOrWhiteSpace(error.LocalizedDescription) ? "Game Center reported an error without a description." : error.LocalizedDescription;
            return new(code, new(operation, message, error.Domain, error.Code.ToString()));
        }
        public void Dispose() {
            disposed = true;
            if (!listening) return;
            GKLocalPlayer.AuthenticateUpdate -= Updated;
            GKLocalPlayer.AuthenticateError -= AuthenticationFailed;
            listening = false;
            // GKLocalPlayer and GKAccessPoint singletons belong to the vendor.
        }
    }
}
#endif