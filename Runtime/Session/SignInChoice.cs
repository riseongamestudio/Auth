using UnityEngine;

namespace RiseOn.Auth {
    /// <summary>Remembers on iOS and in the Editor whether the player last signed in to this game or out of it. Android keeps its own, as it is read there before Unity starts.</summary>
    internal static class SignInChoice {
        private const string Key = "RiseOn.Auth.SignIn";

        /// <summary>Null before the first one.</summary>
        internal static bool? Last {
            get => PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetInt(Key) is not 0 : null;
            set {
                if (value is { } signedIn) PlayerPrefs.SetInt(Key, signedIn ? 1 : 0);
                else PlayerPrefs.DeleteKey(Key);
                PlayerPrefs.Save();
            }
        }
    }
}