﻿﻿using System;
using System.Threading.Tasks;

namespace RiseOn.Auth {
    internal sealed class NativeState {
        internal readonly string id, name;
        internal readonly AuthError error;
        internal readonly Func<Task<AuthResult<AuthPhoto>>> photo;
        internal NativeState(string id = null, string name = null, AuthError error = null, Func<Task<AuthResult<AuthPhoto>>> photo = null) {
            this.id = id; this.name = name; this.error = error; this.photo = photo;
        }
    }
}