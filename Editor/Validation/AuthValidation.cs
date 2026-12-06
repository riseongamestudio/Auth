using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using GooglePlayGames;
using GooglePlayGames.Editor;
using RiseOn.Utils.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthValidation : IPreprocessBuildWithReport {
        internal const string Manifest = "Assets/Plugins/Android/GooglePlayGamesManifest.androidlib/AndroidManifest.xml";
        internal const string Suppression = "com.google.android.gms.games.SUPPRESS_GAME_PROFILE_CREATION";
        internal static readonly XNamespace android = "http://schemas.android.com/apk/res/android";
        internal static Action<List<SettingsIssue>> validateGameKit;
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) {
            var messages = Issues(report.summary.platform).Where(issue => issue.Blocking).Select(issue => issue.Message).ToArray();
            if (messages.Length > 0) throw new BuildFailedException("RiseOn Auth: " + string.Join("\n", messages));
        }
        internal static List<SettingsIssue> Issues(BuildTarget target) {
            var issues = new List<SettingsIssue>();
            var loadedSettings = AuthSettings.Current;
            if (loadedSettings != null && AssetDatabase.Contains(loadedSettings) && AssetDatabase.GetAssetPath(loadedSettings) != "Assets/RiseOn/Auth/Resources/RiseOnAuthSettings.asset")
                issues.Add(SettingsIssue.Info("Move the settings asset in the Project window to Assets/RiseOn/Auth/Resources, keeping its .meta. Opening settings never moves assets.", "Select settings asset", () => EditorGUIUtility.PingObject(loadedSettings)));

            if (target is BuildTarget.Android) {
                var settings = PlayGamesSettings.LoadInstance();
                if (settings == null || string.IsNullOrWhiteSpace(settings.AppId) || !settings.AppId.All(char.IsDigit))
                    issues.Add(new(target, true, "Complete Google Play Games Android setup with the numeric app ID from Play Console.", "Open Google setup", OpenGoogle));
                try {
                    var source = File.Exists(Manifest) ? XDocument.Load(Manifest) : null;
                    if (source?.Root?.Element("application") == null)
                        issues.Add(new(target, true, "Google's generated Android manifest is missing. Run the vendor setup tool first.", "Open Google setup", OpenGoogle));
                    else {
                        if (settings != null && !MatchesAppId(source, settings.AppId))
                            issues.Add(new(target, true, "Google manifest app ID does not match PlayGamesSettings. Run the vendor setup tool; Auth does not copy or repair app IDs.", "Open Google setup", OpenGoogle));
                        if (!Suppressed(source))
                            issues.Add(new(target, true, "Choose " + AuthActions.ApplySuppression + " to update Google's Android manifest. This only defers profile creation; automatic sign-in, welcome UI, and Play Games history remain possible.", AuthActions.ApplySuppression, Apply));
                    }
                } catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Xml.XmlException) {
                    issues.Add(new(target, true, "Cannot read Google's Android manifest: " + error.Message, "Select manifest", SelectManifest));
                }
                if ((int)PlayerSettings.Android.minSdkVersion < 24)
                    issues.Add(new(target, true, "Play Games 2.3.0 requires Android API 24 or later.", "Open Player settings", () => SettingsService.OpenProjectSettings("Project/Player")));
            }
            if (target is BuildTarget.iOS) {
                var packages = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
                if (!packages.Any(package => package.name is "com.apple.unityplugin.gamekit" && package.version is "4.1.0") ||
                    !packages.Any(package => package.name is "com.apple.unityplugin.core" && package.version is "3.3.0")) {
                    issues.Add(new(target, true, "Install Apple GameKit 4.1.0 and Core 3.3.0 on macOS before building iOS. Windows simulation does not need these Apple-only SDKs.", "Open install instructions", OpenInstall));
                } else if (validateGameKit != null) validateGameKit(issues);
                else issues.Add(new(target, true, "Validate Game Center entitlements on macOS with iOS selected. The Apple vendor settings API is available only there.", "Open Apple settings", OpenApple));
            }
            return issues;

            static void SelectManifest() { UnityEditor.Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(Manifest); }
        }

        internal static bool MatchesAppId(XDocument document, string appId) {
            var entries = document.Root?.Element("application")?.Elements("meta-data").Where(item => (string)item.Attribute(android + "name") is "com.google.android.gms.games.APP_ID").ToArray();
            if (entries?.Length is not 1 || string.IsNullOrWhiteSpace(appId)) return false;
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
        internal static bool Suppressed(XDocument document) {
            var entries = document.Root?.Element("application")?.Elements("meta-data").Where(item => (string)item.Attribute(android + "name") == Suppression).ToArray();
            return entries?.Length is 1 && (string)entries[0].Attribute(android + "value") is "true";
        }
        internal static void Apply() { AuthManifestEdit.Apply(); }
        internal static void Apply(XDocument document) {
            var application = document.Root?.Element("application") ?? throw new InvalidOperationException("Run Google setup to create its manifest first.");
            var entries = application.Elements("meta-data").Where(item => (string)item.Attribute(android + "name") == Suppression).ToArray();
            foreach (var entry in entries) entry.Remove();
            application.Add(new XElement("meta-data", new XAttribute(android + "name", Suppression), new XAttribute(android + "value", "true")));
        }
        internal static void OpenGoogle() { GPGSAndroidSetupUI.MenuItemFileGPGSAndroidSetup(); }
        internal static void OpenApple() {
            if (UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Any(package => package.name is "com.apple.unityplugin.gamekit")) SettingsService.OpenProjectSettings("Project/Apple Build Settings");
            else OpenInstall();
        }
        internal static void OpenInstall() { AssetDatabase.OpenAsset(AssetDatabase.LoadAssetAtPath<UnityEngine.TextAsset>("Packages/com.riseon.auth/README.md")); }
    }
}