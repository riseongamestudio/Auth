using System;

namespace UnityEngine {
    public enum RuntimePlatform { WindowsEditor, Android, IPhonePlayer }
    public static class Application {
        public static bool isEditor;
        public static RuntimePlatform platform;
        public static string opened;
        public static void OpenURL(string url) { opened = url; }
    }
    public class AndroidJavaObject : IDisposable {
        public void Dispose() { }
        public T GetStatic<T>(string key) where T : new() => new();
    }
    public class AndroidJavaClass : AndroidJavaObject {
        public AndroidJavaClass(string name) { }
        public void CallStatic(string name, params object[] args) {
            args[2].GetType().GetMethod("complete").Invoke(args[2], new object[] { 1, null });
        }
    }
    public class AndroidJavaProxy { public AndroidJavaProxy(string name) { } }
}
namespace UnityEngine.Scripting {
    public sealed class PreserveAttribute : Attribute { }
}
namespace AOT {
    public sealed class MonoPInvokeCallbackAttribute : Attribute { public MonoPInvokeCallbackAttribute(Type type) { } }
}
namespace RiseOn.Core {
    // The real one needs Application.focusChanged.
    internal static class PlannedLeave {
        internal static void Next() { }
        internal static System.IDisposable Begin() => new System.IO.MemoryStream();
        internal static System.Threading.Tasks.Task<T> During<T>(System.Threading.Tasks.Task<T> screen) => screen;
    }
}