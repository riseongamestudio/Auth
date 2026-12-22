using Cysharp.Threading.Tasks;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Xml.Linq;
using NUnit.Framework;
using RiseOn.Auth.Editor;
using RiseOn.Debug;
using RiseOn.Debug.Editor;
using RiseOn.Core;

namespace RiseOn.Auth.Tests {
    public sealed class NotSetUpTests {

        [Test] public void StateByBuildTypeTable() {
            var fixtures = new (string name, string app, XDocument manifest, int state)[] {
                (name: "absent", app: "", manifest: (XDocument)null, state: 0),
                ("vendor default bytes", "", Manifest(@"\u003"), 0),
                ("entry missing", "", Manifest(null), 0),
                ("entry empty", "", Manifest(""), 0),
                ("application missing", "", XDocument.Parse("<manifest/>"), 0),
                ("ID only in settings", "123", (XDocument)null, 1),
                ("ID only in manifest", "", Manifest("123"), 1),
                ("mismatch", "123", Manifest("456", true), 1),
                ("nonnumeric", "wrong", Manifest("wrong", true), 1),
                ("Google default without suppression", "123", Manifest("123"), 2),
                ("wrong manifest root", "", XDocument.Parse("<wrong/>"), 1),
                ("complete", "123", Manifest(@"\u003123", true), 2)
            };
            foreach (var type in new[] { DebugBuildType.Final, DebugBuildType.Tester, DebugBuildType.Marketing }) using (new RequestScope(type)) {
                var unreadable = AuthValidation.AndroidIssues("", () => throw new System.IO.IOException("Unreadable fixture"), true);
                Assert.That(unreadable.Single().Blocking, Is.True, "unreadable/" + type);
                foreach (var row in fixtures) {
                    var issues = AuthValidation.AndroidIssues(row.app, row.manifest, true);
                    var blocked = issues.Any(issue => issue.Blocking);
                    Assert.That(blocked, Is.EqualTo(row.state is 1 || row.state is 0 && type is DebugBuildType.Final), row.name + "/" + type);
                    Assert.That(AuthValidation.IsNotSetUp(row.app, row.manifest), Is.EqualTo(row.state is 0), row.name);
                    if (row.state is 0) {
                        if (type is not DebugBuildType.Final) Assert.That(issues.Count, Is.EqualTo(1));
                        Assert.That(AuthValidation.AndroidIssues(row.app, row.manifest, false).Single().Blocking, Is.False);
                    }
                }
            }

            static XDocument Manifest(string value, bool suppressed = false) {
                return XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application>" +
                    (value == null ? "" : "<meta-data android:name='com.google.android.gms.games.APP_ID' android:value='" + value + "'/>") +
                    (suppressed ? "<meta-data android:name='" + AuthValidation.Suppression + "' android:value='true'/>" : "") + "</application></manifest>");
            }
        }
        [Test] public async Task AbsentServiceIsLocalOnlyAcrossConnectRefreshAndValidation() {
            AuthThread.Capture();
            using var session = new AuthSession(new NotSetUpPlatform());
            var connected = await session.Connect(false);
            Assert.That(connected.IsSuccess, Is.True);
            Assert.That(connected.Value.Status, Is.EqualTo(AuthStatus.LocalOnly));
            Assert.That(connected.Value.Code, Is.EqualTo(AuthCode.Configuration));
            Assert.That(connected.Value.Error.Message, Is.EqualTo(NotSetUpPlatform.Message));
            await session.RefreshAsync();
            Assert.That(session.State.Status, Is.EqualTo(AuthStatus.LocalOnly));
            Assert.That((await session.Connect(true)).Value.Status, Is.EqualTo(AuthStatus.LocalOnly));
        }
        [TestCase("@string/game_id")] [TestCase("@integer/game_id")] [TestCase("")]
        public void ResourceAppIdCannotMasqueradeAsAbsentOrMatchingSetup(string resource) {
            XDocument Manifest(bool withValue) => XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><application><meta-data android:name='com.google.android.gms.games.APP_ID' android:resource='" + resource + "'" + (withValue ? " android:value='123'" : "") + "/></application></manifest>");
            foreach (var type in new[] { DebugBuildType.Final, DebugBuildType.Tester, DebugBuildType.Marketing }) using (new RequestScope(type)) {
                var partial = Manifest(false);
                Assert.That(AuthValidation.IsNotSetUp("", partial), Is.False);
                Assert.That(AuthValidation.AndroidIssues("", partial, true).Any(issue => issue.Blocking), Is.True);
                var competing = Manifest(true);
                Assert.That(AuthValidation.MatchesAppId(competing, "123"), Is.False);
                Assert.That(AuthValidation.AndroidIssues("123", competing, true).Any(issue => issue.Blocking), Is.True);
            }
        }
        private sealed class RequestScope : IDisposable {
            private readonly FieldInfo field = typeof(DebugBuild).GetField("activeRequest", BindingFlags.Static | BindingFlags.NonPublic);
            private readonly object previous;
            internal RequestScope(DebugBuildType type) {
                previous = field.GetValue(null);
                var request = Activator.CreateInstance(field.FieldType, true);
                field.FieldType.GetField("type", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(request, type);
                field.SetValue(null, request);
            }
            public void Dispose() { field.SetValue(null, previous); }
        }
    }
}