using System.Threading.Tasks;
using RiseOn.Debug;

namespace RiseOn.Auth {
    internal static partial class AuthCommands {
        [DebugAction("Show session status")]
        private static DebugResult Status() {
            var state = AuthSdk.State;
            // Identity, photo URLs, and credentials never enter diagnostic output.
            return DebugResult.Success($"{state.Platform}: {state.Status}; generation={state.Generation}; version={state.Version}; code={state.Code}; error={state.Error}");
        }
        [DebugAction("Connect")]
        private static async Task<DebugResult> Connect() {
            var result = await AuthSdk.ConnectAsync();
            return result.IsSuccess ? DebugResult.Success(result.Value.Status.ToString()) : DebugResult.Failed(result.ToString());
        }
    }
}