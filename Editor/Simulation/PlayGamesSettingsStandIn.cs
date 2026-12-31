using System;
using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>The captured Play Games profile overview, with the simulated device accounts.</summary>
    internal sealed class PlayGamesSettingsStandIn : PlatformStandIn {
        private bool managing;

        protected override Place Position => Place.Full;
        protected override Color Background => Look.IsDark ? (Color) new Color32(0x20, 0x21, 0x24, 255) : Color.white;

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        protected override void Back() {
            if (managing) Show(false);
            else Close();
        }

        protected override VisualElement Draw() {
            var bar = Row(IconButton(new StandInIcon(StandInIcon.Mark.Back, 20, Look.Ink), Back), Text(managing ? "Manage sign in" : "Profile overview", 15, Look.Ink));
            bar[1].style.marginLeft = 8;
            Pad(bar, 8, 2);
            bar.style.backgroundColor = Look.IsDark ? (Color) new Color32(0x32, 0x33, 0x37, 255) : (Color) new Color32(0xF1, 0xF3, 0xF4, 255);
            var scroll = new ScrollView();
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.style.flexGrow = 1;
            scroll.Add(managing ? Games() : Overview());
            var page = Column(bar, scroll);
            GoogleTypeface(page);
            page.style.flexGrow = 1;
            return page;
        }

        private VisualElement Overview() {
            var ink = Look.IsDark ? (Color) Color.white : (Color) new Color32(0x20, 0x21, 0x24, 255);
            var muted = Look.IsDark ? (Color) new Color32(0xBD, 0xC1, 0xC6, 255) : (Color) new Color32(0x5F, 0x63, 0x68, 255);
            var account = Device.SignedIn;
            var header = Button("", 0, Color.clear, Color.clear, 58, 0, () => Choose().Forget());
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.unityFontStyleAndWeight = FontStyle.Normal;
            header.style.letterSpacing = 0;
            Pad(header, 16, 0);
            header.Add(Text(account?.name ?? "Not signed in", 14, ink));
            var down = new StandInIcon(StandInIcon.Mark.Down, 18, muted);
            header.Add(down);
            var avatar = AuthPlayerAvatar.Create(account?.name ?? "", 96);
            avatar.style.alignSelf = Align.Center;
            avatar.style.marginTop = 24;
            var level = Text("1", 20, ink);
            level.style.position = UnityEngine.UIElements.Position.Absolute;
            level.style.width = level.style.height = 32;
            level.style.bottom = -16;
            level.style.left = 32;
            level.style.backgroundColor = (Color) new Color32(0x59, 0xD9, 0x81, 255);
            level.style.unityTextAlign = TextAnchor.MiddleCenter;
            Round(level, 16, 16);
            Border(level, 2, Background);
            avatar.Add(level);
            var name = Text(account?.name ?? "Not signed in", 24, ink);
            GoogleTypeface(name, true);
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            name.style.marginTop = 30;
            var counts = Row(Statistic("Games"), Statistic("Achievements"));
            counts.style.marginTop = 10;
            var profile = Column(header, Line(Look.IsDark ? Background : Look.Rule), avatar, name, counts);
            profile.style.backgroundColor = Look.IsDark ? (Color) new Color32(0x2C, 0x2D, 0x31, 255) : (Color) new Color32(0xF1, 0xF3, 0xF4, 255);
            profile.style.marginLeft = profile.style.marginRight = 16;
            profile.style.marginTop = 16;
            profile.style.paddingBottom = 24;
            Round(profile, 32, 32);
            profile.style.overflow = Overflow.Hidden;
            var title = Text("Privacy and settings", 14, Look.PlayGames);
            Pad(title, 20, 14);
            var entry = Button("", 0, Color.clear, Color.clear, 64, 0, () => Show(true));
            entry.style.alignItems = Align.FlexStart;
            entry.style.justifyContent = Justify.Center;
            entry.style.unityFontStyleAndWeight = FontStyle.Normal;
            entry.style.letterSpacing = 0;
            entry.Add(Text("Sign in account", 17, ink));
            entry.Add(Text("Default account for games", 14, muted));
            Pad(entry, 20, 8);
            return Column(profile, title, entry);

            VisualElement Statistic(string label) {
                var count = Text("—", 16, ink);
                var caption = Text(label, 14, muted);
                count.style.unityTextAlign = caption.style.unityTextAlign = TextAnchor.MiddleCenter;
                caption.style.marginTop = 8;
                var item = Column(count, caption);
                item.style.flexBasis = 0;
                item.style.flexGrow = 1;
                return item;
            }

            async UniTaskVoid Choose() {
                await new PlayGamesAccountStandIn().ShowAsync();
                Redraw();
            }
        }

        private VisualElement Games() {
            var title = Text("Change the account by game", 14, Look.PlayGames);
            Pad(title, 20, 14);
            var game = Column(Text(Application.productName, 17, Look.Ink), Text(Device.SignedIn?.name ?? "Signed out", 14, Look.Muted));
            game.style.flexGrow   = 1;
            game.style.flexShrink = 1;
            var row = Row(game, Button("Change", 15, Look.PlayGames, Color.clear, 48, 24, () => Choose().Forget()));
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
            var buttons = Row(Button("Cancel", 15, Look.PlayGames, Color.clear, 48, 24, Close), Button("Save", 15, Look.PlayGames, Color.clear, 48, 24, Save));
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
                Border(dot, picked == account ? 6 : 2, picked == account ? Look.PlayGames : Look.Muted);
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