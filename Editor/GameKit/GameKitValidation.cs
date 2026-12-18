﻿﻿using System.Collections.Generic;
using System.Linq;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Auth.Editor {
    [InitializeOnLoad]
    internal static class GameKitValidation {
        static GameKitValidation() {
            AuthValidation.validateGameKit = Validate;

            static void Validate(List<SettingsIssue> issues) {
                // Read the vendor asset without DefaultProfile(), which creates or modifies it.
                var path = Apple.Core.AppleBuildProfile.DefaultBuildSettingsAssetPath;
                var profile = AssetDatabase.LoadAssetAtPath<Apple.Core.AppleBuildProfile>(path);
                var step = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Apple.GameKit.Editor.AppleGameKitBuildStep>().FirstOrDefault();
                if (profile == null || step == null || !step.IsEnabled || !profile.AutomateEntitlements)
                    issues.Add(new(BuildTarget.iOS, true, "Enable Apple.GameKit and automatic entitlements in the vendor's Apple Build Settings. Auth does not configure iCloud.", "Open Apple settings", AuthValidation.OpenApple));
            }
        }
    }
}