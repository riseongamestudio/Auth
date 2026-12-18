﻿using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.Compilation;
using UnityEngine;
using RiseOn.Auth.Editor;

namespace RiseOn.Auth.Tests {
    internal static class AuthEvidence {
        private static string Output => Environment.GetCommandLineArgs().SkipWhile(value => value is not "-authOutput").Skip(1).FirstOrDefault() ?? "Library/AuthEvidence";
        public static void Compile() {
            try {
                Directory.CreateDirectory(Output);
                foreach (var target in new[] { BuildTarget.Android, BuildTarget.iOS }) {
                    var folder = System.IO.Path.Combine(Output, target.ToString()); Directory.CreateDirectory(folder);
                    var result = PlayerBuildInterface.CompilePlayerScripts(new ScriptCompilationSettings {
                        target = target, group = BuildPipeline.GetBuildTargetGroup(target), extraScriptingDefines = new[] { "ODIN_INSPECTOR_4_1" }
                    }, folder);
                    var names = result.assemblies?.ToArray() ?? Array.Empty<string>();
                    File.WriteAllLines(System.IO.Path.Combine(folder, "assemblies.txt"), names);
                    if (!names.Any(name => System.IO.Path.GetFileName(name) is "RiseOn.Auth.dll")) throw new InvalidOperationException(target + " did not compile RiseOn.Auth.");
                    if (target is BuildTarget.iOS && !names.Any(name => System.IO.Path.GetFileName(name) is "RiseOn.Auth.GameKit.dll")) throw new InvalidOperationException("iOS did not compile the installed GameKit adapter.");
                    UnityEngine.Debug.Log("AUTH_COMPILE_OK " + target + " " + names.Length);
                }
                File.WriteAllText(System.IO.Path.Combine(Output, "compile-passed.txt"), "Android and iOS player assemblies compiled with Odin.");
            } catch (Exception error) { UnityEngine.Debug.LogException(error); EditorApplication.Exit(1); }
        }

    }
}