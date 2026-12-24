using System;
using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>Google's Play Games settings, as Google Play services 26 shows them over the game, with the accounts of the simulated device. Only the way to this game's account works.</summary>
    internal sealed class PlayGamesSettingsStandIn : PlatformStandIn {
        private bool managing;

        protected override Place Position => Place.Full;

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        protected override void Back() {
            if (managing) Show(false);
            else Close();
        }

        protected override VisualElement Draw() {
            var bar = Row(IconButton(new StandInIcon(StandInIcon.Mark.Back, 20, Look.Ink), Back), Text(managing ? "Manage sign in" : "Profile overview", 18, Look.Ink));
            bar[1].style.marginLeft = 8;
            Pad(bar, 8, 6);
            return Column(bar, Line(Look.Rule), managing ? Games() : Overview());
        }

        private VisualElement Overview() {
            var name = Text(Device.SignedIn?.name ?? "Not signed in", 24, Look.Ink);
            Pad(name, 20, 28);
            var title = Text("Privacy and settings", 14, Look.Accent);
            Pad(title, 20, 14);
            var entry = Button("", 0, Color.clear, Color.clear, 64, 0, () => Show(true));
            entry.style.alignItems              = Align.FlexStart;
            entry.style.justifyContent          = Justify.Center;
            entry.style.unityFontStyleAndWeight = FontStyle.Normal;
            entry.style.letterSpacing           = 0;
            entry.Add(Text("Sign in account", 17, Look.Ink));
            entry.Add(Text("Default account for games", 14, Look.Muted));
            Pad(entry, 20, 8);
            return Column(name, Line(Look.Rule), title, entry);
        }

        private VisualElement Games() {
            var title = Text("Change the account by game", 14, Look.Accent);
            Pad(title, 20, 14);
            var game = Column(Text(Application.productName, 17, Look.Ink), Text(Device.SignedIn?.name ?? "Signed out", 14, Look.Muted));
            game.style.flexGrow   = 1;
            game.style.flexShrink = 1;
            var row = Row(game, Button("Change", 15, Look.Accent, Color.clear, 48, 24, () => Choose().Forget()));
            Pad(row, 20, 8);
            return Column(title, row);

            async UniTaskVoid Choose() {
                await new PlayGamesAccountStandIn().ShowAsync();
                Redraw();
            }
        }

        private void Show(bool manage) {
            managing = manage;
            Redraw();
        }
    }

    /// <summary>The dialog in which the player picks the account of one game, or signs out of it. Nothing changes before Save.</summary>
    internal sealed class PlayGamesAccountStandIn : PlatformStandIn {
        private SimulatedAccount picked = Device.SignedIn;

        protected override Place Position => Place.Center;

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        protected override void Back() { Close(); }

        protected override VisualElement Draw() {
            var title = Text("Select a mode for this game", 20, Look.Ink);
            Pad(title, 24, 20);
            var modes = new ScrollView();
            foreach (var account in Device.accounts) modes.Add(Mode(account.name, account));
            modes.Add(Mode("Sign out", null));
            var buttons = Row(Button("Cancel", 15, Look.Accent, Color.clear, 48, 24, Close), Button("Save", 15, Look.Accent, Color.clear, 48, 24, Save));
            buttons.style.justifyContent = Justify.FlexEnd;
            Pad(buttons, 16, 8);
            return Column(title, modes, buttons);

            VisualElement Mode(string text, SimulatedAccount account) {
                var mode = Button("", 0, Look.Ink, Color.clear, 48, 0, () => {
                    picked = account;
                    Redraw();
                });
                var dot = new VisualElement();
                dot.style.width       = dot.style.height = 20;
                dot.style.marginRight = 16;
                Round(dot, 10, 10);
                Border(dot, picked == account ? 6 : 2, picked == account ? Look.Accent : Look.Muted);
                mode.style.flexDirection = FlexDirection.Row;
                mode.style.alignItems    = Align.Center;
                mode.Add(dot);
                mode.Add(Text(text, 16, Look.Ink));
                Pad(mode, 24, 4);
                return mode;
            }

            void Save() {
                if (picked != Device.SignedIn) {
                    if (picked == null) Device.SignOut();
                    else Device.SignIn(picked);
                }
                Close();
            }
        }
    }
}