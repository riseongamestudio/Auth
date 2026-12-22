using System;

namespace RiseOn.Auth {
    public enum AuthCode { Success, Canceled, AuthenticationFailed, Unavailable, Unsupported, Configuration, InvalidPlayer, StaleSession, NotStarted, PhotoFailed }
}