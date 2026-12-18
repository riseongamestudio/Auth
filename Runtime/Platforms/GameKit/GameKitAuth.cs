﻿﻿#if UNITY_IOS
using System;
using System.Threading.Tasks;
using Apple.Core.Runtime;
using Apple.GameKit;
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
                GKLocalPlayer.AuthenticateError += Failed;
                listening = true;
            }
            GKAccessPoint.Shared.IsActive = false;
            Authenticate(this, completed);

            static async void Authenticate(GameKitAuth context, Action<NativeState> completed) {
                NativeState state;
                try { await GKLocalPlayer.Authenticate(); state = context.Read(); }
                catch (GameKitException error) { state = new(error: context.Error(error.NSError, "Connect")); }
                catch (Exception error) { state = new(error: new(AuthCode.Configuration, "Connect", context.Platform, error.Message, error.GetType().FullName)); }
                AuthThread.Post(() => { if (!context.disposed) { context.last = state; completed(state); } });
            }
        }
        private void Updated(GKLocalPlayer player) {
            AuthThread.Post(() => { if (!disposed) { GKAccessPoint.Shared.IsActive = false; last = Read(); Changed?.Invoke(last); } });
        }
        private void Failed(NSError error) {
            // Copy managed error data before the vendor can release its callback-owned NSError.
            var state = new NativeState(error: Error(error, "Connect"));
            AuthThread.Post(() => { if (!disposed) { last = state; Changed?.Invoke(state); } });
        }
        public NativeState Read() {
            var player = GKLocalPlayer.Local;
            return player.IsAuthenticated ? new(player.GamePlayerId, player.DisplayName) : new(error: last.error ?? new(AuthCode.AuthenticationFailed, "ReadState", Platform, "Game Center is not authenticated."));
        }
        public Task<NativeState> Refresh() { return Task.FromResult(Read()); }
        public async Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player) {
            if (GKLocalPlayer.Local.GamePlayerId != player.Id) return AuthResult<AuthPhoto>.Failure(new(AuthCode.InvalidPlayer, "LoadPhoto", Platform, "A nonlocal Game Center player requires its owning adapter's photo loader."));
            Texture2D texture = null;
            try {
                texture = await GKLocalPlayer.Local.LoadPhoto(GKPlayer.PhotoSize.Normal);
                return AuthResult<AuthPhoto>.Success(texture == null ? null : new AuthPhoto(texture.EncodeToPNG()));
            } catch (GameKitException error) { return AuthResult<AuthPhoto>.Failure(Error(error.NSError, "LoadPhoto")); }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }
        private AuthError Error(NSError error, string operation) {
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
            return new(code, operation, Platform, error.LocalizedDescription, error.Domain, error.Code.ToString());
        }
        public void Dispose() {
            disposed = true;
            if (!listening) return;
            GKLocalPlayer.AuthenticateUpdate -= Updated;
            GKLocalPlayer.AuthenticateError -= Failed;
            listening = false;
            // GKLocalPlayer and GKAccessPoint singletons belong to the vendor.
        }
    }
}
#endif