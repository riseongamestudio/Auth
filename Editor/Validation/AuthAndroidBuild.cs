#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;

namespace RiseOn.Auth.Editor {
    /// <summary>Takes Google's automatic start of Play Games out of the build and puts <c>AuthStart</c> in its place, or nothing when the build may go without Play Games.</summary>
    internal sealed class AuthAndroidBuild : IPostGenerateGradleAndroidProject {
        internal const string InitProvider = "com.google.android.gms.games.provider.PlayGamesInitProvider";
        internal const string Start = "com.riseon.auth.AuthStart";
        internal const string NewPlayers = "com.riseon.auth.SIGN_IN_NEW_PLAYERS";
        public int callbackOrder => 10000;
        public void OnPostGenerateGradleAndroidProject(string path) {
            ReplaceInitialization(Path.Combine(path, "src/main/AndroidManifest.xml"), !AuthBuild.AllowsNotSetUp || !AuthBuild.IsGooglePlayGamesNotSetUp, AuthSettings.Current.signInNewPlayers);
        }
        internal static void ReplaceInitialization(string path, bool start, bool signInNewPlayers) {
            var document = XDocument.Load(path);
            var application = document.Root?.Element("application") ?? throw new BuildFailedException("RiseOn Auth: the generated Gradle manifest has no application element.");
            XNamespace tools = "http://schemas.android.com/tools";
            var entries = application.Elements().Where(item => (string)item.Attribute(AuthValidation.android + "name") is InitProvider or Start or NewPlayers).ToArray();
            foreach (var entry in entries) entry.Remove();
            // The SDK's provider initializes Play Games before Unity or Auth can choose local-only operation.
            application.Add(new XElement("provider", new XAttribute(AuthValidation.android + "name", InitProvider), new XAttribute(tools + "node", "remove")));
            if (start) {
                application.Add(new XElement("provider", new XAttribute(AuthValidation.android + "name", Start), new XAttribute(AuthValidation.android + "authorities", "${applicationId}.riseon.auth.start"),
                    new XAttribute(AuthValidation.android + "exported", "false"), new XAttribute(AuthValidation.android + "initOrder", "99")));
                application.Add(new XElement("meta-data", new XAttribute(AuthValidation.android + "name", NewPlayers), new XAttribute(AuthValidation.android + "value", signInNewPlayers ? "true" : "false")));
            }
            document.Save(path);
        }
    }
}
#endif