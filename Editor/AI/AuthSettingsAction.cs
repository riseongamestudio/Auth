using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Auth.Editor {
    /// <summary>The settings page's Create settings button for the CLI. The field is then set with <c>core.settings.set</c>.</summary>
    internal sealed class AuthSettingsAction : ICoreAction {
        internal const string Id = "auth.settings.create";

        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, kind = ActionKind.Mutation, headless = true, requiresRequestId = true,
            description = "Create the Auth settings asset with the default values",
            sideEffects = "Creates the project's Auth settings asset"
        };

        internal static void Register(List<ICoreAction> actions) {
            Revision.RegisterContext("auth.settings", () => EditorJsonUtility.ToJson(AuthSettingsProvider.Find()));
            ProviderRegistry.Register<EmptyActionInput>(new AuthSettingsAction(), actions);
        }

        public ActionPlan Preview(string inputJson) {
            ActionInput.Parse<EmptyActionInput>(inputJson);
            var plan = new ActionPlan { actionId = Id, inputJson = inputJson ?? "{}", revision = Revision.Current() };
            if (!AuthSettingsProvider.Find()) plan.changes = new List<FileChange> { SettingsAssetUtility.PlannedChange<AuthSettings>(AuthSettings.ResourceName) };
            return plan;
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Id || plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            if (AuthSettingsProvider.Find()) return new ActionResult { status = "noOp" };
            if (EditorApplication.isPlayingOrWillChangePlaymode) return new ActionResult { status = "needsInput", errorCode = "needsInput", message = "Stop Play mode first." };
            IssueService.RequireMutation();
            AuthSettingsProvider.LoadOrCreate();
            return new ActionResult { status = "applied", changed = true };
        }
    }
}