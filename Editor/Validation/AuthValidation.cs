using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using GooglePlayGames;
using GooglePlayGames.Editor;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthValidation : IPreprocessBuildWithReport {
        internal const string Manifest = "Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/AndroidManifest.xml";
        internal const string Suppression = AuthProfilePolicy.Metadata;
        internal static readonly XNamespace android = "http://schemas.android.com/apk/res/android";
        internal static Action<List<SettingsIssue>> validateGameKit;
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) {
            var issues = Issues(report.summary.platform, true);
            var messages = issues.Where(issue => issue.Blocking).Select(issue => issue.Message).ToArray();
            if (messages.Length > 0) throw new BuildFailedException("RiseOn Auth: " + string.Join("\n", messages));
            if (report.summary.platform is BuildTarget.Android && GoogleNotSetUp()) UnityEngine.Debug.LogWarning("RiseOn Auth: " + NotSetUpMessage);
        }
        internal const string NotSetUpMessage = "Google Play Games: Not set up. This build has no Play Games authentication, cloud achievements, leaderboards, or friends; local play remains available. Open Google setup to register the service.";
        internal static bool GoogleNotSetUp() {
            try { return IsNotSetUp(PlayGamesSettings.LoadInstance()?.AppId, ReadManifest()); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Xml.XmlException) { return false; }
        }
        internal static XDocument ReadManifest() {
            try { return XDocument.Load(Manifest); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }
        internal static bool IsNotSetUp(string appId, XDocument source) {
            if (!string.IsNullOrWhiteSpace(appId)) return false;
            if (source == null) return true;
            if (source.Root?.Name != XName.Get("manifest")) return false;
            var applications = source.Root.Elements("application").ToArray();
            if (applications.Length is 0) return true;
            var application = applications?.Length is 1 ? applications[0] : null;
            if (application == null) return false;
            var entries = application.Elements("meta-data").Where(item => (string)item.Attribute(android + "name") is "com.google.android.gms.games.APP_ID").ToArray();
            if (entries.Length is 0) return true;
            if (entries.Length is not 1) return false;
            // A resource attribute is explicit partial setup, never an absent vendor placeholder.
            if (entries[0].Attribute(android + "resource") != null) return false;
            var value = ((string)entries[0].Attribute(android + "value"))?.Trim();
            return string.IsNullOrEmpty(value) || value is @"\u003";
        }
        internal static List<SettingsIssue> Issues(BuildTarget target, bool building = false) {
            var issues = new List<SettingsIssue>();
            if (target is BuildTarget.Android) {
                issues.AddRange(AndroidIssues(PlayGamesSettings.LoadInstance()?.AppId, ReadManifest, building));
                if ((int)PlayerSettings.Android.minSdkVersion < 24)
                    issues.Add(new(target, true, "Play Games 2.3.0 requires Android API 24 or later.", "Open Player settings", () => SettingsService.OpenProjectSettings("Project/Player")));
            }
            if (target is BuildTarget.iOS) {
                var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
                if (!packages.Any(package => package.name is "com.apple.unityplugin.gamekit" && package.version is "4.1.0") ||
                    !packages.Any(package => package.name is "com.apple.unityplugin.core" && package.version is "3.3.0" && package.isDirectDependency)) {
                    issues.Add(new(target, true, "Add com.apple.unityplugin.gamekit 4.1.0 and com.apple.unityplugin.core 3.3.0 to the dependencies in Packages/manifest.json, on macOS for iOS, from https://upm.riseongamestudio.com with the com.apple.unityplugin scope. Without its own line, Apple's build step leaves Core out and Xcode cannot link the game. Windows simulation does not need these Apple-only SDKs.", "Open install instructions", OpenInstall));
                } else if (validateGameKit != null) validateGameKit(issues);
                else issues.Add(new(target, true, "Validate Game Center entitlements on macOS with iOS selected. The Apple vendor settings API is available only there.", "Open Apple settings", OpenApple));
            }
            return issues;

        }

        internal static List<SettingsIssue> AndroidIssues(string appId, Func<XDocument> readManifest, bool building) {
            try { return AndroidIssues(appId, readManifest(), building); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Xml.XmlException) {
                return new() { new(BuildTarget.Android, true, "Cannot read Google's Android manifest: " + error.Message, "Select manifest", SelectManifest) };
            }
            static void SelectManifest() { UnityEditor.Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(Manifest); }
        }
        internal static List<SettingsIssue> AndroidIssues(string appId, XDocument source, bool building) {
            var target = BuildTarget.Android; var issues = new List<SettingsIssue>();
            // Invalid explicit policy is not an absent-service configuration, even before registration.
            if (source?.Root?.Descendants("meta-data").Any(item => (string)item.Attribute(android + "name") == Suppression) == true &&
                !AuthProfilePolicy.TryRead(source, out _, out var explicitPolicyError))
                return new() { new(target, true, explicitPolicyError, "Open Google setup", OpenGoogle) };
            if (IsNotSetUp(appId, source) && (!building || AuthBuild.AllowsNotSetUp)) {
                issues.Add(building ? new(target, !AuthBuild.AllowsNotSetUp, NotSetUpMessage, "Open Google setup", OpenGoogle) : SettingsIssue.Info(NotSetUpMessage, "Open Google setup", OpenGoogle));
                return issues;
            }
            if (string.IsNullOrWhiteSpace(appId) || !appId.All(value => value is >= '0' and <= '9'))
                issues.Add(new(target, true, "Complete Google Play Games Android setup with the numeric app ID from Play Console.", "Open Google setup", OpenGoogle));
            if (source?.Root?.Element("application") == null)
                issues.Add(new(target, true, "Google's generated Android manifest is missing. Run the vendor setup tool first.", "Open Google setup", OpenGoogle));
            else {
                if (!MatchesAppId(source, appId)) issues.Add(new(target, true, "Google manifest app ID does not match PlayGamesSettings. Run the vendor setup tool; Auth does not copy or repair app IDs.", "Open Google setup", OpenGoogle));
                if (!AuthProfilePolicy.TryRead(source, out _, out var policyError)) issues.Add(new(target, true, policyError, "Open Google setup", OpenGoogle));
            }
            return issues;
        }
        internal static bool MatchesAppId(XDocument document, string appId) {
            var entries = document.Root?.Element("application")?.Elements("meta-data").Where(item => (string)item.Attribute(android + "name") is "com.google.android.gms.games.APP_ID").ToArray();
            if (entries?.Length is not 1 || string.IsNullOrWhiteSpace(appId)) return false;
            // Do not validate one value while Android receives a competing resource attribute.
            if (entries[0].Attribute(android + "resource") != null) return false;
            var value = (string)entries[0].Attribute(android + "value");
            if (value == null) return false;
            if (value.StartsWith("@string/", StringComparison.Ordinal)) {
                var key = value.Substring("@string/".Length);
                var resources = Path.Combine(Path.GetDirectoryName(Manifest), "res/values");
                if (!Directory.Exists(resources)) return false;
                var matches = Directory.GetFiles(resources, "*.xml").SelectMany(path => XDocument.Load(path).Root?.Elements("string") ?? Enumerable.Empty<XElement>()).Where(item => (string)item.Attribute("name") == key).ToArray();
                return matches.Length is 1 && matches[0].Value.Trim() == appId;
            }
            // Google's template prefixes the ID with a literal Unicode escape to keep Android's string type.
            value = System.Text.RegularExpressions.Regex.Replace(value, @"\\u([0-9a-fA-F]{4})", match => ((char)Convert.ToInt32(match.Groups[1].Value, 16)).ToString());
            return value.Trim() == appId;
        }
        internal static bool Suppressed(XDocument document) => AuthProfilePolicy.TryRead(document, out var policy, out _) && policy == AuthProfileCreation.Defer;
        internal static void Apply(AuthProfileCreation policy, string expected = null) { AuthManifestEdit.Apply(policy, expected); }
        internal static void Apply(XDocument document, AuthProfileCreation policy) { AuthProfilePolicy.Set(document, policy); }
        internal static void OpenGoogle() { GPGSAndroidSetupUI.MenuItemFileGPGSAndroidSetup(); }
        internal static void OpenApple() {
            if (UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Any(package => package.name is "com.apple.unityplugin.gamekit")) SettingsService.OpenProjectSettings("Project/Apple Build Settings");
            else OpenInstall();
        }
        internal static void OpenInstall() { AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Packages/com.riseon.auth/README.md")); }
    }
}