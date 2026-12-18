﻿﻿using System;
using System.Threading.Tasks;

namespace RiseOn.Auth {
    internal interface IAuthPlatform : IDisposable {
        AuthPlatform Platform { get; }
        event Action<NativeState> Changed;
        void Connect(bool manual, Action<NativeState> completed);
        NativeState Read();
        Task<NativeState> Refresh();
        Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player);
    }
}