﻿﻿using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Tests {
    internal static class AuthDependencySetup {
        public static void Apply() {
            try {
                var assembly = AppDomain.CurrentDomain.GetAssemblies().Single(item => item.GetName().Name is "RiseOn.Debug.Editor");
                var type = assembly.GetType("RiseOn.Debug.Editor.DebugProjectSettings");
                var settings = type.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
                var compiler = assembly.GetType("RiseOn.Debug.Editor.DebugCompiler");
                compiler.GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,new[] { settings });
                UnityEngine.Debug.Log("AUTH_SANDBOX_DEBUG_SETUP_APPLIED");
            } catch (Exception error) { UnityEngine.Debug.LogException(error); EditorApplication.Exit(1); }
        }
    }
}