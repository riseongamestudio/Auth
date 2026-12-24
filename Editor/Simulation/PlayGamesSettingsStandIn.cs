using System.Linq;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>Google's Play Games settings, as Google Play services 26 shows them over the game, with the accounts of the simulated device.</summary>
    internal sealed class PlayGamesSettingsStandIn : PlatformStandIn {
        private bool choosing;

        protected override Place Position => Place.Full;

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        protected override void Back() {
            if (choosing) Show(false);
            else Close();
        }

        protected override VisualElement Draw() {
            var bar = Row(IconButton(new StandInIcon(StandInIcon.Mark.Back, 20, Look.Ink), Back), Text(choosing ? "Sign in account" : "Profile overview", 18, Look.Ink));
            bar[1].style.marginLeft = 8;
            Pad(bar, 8, 6);
            return Column(bar, Line(Look.Rule), choosing ? Accounts() : Overview());
        }

        private VisualElement Overview() {
            var player = Device.SignedIn?.name;
            var name   = Text(player ?? "Not signed in", 24, Look.Ink);
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            Pad(name, 20, 36);
            var title = Text("Privacy and settings", 14, Look.Accent);
            Pad(title, 20, 14);
            return Column(name, Line(Look.Rule), title, Item("Sign in account", player ?? "Choose an account", () => Show(true)));
        }

        private VisualElement Accounts() {
            var list = new ScrollView();
            foreach (var account in Device.accounts.ToList()) {
                list.Add(Item(account.name, account == Device.SignedIn ? "Signed in" : null, () => {
                    Device.SignIn(account);
                    Show(false);
                }));
            }
            list.Add(Line(Look.Rule));
            list.Add(Item("Add another account", null, () => {
                Device.SignIn(Device.Add());
                Show(false);
            }));
            list.Add(Item("Don't sign in", null, () => {
                Device.SignOut();
                Show(false);
            }));
            return list;
        }

        private VisualElement Item(string title, string note, System.Action clicked) {
            var item = Button("", 0, Color.clear, Color.clear, 64, 0, clicked);
            item.style.alignItems              = Align.FlexStart;
            item.style.justifyContent          = Justify.Center;
            item.style.unityFontStyleAndWeight = FontStyle.Normal;
            item.style.letterSpacing           = 0;
            item.Add(Text(title, 17, Look.Ink));
            if (note != null) item.Add(Text(note, 14, Look.Muted));
            Pad(item, 20, 8);
            return item;
        }

        private void Show(bool accounts) {
            choosing = accounts;
            Redraw();
        }
    }
}