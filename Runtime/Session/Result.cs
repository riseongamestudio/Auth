using System;

namespace RiseOn.Auth {
    public sealed class Result<T> {
        public bool Succeeded => Error == null;
        public T Value { get; }
        public AuthError Error { get; }
        private Result(T value, AuthError error) { Value = value; Error = error; }
        public static Result<T> Success(T value) { return new(value, null); }
        public static Result<T> Failure(AuthError error) { return new(default, error ?? throw new ArgumentNullException(nameof(error))); }
    }
}