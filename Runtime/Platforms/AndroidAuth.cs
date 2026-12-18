﻿﻿#if UNITY_ANDROID
using System;
using System.Threading.Tasks;
using GooglePlayGames;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseOn.Auth {
    internal sealed class AndroidAuth : IAuthPlatform {
        private bool disposed;
        private NativeState last = new();
        public AuthPlatform Platform => AuthPlatform.Android;
        public event Action<NativeState> Changed { add { } remove { } }
        public void Connect(bool manual, Action<NativeState> completed) {
            var settings = PlayGamesSettings.LoadInstance();
            if (settings == null || string.IsNullOrWhiteSpace(settings.AppId)) {
                completed(new(error: new(AuthCode.Configuration, "Connect", Platform, "Run the Google Play Games Android setup tool.")));
                return;
            }
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("com.riseon.auth.AuthBridge");
            // The native init provider owns auto sign-in; manual retry must bypass the vendor's cached success.
            bridge.CallStatic("connect", activity, manual, new StateCallback("Connect", value => Complete(this, completed, value)));

            static void Complete(AndroidAuth context, Action<NativeState> completed, NativeState value) {
                if (context.disposed) return;
                context.last = value;
                completed(value);
            }
        }
        public NativeState Read() { return last; }
        public Task<NativeState> Refresh() {
            var completed = new TaskCompletionSource<NativeState>();
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("com.riseon.auth.AuthBridge");
            bridge.CallStatic("refresh", activity, new StateCallback("ReadState", value => { if (!disposed) last = value; completed.TrySetResult(value); }));
            return completed.Task;
        }
        private sealed class StateCallback : AndroidJavaProxy {
            private readonly string operation;
            private readonly Action<NativeState> completed;
            internal StateCallback(string operation, Action<NativeState> completed) : base("com.riseon.auth.AuthBridge$Callback") { this.operation = operation; this.completed = completed; }
            [UnityEngine.Scripting.Preserve]
            public void complete(string id, string name, string domain, string code, string message) {
                var state = !string.IsNullOrEmpty(id) ? new NativeState(id, name) : new NativeState(error: new(
                    code switch { "10" => AuthCode.Configuration, "16" or "Canceled" => AuthCode.Canceled, _ => AuthCode.AuthenticationFailed }, operation, AuthPlatform.Android,
                    message ?? "Play Games is not authenticated.", domain, code));
                AuthThread.Post(() => completed(state));
            }
        }
        public async Task<AuthResult<AuthPhoto>> LoadPhoto(AuthPlayer player) {
            var loaded = new TaskCompletionSource<AuthResult<string>>();
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var bridge = new AndroidJavaClass("com.riseon.auth.AuthBridge"))
                bridge.CallStatic("photo", activity, player.Id, new PhotoCallback(loaded));
            var photo = await loaded.Task;
            if (!photo.Succeeded) return AuthResult<AuthPhoto>.Failure(photo.Error);
            if (string.IsNullOrEmpty(photo.Value)) return AuthResult<AuthPhoto>.Success(null);
            using var request = UnityWebRequestTexture.GetTexture(photo.Value);
            var operation = request.SendWebRequest();
            var completed = new TaskCompletionSource<bool>();
            operation.completed += _ => completed.TrySetResult(true);
            if (operation.isDone) completed.TrySetResult(true);
            await completed.Task;
            if (request.result is not UnityWebRequest.Result.Success) return AuthResult<AuthPhoto>.Failure(new(AuthCode.PhotoFailed, "LoadPhoto", Platform, request.error, "UnityWebRequest", request.responseCode.ToString()));
            var texture = DownloadHandlerTexture.GetContent(request);
            try { return AuthResult<AuthPhoto>.Success(texture == null ? null : new AuthPhoto(texture.EncodeToPNG())); }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }
        private sealed class PhotoCallback : AndroidJavaProxy {
            private readonly TaskCompletionSource<AuthResult<string>> completed;
            internal PhotoCallback(TaskCompletionSource<AuthResult<string>> completed) : base("com.riseon.auth.AuthBridge$PhotoCallback") { this.completed = completed; }
            [UnityEngine.Scripting.Preserve]
            public void complete(string url, string domain, string code, string message) {
                var result = domain == null ? AuthResult<string>.Success(url) : AuthResult<string>.Failure(new(
                    code switch { "10" => AuthCode.Configuration, "16" or "Canceled" => AuthCode.Canceled, "InvalidPlayer" => AuthCode.InvalidPlayer, _ => AuthCode.PhotoFailed },
                    "LoadPhoto", AuthPlatform.Android, message, domain, code));
                AuthThread.Post(() => completed.TrySetResult(result));
            }
        }
        public void Dispose() { disposed = true; }
    }
}
#endif