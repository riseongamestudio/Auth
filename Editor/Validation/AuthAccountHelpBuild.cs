﻿﻿#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.iOS.Xcode;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthAccountHelpBuild : IPostprocessBuildWithReport {
        public int callbackOrder => 1000;
        public void OnPostprocessBuild(BuildReport report) {
            if (report.summary.platform != BuildTarget.iOS) return;
            var path = PBXProject.GetPBXProjectPath(report.summary.outputPath);
            var project = new PBXProject(); project.ReadFromFile(path);
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "SafariServices.framework", true);
            File.WriteAllText(path, project.WriteToString());
        }
    }
}
#endif