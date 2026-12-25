#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using RiseOn.Auth.Editor;
namespace RiseOn.Auth.Tests {
    public sealed class AuthAndroidBuildTests {
        [Test] public void GeneratedManifestReplacesOnlyThePlayGamesProvider([Values] bool start, [Values] bool signInNewPlayers) {
            var directory = Path.Combine("Library/NotSetUpTests", Guid.NewGuid().ToString("N"));
            var path = Path.Combine(directory, "AndroidManifest.xml"); Directory.CreateDirectory(directory);
            try {
                File.WriteAllText(path, "<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><provider android:name='other'/></application></manifest>");
                AuthAndroidBuild.ReplaceInitialization(path, start, signInNewPlayers); var once = File.ReadAllBytes(path);
                AuthAndroidBuild.ReplaceInitialization(path, start, signInNewPlayers);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(once));
                var providers = XDocument.Load(path).Root.Element("application").Elements("provider").ToArray();
                Assert.That(providers.Count(item => (string)item.Attribute(AuthValidation.android + "name") is "other"), Is.EqualTo(1));
                var removed = providers.Single(item => (string)item.Attribute(AuthValidation.android + "name") is AuthAndroidBuild.InitProvider);
                Assert.That((string)removed.Attribute(XName.Get("node", "http://schemas.android.com/tools")), Is.EqualTo("remove"));
                Assert.That(providers.Count(item => (string)item.Attribute(AuthValidation.android + "name") is AuthAndroidBuild.Start), Is.EqualTo(start ? 1 : 0));
                var value = XDocument.Load(path).Root.Element("application").Elements("meta-data").SingleOrDefault(item => (string)item.Attribute(AuthValidation.android + "name") is AuthAndroidBuild.NewPlayers);
                Assert.That((string)value?.Attribute(AuthValidation.android + "value"), Is.EqualTo(!start ? null : signInNewPlayers ? "true" : "false"));
            } finally { if (File.Exists(path)) File.Delete(path); Directory.Delete(directory); }
        }
    }
}
#endif