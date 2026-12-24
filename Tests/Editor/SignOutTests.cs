using System.Threading.Tasks;
using NUnit.Framework;

namespace RiseOn.Auth.Tests {
    internal sealed class SignOutTests {
        [Test] public async Task OutsidePlayModeNothingShows() {
            var result = await AuthSdk.ShowSignOutAsync();
            Assert.That(result.Code, Is.EqualTo(AuthCode.Unsupported));
            Assert.That(result.Error.Operation, Is.EqualTo("ShowSignOutAsync"));
        }

        [TestCase("vi-VN", 1), TestCase("es", 2), TestCase("es-ES", 2), TestCase("es-MX", 3), TestCase("pt-PT", 5), TestCase("zh-CN", 19), TestCase("zh-Hans-HK", 19), TestCase("zh-TW", 20), TestCase("nn-NO", 28), TestCase("sw-KE", 0)]
        public void TheGuideSpeaksTheDevicesLanguage(string tag, int place) { Assert.That(SignOutGuide.Find(tag), Is.EqualTo(place)); }
    }
}