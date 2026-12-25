using UnityEngine;

namespace RiseOn.Auth {
    /// <summary>The project's choices, edited in Project Settings > RiseOn > Auth and loaded from Resources. Without the asset the defaults hold.</summary>
    internal sealed class AuthSettings : ScriptableObject {
        internal const string ResourceName = "RiseOnAuthSettings";

        [SerializeField, Tooltip("Off: a new player starts as a guest, and the game leaves Game Center and Play Games alone until they sign in. From then on the game signs them in at every start, until they sign out. Apple and Google advise to keep this on.")]
        internal bool signInNewPlayers = true;

        private static AuthSettings current;

        internal static AuthSettings Current {
            get {
                if (current) return current;
                current = Resources.Load<AuthSettings>(ResourceName);
                return current ? current : current = CreateInstance<AuthSettings>();
            }
            set => current = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { current = null; }
    }
}