using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;

namespace RiseOn.Auth {
    internal static class AuthSdk {
        private static long generation;
        internal static long NextGeneration(long floor = 0) { generation = Math.Max(generation, floor) + 1; return generation; }
        internal static UniTask<Result<AuthPhoto, AuthCode>> LoadPhotoAsync(AuthPlayer player, CancellationToken token) { throw new NotSupportedException(); }
    }
}
namespace GooglePlayGames {
    public class PlayGamesSettings {
        internal static bool configured = true;
        public string AppId => configured ? "1" : null;
        public static PlayGamesSettings LoadInstance() { return new(); }
    }
    public class PlayGamesPlatform {
        internal static int calls;
        public static PlayGamesPlatform Instance { get { ++calls; return new(); } }
        public bool IsAuthenticated() { return true; }
        public string GetUserId() { return "cached-player-A"; }
        public string GetUserDisplayName() { return "Cached A"; }
    }
}
namespace UnityEngine {
    public class Object { public static void Destroy(Object value) { } }
    public class Texture2D : Object { public byte[] EncodeToPNG() { return new byte[] { 1, 2 }; } }
    public static class Debug { public static void LogException(Exception value) { throw new InvalidOperationException("Unexpected log", value); } }
    public class AndroidJavaObject : IDisposable {
        public T GetStatic<T>(string name) where T : new() { return new(); }
        public void Dispose() { }
    }
    public class AndroidJavaClass : AndroidJavaObject {
        internal static string nativeId = "native-player-A", domain, code;
        internal static bool defer;
        internal static int connects, manualConnects, refreshes;
        internal static string photoId;
        internal static readonly List<Action> pending = new();
        public AndroidJavaClass(string name) { }
        internal static int choice = -1;
        public T CallStatic<T>(string name, params object[] args) { return (T)(object)choice; }
        public void CallStatic(string name, params object[] args) {
            if (name is "setChoice") { choice = (bool)args[1] ? 1 : 0; return; }
            var callback = args[^1];
            if (name is "photo") {
                photoId = (string)args[1];
                callback.GetType().GetMethod("complete").Invoke(callback, new object[] { null, null, null, null });
                return;
            }
            if (name is "connect") { ++connects; if ((bool)args[1]) ++manualConnects; }
            else if (name is "refresh") ++refreshes;
            else throw new InvalidOperationException(name);
            var values = new object[] { nativeId, nativeId, nativeId == null ? domain ?? "GooglePlayGames.AuthenticationResult" : null, nativeId == null ? code ?? "NotAuthenticated" : null, "Native result" };
            Action deliver = () => callback.GetType().GetMethod("complete").Invoke(callback, values);
            if (defer && name is "connect") pending.Add(deliver); else deliver();
        }
    }
    public class AndroidJavaProxy { protected AndroidJavaProxy(string name) { } }
    namespace Scripting { public class PreserveAttribute : Attribute { } }
    namespace Networking {
        public class AsyncOperation { public event Action<AsyncOperation> completed; public bool isDone => true; }
        public class UnityWebRequest : IDisposable {
            public enum Result { Success, Failure }
            public Result result => Result.Success;
            public string error => null;
            public long responseCode => 200;
            public AsyncOperation SendWebRequest() { return new(); }
            public void Dispose() { }
        }
        public static class UnityWebRequestTexture { public static UnityWebRequest GetTexture(string url) { return new(); } }
        public static class DownloadHandlerTexture { public static Texture2D GetContent(UnityWebRequest request) { return new(); } }
    }
}
namespace RiseOn.Core {
    // The real one needs the Editor's play-mode reset.
    internal static class PlannedLeave {
        internal static System.IDisposable Begin() => new System.IO.MemoryStream();
    }
}
namespace RiseOn.Auth {
    internal sealed class AuthSettings {
        internal static readonly AuthSettings Current = new();
        internal readonly bool signInNewPlayers = true;
    }
}