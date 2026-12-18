﻿﻿using System;

namespace RiseOn.Auth {
    public sealed class AuthResult<T> {
        public bool Succeeded => Error == null;
        public T Value { get; }
        public AuthError Error { get; }
        private AuthResult(T value, AuthError error) { Value = value; Error = error; }
        public static AuthResult<T> Success(T value) { return new(value, null); }
        public static AuthResult<T> Failure(AuthError error) { return new(default, error ?? throw new ArgumentNullException(nameof(error))); }
    }
}