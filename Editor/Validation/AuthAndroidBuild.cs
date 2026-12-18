﻿﻿#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthAndroidBuild : IPostGenerateGradleAndroidProject {
        internal const string InitProvider = "com.google.android.gms.games.provider.PlayGamesInitProvider";
        public int callbackOrder => 10000;
        public void OnPostGenerateGradleAndroidProject(string path) {
            if (!AuthBuild.AllowsNotSetUp || !AuthBuild.IsGooglePlayGamesNotSetUp) return;
            DisableInitialization(Path.Combine(path, "src/main/AndroidManifest.xml"));
        }
        internal static void DisableInitialization(string path) {
            var document = XDocument.Load(path);
            var application = document.Root?.Element("application") ?? throw new BuildFailedException("RiseOn Auth: the generated Gradle manifest has no application element.");
            XNamespace tools = "http://schemas.android.com/tools";
            var entries = application.Elements("provider").Where(item => (string)item.Attribute(AuthValidation.android + "name") is InitProvider).ToArray();
            foreach (var entry in entries) entry.Remove();
            // The SDK's provider initializes Play Games before Unity or Auth can choose local-only operation.
            application.Add(new XElement("provider", new XAttribute(AuthValidation.android + "name", InitProvider), new XAttribute(tools + "node", "remove")));
            document.Save(path);
        }
    }
}
#endif