using System.Threading.Tasks;
using NUnit.Framework;

namespace RiseOn.Auth.Tests {
    internal sealed class AccountHelpTests {
        [Test] public async Task OutsidePlayModeNothingOpens() {
            var result = await AuthSdk.OpenAccountHelpAsync();
            Assert.That(result.Code, Is.EqualTo(AuthCode.Unsupported));
            Assert.That(result.Error.Operation, Is.EqualTo("OpenAccountHelpAsync"));
        }
    }
}