using System;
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
                        Write(edit.contents); edit.written = edit.contents;
                    } catch (Exception error) { UnityEngine.Debug.LogException(error); }
                }
            }
        }
        internal static void Apply() {
            var before = File.ReadAllText(AuthValidation.Manifest);
            var document = XDocument.Parse(before, LoadOptions.PreserveWhitespace);
            AuthValidation.Apply(document);
            var after = document.ToString();
            if (before == after) return;
            var edit = Resources.FindObjectsOfTypeAll<AuthManifestEdit>().FirstOrDefault();
            if (edit == null) { edit = CreateInstance<AuthManifestEdit>(); edit.hideFlags = HideFlags.HideAndDontSave; }
            if (edit.written != before) { Undo.ClearUndo(edit); edit.contents = edit.written = before; }
            var group = Undo.GetCurrentGroup();
            Undo.RegisterCompleteObjectUndo(edit, AuthActions.ApplySuppression);
            try { Write(after); edit.contents = edit.written = after; Undo.CollapseUndoOperations(group); }
            catch { edit.contents = before; Undo.RevertAllDownToGroup(group); throw; }
        }

        private static void Write(string contents) {
            var temporary = AuthValidation.Manifest + ".auth-tmp";
            try { File.WriteAllBytes(temporary, Encoding.UTF8.GetBytes(contents)); File.Replace(temporary, AuthValidation.Manifest, null); }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
            AssetDatabase.ImportAsset(AuthValidation.Manifest);
        }
    }
}