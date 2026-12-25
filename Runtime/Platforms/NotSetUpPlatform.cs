using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal sealed class NotSetUpPlatform : IAuthPlatform {
        internal const string Message = "Google Play Games is not set up in this build";
        public AuthPlatform Platform => AuthPlatform.Android;
        public event Action<NativeState> Changed { add { } remove { } }
        public bool? Choice { get => null; set { } }
        public NativeState Read() { return new(AuthCode.Configuration, new("Connect", Message)); }
        public void Connect(bool manual, Action<NativeState> completed) { completed(Read()); }
        public UniTask<NativeState> Refresh() { return UniTask.FromResult(Read()); }
        public UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) { var state = Read(); return UniTask.FromResult(Result<AuthPhoto, AuthCode>.Failure(state.code, state.error)); }
        public void Dispose() { }
    }
}