using RiseOn.Bootstrapper;
using UnityEngine;

namespace RiseOn.Auth {
    internal sealed class AuthSettings : ScriptableObject {
        [SerializeField] internal BootStepSettings boot;
        private AuthSettings() {
            boot = DefaultBoot();

            static BootStepSettings DefaultBoot() { var settings = new BootStepSettings(); settings.Stages.Add(new(nameof(AuthStage.Connect), "Connecting game services")); return settings; }
        }
        private static AuthSettings current;
        internal static AuthSettings Current {
            get {
                if (current != null) return current;
                current = Resources.Load<AuthSettings>("RiseOnAuthSettings");
                if (current == null) { current = CreateInstance<AuthSettings>(); current.hideFlags = HideFlags.HideAndDontSave; }
                return current;
            }
        }
        internal static void Release() {
            if (current != null && (current.hideFlags & HideFlags.DontSave) is not 0) {
                if (Application.isEditor) DestroyImmediate(current); else Destroy(current);
            }
            current = null;
        }
        internal static void ResetCache() { current = null; }
    }
}