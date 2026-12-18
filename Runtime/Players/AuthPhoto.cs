﻿﻿using System;
using System.Threading;
using System.Threading.Tasks;

namespace RiseOn.Auth {
    public sealed class AuthPhoto {
        private readonly byte[] png;
        public ReadOnlyMemory<byte> Png => png;
        public AuthPhoto(byte[] png) { this.png = png == null ? throw new ArgumentNullException(nameof(png)) : (byte[])png.Clone(); }
    }
}