﻿﻿using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    [InitializeOnLoad]
    internal sealed class AuthManifestEdit : ScriptableObject {
        [SerializeField] private string contents;
        private string written {
            get => SessionState.GetString("RiseOn.Auth.ManifestWritten", "");
            set => SessionState.SetString("RiseOn.Auth.ManifestWritten", value);
        }
        static AuthManifestEdit() { Undo.undoRedoPerformed += Restore;
            static void Restore() {
                foreach (var edit in Resources.FindObjectsOfTypeAll<AuthManifestEdit>()) {
                    if (edit.contents == edit.written) continue;
                    try {
                        var actual = File.ReadAllText(AuthValidation.Manifest);
                        if (actual != edit.written) throw new IOException("The Google manifest changed outside this Undo action. Auth will not overwrite it.");
                        Write(edit.contents, edit.written); edit.written = edit.contents;
                    } catch (Exception error) { UnityEngine.Debug.LogException(error); }
                }
            }
        }
        internal static void Apply(AuthProfileCreation policy, string expected = null) {
            var before = File.ReadAllText(AuthValidation.Manifest);
            if (expected != null && expected != before) throw new IOException("The Google manifest changed since this page refreshed. Check setup before choosing a policy.");
            var document = XDocument.Parse(before, LoadOptions.PreserveWhitespace);
            var original = document.ToString();
            AuthValidation.Apply(document, policy);
            var after = document.ToString();
            if (original == after) return;
            var edit = Resources.FindObjectsOfTypeAll<AuthManifestEdit>().FirstOrDefault();
            if (edit == null) { edit = CreateInstance<AuthManifestEdit>(); edit.hideFlags = HideFlags.HideAndDontSave; }
            if (edit.written != before) { Undo.ClearUndo(edit); edit.contents = edit.written = before; }
            var group = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(edit, policy == AuthProfileCreation.GoogleDefault ? AuthActions.UseGoogleDefault : AuthActions.DeferProfileCreation);
            try { Write(after, before); edit.contents = edit.written = after; Undo.CollapseUndoOperations(group); }
            catch { edit.contents = before; Undo.RevertAllDownToGroup(group); throw; }
        }

        private static void Write(string contents, string expected) {
            var temporary = AuthValidation.Manifest + ".auth-" + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
                    var bytes = Encoding.UTF8.GetBytes(contents); stream.Write(bytes, 0, bytes.Length);
                }
                if (File.ReadAllText(AuthValidation.Manifest) != expected) throw new IOException("The Google manifest changed outside this action. Auth will not overwrite it.");
                File.Replace(temporary, AuthValidation.Manifest, null);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            AssetDatabase.ImportAsset(AuthValidation.Manifest);
        }
    }
}