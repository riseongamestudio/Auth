﻿﻿using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using RiseOn.Auth.Editor;

namespace RiseOn.Auth.Tests {
    internal sealed class ProfilePolicyTests {
        [TestCase(null, AuthProfileCreation.GoogleDefault)]
        [TestCase("false", AuthProfileCreation.GoogleDefault)]
        [TestCase("true", AuthProfileCreation.Defer)]
        public void ManifestIsAuthoritativeAndReadingDoesNotWrite(string value, AuthProfileCreation expected) {
            var document = Document(value); var original = document.ToString();
            Assert.That(AuthProfilePolicy.TryRead(document, out var actual, out var error), Is.True, error);
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(AuthValidation.AndroidIssues("123", document, true).Exists(issue => issue.Blocking), Is.False);
            Assert.That(document.ToString(), Is.EqualTo(original));
        }
        [TestCase("")] [TestCase("TRUE")] [TestCase("1")] [TestCase("@bool/defer")]
        public void MalformedValueIsRejectedWithoutRepair(string value) {
            var document = Document(value); var original = document.ToString();
            Assert.That(AuthProfilePolicy.TryRead(document, out _, out _), Is.False);
            Assert.That(AuthValidation.AndroidIssues("123", document, true).Exists(issue => issue.Blocking), Is.True);
            Assert.Throws<InvalidOperationException>(() => AuthProfilePolicy.Set(document, AuthProfileCreation.GoogleDefault));
            Assert.That(document.ToString(), Is.EqualTo(original));
        }
        [Test] public void ExplicitGoogleDefaultRemovesMetadataAndPreservesOtherXml() {
            var document = Document("true");
            AuthProfilePolicy.Set(document, AuthProfileCreation.GoogleDefault);
            Assert.That(AuthValidation.MatchesAppId(document, "123"), Is.True);
            Assert.That(document.ToString(), Does.Contain("keep"));
            Assert.That(document.ToString(), Does.Not.Contain(AuthProfilePolicy.Metadata));
            AuthProfilePolicy.Set(document, AuthProfileCreation.Defer);
            Assert.That(AuthValidation.Suppressed(document), Is.True);
        }
        [Test] public void FalseIsAcceptedButExplicitDefaultRemovesItsOverride() {
            var document = Document("false"); AuthProfilePolicy.Set(document, AuthProfileCreation.GoogleDefault);
            Assert.That(document.ToString(), Does.Not.Contain(AuthProfilePolicy.Metadata));
        }
        [Test] public void ResourceAndAmbiguousApplicationAreRejected() {
            var document = Document("false"); var node = document.Root.Element("application").Element("meta-data");
            // Add android:resource to the policy metadata, not APP_ID.
            node = document.Root.Element("application").Elements("meta-data").Last();
            node.SetAttributeValue(AuthValidation.android + "resource", "@bool/defer");
            Assert.That(AuthProfilePolicy.TryRead(document, out _, out _), Is.False);
            document = Document(null); document.Root.Add(new XElement("application"));
            Assert.That(AuthProfilePolicy.TryRead(document, out _, out _), Is.False);
        }
        [Test] public void InvalidExplicitPolicyIsNotAnAbsentServiceBypass() {
            var document = Document("bad"); document.Root.Element("application").Elements("meta-data").First().Remove();
            Assert.That(AuthValidation.AndroidIssues("", document, false).Exists(issue => issue.Blocking), Is.True);
        }
        [Test] public void StaleSettingsSnapshotCannotOverwriteExternalManifest() {
            var path = AuthValidation.Manifest; var existed = File.Exists(path); var bytes = existed ? File.ReadAllBytes(path) : null;
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var snapshot = Document("true").ToString(); var external = snapshot.Replace("keep", "external");
                File.WriteAllText(path, external);
                Assert.Throws<IOException>(() => AuthValidation.Apply(AuthProfileCreation.GoogleDefault, snapshot));
                Assert.That(File.ReadAllText(path), Is.EqualTo(external));
            } finally { if (existed) File.WriteAllBytes(path, bytes); else if (File.Exists(path)) File.Delete(path); UnityEditor.AssetDatabase.Refresh(); }
        }
        internal static XDocument Document(string value) => XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><!--keep--><meta-data android:name='com.google.android.gms.games.APP_ID' android:value='123'/>" +
            (value == null ? "" : "<meta-data android:name='" + AuthProfilePolicy.Metadata + "' android:value='" + value + "'/>") + "</application></manifest>");
    }
}