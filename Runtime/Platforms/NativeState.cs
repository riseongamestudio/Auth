using System;
using Cysharp.Threading.Tasks;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal sealed class NativeState {
        internal readonly string id, name;
        internal readonly AuthCode code;
        internal readonly ResultError error;
        internal readonly Func<UniTask<Result<AuthPhoto, AuthCode>>> photo;
        internal NativeState(string id = null, string name = null, Func<UniTask<Result<AuthPhoto, AuthCode>>> photo = null) {
            this.id = id; this.name = name; this.photo = photo;
        }
        internal NativeState(AuthCode code, ResultError error) { this.code = code; this.error = error; }
    }
}