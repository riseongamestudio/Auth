#if UNITY_ANDROID
using System;
using Cysharp.Threading.Tasks;
using GooglePlayGames;
using RiseOn.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseOn.Auth {
    internal sealed class AndroidAuth : IAuthPlatform {
        private bool disposed;
        private NativeState last = new();
        public AuthPlatform Platform => AuthPlatform.Android;
        public event Action<NativeState> Changed { add { } remove { } }
        public bool? Choice {
            get => WithBridge((bridge, activity) => bridge.CallStatic<int>("choice", activity)) switch { 0 => false, 1 => true, _ => null };
            set => WithBridge((bridge, activity) => { bridge.CallStatic("setChoice", activity, value is true); return true; });
        }
        private static T WithBridge<T>(Func<AndroidJavaClass, AndroidJavaObject, T> call) {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("com.riseon.auth.AuthBridge");
            return call(bridge, activity);
        }
        public void Connect(bool manual, Action<NativeState> completed) {
            var settings = PlayGamesSettings.LoadInstance();
            if (settings == null || string.IsNullOrWhiteSpace(settings.AppId)) {
                completed(new(AuthCode.Configuration, new("Connect", "Play Games has no app ID. Run the Google Play Games Android setup tool.")));
                return;
            }
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var bridge = new AndroidJavaClass("com.riseon.auth.AuthBridge");
            // AuthStart owns the automatic sign-in; manual retry must bypass the vendor's cached success.
            bridge.CallStatic("connect", activity, manual, new StateCallback("Connect", value => Complete(this, completed, value)));

            static void Complete(AndroidAuth context, Action<NativeState> completed, NativeState value) {
                if (context.disposed) return;
                context.last = value;
                completed(value);
            }
        }
        public NativeState Read() { return last; }
        public UniTask<NativeState> Refresh() {
            var completed = new UniTaskCompletionSource<NativeState>();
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
                var state = !string.IsNullOrEmpty(id) ? new NativeState(id, name) : new NativeState(
                    code switch { "10" => AuthCode.Configuration, "16" or "Canceled" => AuthCode.Canceled, _ => AuthCode.AuthenticationFailed },
                    new(operation, string.IsNullOrWhiteSpace(message) ? "Play Games is not authenticated." : message, domain, code));
                AuthThread.Post(() => completed(state));
            }
        }
        public async UniTask<Result<AuthPhoto, AuthCode>> LoadPhoto(AuthPlayer player) {
            var loaded = new UniTaskCompletionSource<Result<string, AuthCode>>();
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var bridge = new AndroidJavaClass("com.riseon.auth.AuthBridge"))
                bridge.CallStatic("photo", activity, player.Id, new PhotoCallback(loaded));
            var photo = await loaded.Task;
            if (!photo.IsSuccess) return Result<AuthPhoto, AuthCode>.Failure(photo.Code, photo.Error);
            if (string.IsNullOrEmpty(photo.Value)) return Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success);
            using var request = UnityWebRequestTexture.GetTexture(photo.Value);
            var operation = request.SendWebRequest();
            var completed = new UniTaskCompletionSource<bool>();
            operation.completed += _ => completed.TrySetResult(true);
            if (operation.isDone) completed.TrySetResult(true);
            await completed.Task;
            if (request.result is not UnityWebRequest.Result.Success) return Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, new("LoadPhoto", string.IsNullOrWhiteSpace(request.error) ? "The player photo download failed." : request.error, "UnityWebRequest", request.responseCode.ToString()));
            var texture = DownloadHandlerTexture.GetContent(request);
            try { return Result<AuthPhoto, AuthCode>.Success(texture == null ? null : new AuthPhoto(texture.EncodeToPNG()), AuthCode.Success); }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }
        private sealed class PhotoCallback : AndroidJavaProxy {
            private readonly UniTaskCompletionSource<Result<string, AuthCode>> completed;
            internal PhotoCallback(UniTaskCompletionSource<Result<string, AuthCode>> completed) : base("com.riseon.auth.AuthBridge$PhotoCallback") { this.completed = completed; }
            [UnityEngine.Scripting.Preserve]
            public void complete(string url, string domain, string code, string message) {
                var result = domain == null ? Result<string, AuthCode>.Success(url, AuthCode.Success) : Result<string, AuthCode>.Failure(
                    code switch { "10" => AuthCode.Configuration, "16" or "Canceled" => AuthCode.Canceled, "InvalidPlayer" => AuthCode.InvalidPlayer, _ => AuthCode.PhotoFailed },
                    new("LoadPhoto", string.IsNullOrWhiteSpace(message) ? "Play Games could not load the player photo." : message, domain, code));
                AuthThread.Post(() => completed.TrySetResult(result));
            }
        }
        public void Dispose() { disposed = true; }
    }
}
#endif