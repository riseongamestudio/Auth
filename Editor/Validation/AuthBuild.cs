﻿﻿using RiseOn.Debug;
using RiseOn.Debug.Editor;

namespace RiseOn.Auth.Editor {
    public static class AuthBuild {
        /// <summary>True only inside an explicit Tester or Marketing build request.</summary>
        public static bool AllowsNotSetUp => DebugBuild.CurrentType is DebugBuildType.Tester or DebugBuildType.Marketing;
        /// <summary>Reads Google's settings and manifest; malformed or partial setup is never absent.</summary>
        public static bool IsGooglePlayGamesNotSetUp => AuthValidation.GoogleNotSetUp();
    }
}