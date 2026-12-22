using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal interface IAuthPlatform : IDisposable {
        AuthPlatform Platform { get; }
        event Action<NativeState> Changed;
        void Connect(bool manual, Action<NativeState> completed);
        NativeState Read();
        UniTask<NativeState> Refresh();
        UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player);
    }
}