using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    /// <summary>An account on the simulated device.</summary>
    [Serializable]
    internal sealed class SimulatedAccount {
        public string id;
        public string name;

        public SimulatedAccount(string id, string name) {
            this.id   = id;
            this.name = name;
        }
    }

    /// <summary>The simulated device: its accounts, and who is signed in. The settings page, the stand-ins and the CLI all change it here, and a running game notices at once.</summary>
    [FilePath("UserSettings/RiseOn/AuthSimulation/Settings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class AuthSimulationSettings : ScriptableSingleton<AuthSimulationSettings> {
        internal const int MinOrder = 30000, MaxOrder = 32767;

        [SerializeField] internal List<SimulatedAccount> accounts = new() { new("simulation-self", "Simulated player"), new("simulation-other", "Other simulated player") };
        // Empty when nobody is signed in.
        [SerializeField] internal string signedIn = "simulation-self";
        [SerializeField] internal AuthScenario scenario = AuthScenario.Success;
        [SerializeField] internal int sortingOrder = MinOrder;

        /// <summary>Null when nobody is signed in.</summary>
        internal SimulatedAccount SignedIn => accounts.Find(account => account.id == signedIn);

        internal void SignIn(SimulatedAccount account) { Change("Sign in to a simulated account", () => signedIn = account.id); }

        internal void SignOut() { Change("Sign out of the simulated account", () => signedIn = ""); }

        internal SimulatedAccount Add() {
            var number = accounts.Count + 1;
            while (accounts.Exists(account => account.name == Name(number))) number++;
            var added = new SimulatedAccount("simulation-" + Guid.NewGuid().ToString("N"), Name(number));
            Change("Add a simulated account", () => accounts.Add(added));
            return added;

            static string Name(int number) => $"Simulated player {number}";
        }

        internal void Rename(SimulatedAccount account, string name) { Change("Rename a simulated account", () => account.name = name); }

        // Removing the account in use signs it out, as on a device.
        internal void Remove(SimulatedAccount account) { Change("Remove a simulated account", () => accounts.Remove(account)); }

        internal void Change(string undoName, Action change) {
            Undo.RecordObject(this, undoName);
            change();
            Store();
        }

        internal void Store() {
            Save(true);
            AuthSimulation.Current?.Follow();
        }
    }
}