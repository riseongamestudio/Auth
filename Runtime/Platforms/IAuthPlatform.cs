using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal interface IAuthPlatform : IDisposable {
        AuthPlatform Platform { get; }
        event Action<NativeState> Changed;
        /// <summary>Whether the player last signed in to this game or out of it, null before the first one. Kept on the device, also after a restart.</summary>
        bool? Choice { get; set; }
        void Connect(bool manual, Action<NativeState> completed);
        NativeState Read();
        UniTask<NativeState> Refresh();
        UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player);
    }
}