﻿﻿using System;
using System.Linq;
using System.Xml.Linq;

namespace RiseOn.Auth.Editor {
    internal enum AuthProfileCreation { GoogleDefault, Defer }

    // The vendor manifest is the only stored policy. Reading never normalizes it.
    internal static class AuthProfilePolicy {
        internal const string Metadata = "com.google.android.gms.games.SUPPRESS_GAME_PROFILE_CREATION";
        private static readonly XNamespace android = "http://schemas.android.com/apk/res/android";
        internal static bool TryRead(XDocument document, out AuthProfileCreation policy, out string error) {
            policy = AuthProfileCreation.GoogleDefault;
            error = null;
            if (document?.Root?.Name != XName.Get("manifest") || document.Root.Elements("application").Count() != 1) {
                error = "Google's manifest must contain exactly one application."; return false;
            }
            var entries = document.Root.Element("application").Elements("meta-data")
                .Where(item => (string)item.Attribute(android + "name") == Metadata).ToArray();
            if (entries.Length == 0) return true;
            if (entries.Length != 1) { error = "Google profile creation metadata is duplicated. Resolve it in the vendor manifest."; return false; }
            var entry = entries[0];
            var value = (string)entry.Attribute(android + "value");
            if (entry.Attribute(android + "resource") != null || value is not ("true" or "false")) {
                error = "Google profile creation metadata must be a literal true or false value."; return false;
            }
            policy = value == "true" ? AuthProfileCreation.Defer : AuthProfileCreation.GoogleDefault;
            return true;
        }
        internal static void Set(XDocument document, AuthProfileCreation policy) {
            if (policy is not (AuthProfileCreation.GoogleDefault or AuthProfileCreation.Defer)) throw new ArgumentOutOfRangeException(nameof(policy));
            if (!TryRead(document, out var current, out var error)) throw new InvalidOperationException(error);
            var application = document.Root.Element("application");
            var entry = application.Elements("meta-data").SingleOrDefault(item => (string)item.Attribute(android + "name") == Metadata);
            if (policy == AuthProfileCreation.GoogleDefault) { entry?.Remove(); return; }
            if (current == AuthProfileCreation.Defer) return;
            if (entry != null) entry.SetAttributeValue(android + "value", "true");
            else application.Add(new XElement("meta-data", new XAttribute(android + "name", Metadata), new XAttribute(android + "value", "true")));
        }
    }
}