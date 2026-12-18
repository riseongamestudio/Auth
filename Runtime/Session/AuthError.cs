﻿﻿using System;

namespace RiseOn.Auth {
    public sealed class AuthError {
        public AuthCode Code { get; }
        public string Operation { get; }
        public AuthPlatform Platform { get; }
        public string VendorDomain { get; }
        public string VendorCode { get; }
        public string Message { get; }
        public AuthError(AuthCode code, string operation, AuthPlatform platform, string message, string vendorDomain = null, string vendorCode = null) {
            Code = code; Operation = operation; Platform = platform; Message = message; VendorDomain = vendorDomain; VendorCode = vendorCode;
        }
        internal bool Same(AuthError other) {
            return other != null && Code == other.Code && Operation == other.Operation && Platform == other.Platform && VendorDomain == other.VendorDomain && VendorCode == other.VendorCode && Message == other.Message;
        }
        public override string ToString() { return $"{Operation}: {Code} ({VendorDomain}/{VendorCode})"; }
    }
}