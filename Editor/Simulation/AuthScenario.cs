﻿﻿using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Auth.Editor {
    internal enum AuthScenario { Success, Canceled, InternalError, NoCallback, NativeBusy, ConfigurationError }
}