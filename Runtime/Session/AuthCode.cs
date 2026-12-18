﻿﻿using System;

namespace RiseOn.Auth {
    public enum AuthCode { None, Canceled, AuthenticationFailed, Unavailable, Unsupported, Configuration, InvalidPlayer, StaleSession, NotStarted, PhotoFailed }
}