using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    /// <summary>Fields left out stay as they are.</summary>
    [Serializable]
    internal sealed class AuthSimulationInput {
        /// <summary>The names of all accounts on the simulated device.</summary>
        public string[] accounts;
        /// <summary>The name of the account in use, or an empty string for nobody.</summary>
        public string signedIn;
        public AuthScenario? nextConnection;
        public int? overlayOrder;
    }

    /// <summary>The Editor simulation of the settings page, for the CLI.</summary>
    internal sealed class AuthSimulationAction : ICoreAction {
        internal const string Id = "auth.simulation.set";

        public ActionDescriptor Descriptor { get; } = new() {
            id = Id, kind = ActionKind.Mutation, headless = true, undo = true,
            description = "Set the accounts of the simulated device, who is signed in, and how the next connection ends. An empty input reports the current values",
            sideEffects = "Changes only this user's Editor simulation. A running game notices a change of account at once"
        };

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        internal static void Register(List<ICoreAction> actions) {
            Revision.RegisterContext("auth.simulation", Describe);
            ProviderRegistry.Register<AuthSimulationInput>(new AuthSimulationAction(), actions);
        }

        public ActionPlan Preview(string inputJson) {
            Parse(inputJson);
            return new ActionPlan { actionId = Id, inputJson = inputJson ?? "{}", revision = Revision.Current() };
        }

        public ActionResult Apply(ActionPlan plan, string expectedRevision) {
            if (plan == null || plan.actionId != Id || plan.revision != expectedRevision || plan.revision != Revision.Current()) return new ActionResult { status = "stalePlan", errorCode = "stalePlan" };
            var input  = Parse(plan.inputJson);
            var before = Describe();
            Device.Change("Change Auth simulation", () => {
                if (input.accounts != null) Device.accounts = Accounts(input.accounts);
                if (input.signedIn != null) Device.signedIn = Device.accounts.Find(account => account.name == input.signedIn)?.id ?? "";
                if (input.nextConnection is { } scenario) Device.scenario = scenario;
                if (input.overlayOrder is { } order) Device.sortingOrder = order;
            });
            var changed = Describe() != before;
            return new ActionResult { status = changed ? "applied" : "noOp", changed = changed, undo = changed, message = Describe() };
        }

        private static AuthSimulationInput Parse(string json) {
            var input = ActionInput.Parse<AuthSimulationInput>(json);
            var names = input.accounts ?? Device.accounts.Select(account => account.name).ToArray();
            if (input.accounts != null && (names.Any(string.IsNullOrWhiteSpace) || names.Distinct().Count() != names.Length)) throw new ArgumentException("accounts must be different names.");
            if (!string.IsNullOrEmpty(input.signedIn) && !names.Contains(input.signedIn)) throw new ArgumentException("signedIn must be one of the accounts: " + string.Join(", ", names) + ". Use an empty string for nobody.");
            if (input.overlayOrder is < AuthSimulationSettings.MinOrder or > AuthSimulationSettings.MaxOrder) throw new ArgumentException($"overlayOrder must be from {AuthSimulationSettings.MinOrder} to {AuthSimulationSettings.MaxOrder}.");
            return input;
        }

        // An account that keeps its name stays the same player, and so does one that only got a new name in its place.
        private static List<SimulatedAccount> Accounts(string[] names) => names.Select((name, index) => {
            var same = Device.accounts.Find(account => account.name == name);
            if (same == null && index < Device.accounts.Count && !names.Contains(Device.accounts[index].name)) same = Device.accounts[index];
            return new SimulatedAccount(same?.id ?? "simulation-" + Guid.NewGuid().ToString("N"), name);
        }).ToList();

        private static string Describe() => JsonConvert.SerializeObject(new {
            platform = AuthSimulation.Platform.ToString(), accounts = Device.accounts.Select(account => account.name), signedIn = Device.SignedIn?.name ?? "", nextConnection = Device.scenario.ToString(), overlayOrder = Device.sortingOrder
        });
    }
}