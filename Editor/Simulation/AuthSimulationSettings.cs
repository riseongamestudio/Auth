﻿﻿using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    [FilePath("Library/RiseOn/AuthSimulation/Settings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class AuthSimulationSettings : ScriptableSingleton<AuthSimulationSettings> {
        [SerializeField] internal AuthPlatform platform = AuthPlatform.Android;
        [SerializeField] internal AuthScenario scenario = AuthScenario.Success;
        [SerializeField] internal int sortingOrder = 30000;
        internal void Store() { Save(true); }
    }
}