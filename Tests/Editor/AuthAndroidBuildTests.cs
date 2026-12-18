﻿﻿#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using RiseOn.Auth.Editor;
namespace RiseOn.Auth.Tests {
    public sealed class AuthAndroidBuildTests {
        [Test] public void GeneratedManifestDisablesOnlyThePlayGamesProvider() {
            var directory = Path.Combine("Library/NotSetUpTests", Guid.NewGuid().ToString("N"));
            var path = Path.Combine(directory, "AndroidManifest.xml"); Directory.CreateDirectory(directory);
            try {
                File.WriteAllText(path, "<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><provider android:name='other'/></application></manifest>");
                AuthAndroidBuild.DisableInitialization(path); var once = File.ReadAllBytes(path);
                AuthAndroidBuild.DisableInitialization(path);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(once));
                var providers = XDocument.Load(path).Root.Element("application").Elements("provider").ToArray();
                Assert.That(providers.Count(item => (string)item.Attribute(AuthValidation.android + "name") is "other"), Is.EqualTo(1));
                var removed = providers.Single(item => (string)item.Attribute(AuthValidation.android + "name") is AuthAndroidBuild.InitProvider);
                Assert.That((string)removed.Attribute(XName.Get("node", "http://schemas.android.com/tools")), Is.EqualTo("remove"));
            } finally { if (File.Exists(path)) File.Delete(path); Directory.Delete(directory); }
        }
    }
}
#endif