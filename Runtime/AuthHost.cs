using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrapper;
using UnityEngine;

namespace RiseOn.Auth {
    internal sealed class AuthHost : MonoBehaviour {
        private void OnApplicationPause(bool paused) { if (!paused) AuthSdk.Resume(); }
        private void OnApplicationQuit() { AuthSdk.Shutdown(); }
        private void OnDestroy() { AuthSdk.Destroyed(this); }
    }
}