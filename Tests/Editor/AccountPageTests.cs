using System.Threading.Tasks;
using NUnit.Framework;

namespace RiseOn.Auth.Tests {
    internal sealed class AccountPageTests {
        [Test] public async Task OutsidePlayModeNothingOpens() {
            var result = await AuthSdk.ManageAccountAsync();
            Assert.That(result.Code, Is.EqualTo(AuthCode.Unsupported));
            Assert.That(result.Error.Operation, Is.EqualTo("ManageAccountAsync"));
        }
    }
}