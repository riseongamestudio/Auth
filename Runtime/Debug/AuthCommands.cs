using System.Threading.Tasks;
using RiseOn.Debug;

namespace RiseOn.Auth {
    internal static partial class AuthCommands {
        [DebugAction("Auth / Status")]
        private static DebugResult Status() {
            var state = AuthSdk.State;
            // Identity, photo URLs, and credentials never enter diagnostic output.
            return DebugResult.Success($"{state.Platform}: {state.Status}; generation={state.Generation}; version={state.Version}; error={state.Error}");
        }
        [DebugAction("Auth / Connect")]
        private static async Task<DebugResult> Connect() {
            var result = await AuthSdk.ConnectAsync();
            return result.Succeeded ? DebugResult.Success(result.Value.Status.ToString()) : DebugResult.Failed(result.Error.ToString());
        }
    }
}