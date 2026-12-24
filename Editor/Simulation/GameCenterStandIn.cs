using System;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>The player's Game Center profile, as iOS 17 shows it over the game, and the Game Center settings of the device behind its menu, with the accounts of the simulated device.</summary>
    internal sealed class GameCenterStandIn : PlatformStandIn {
        private enum Page { Profile, Menu, Settings }

        private static readonly Color Panel = new(1, 1, 1, .1f);

        private Page page;

        protected override Place Position => Place.Full;
        // The profile is dark in both themes; the settings follow the device's.
        protected override Color Background => page is Page.Settings ? Look.IsDark ? Color.black : new Color(.95f, .95f, .97f) : new Color(.11f, .29f, .36f);

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        protected override void Back() {
            // Signed out in the settings: there is no profile to come back to.
            if (page is Page.Profile || Device.SignedIn == null) Close();
            else Show(Page.Profile);
        }

        protected override VisualElement Draw() => page is Page.Settings ? Settings() : Profile();

        private VisualElement Profile() {
            var more = Button("•••", 14, Color.white, Panel, 44, 22, () => Show(page is Page.Menu ? Page.Profile : Page.Menu));
            more.style.width = 44;
            var close = IconButton(new StandInIcon(StandInIcon.Mark.Close, 16, Color.white), Close);
            close.style.backgroundColor = Panel;
            close.style.marginLeft      = 8;
            Round(close, 22, 22);
            var bar = Row(more, close);
            bar.style.justifyContent = Justify.FlexEnd;
            Pad(bar, 16, 12);

            if (Device.SignedIn is not { } player) return bar;

            var name    = player.name;
            var picture = Text(name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : "?", 56, Color.white);
            picture.style.width           = picture.style.height = 116;
            picture.style.alignSelf       = Align.Center;
            picture.style.unityTextAlign  = TextAnchor.MiddleCenter;
            picture.style.backgroundColor = new Color(.6f, .9f, .62f);
            Round(picture, 58, 58);

            var title = Text(name, 26, Color.white, true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            Pad(title, 20, 20);

            var view = Column(bar, picture, title, Group(Panel, Item("Achievements", Color.white, null)), Group(Panel, Item("Friends", Color.white, null)));
            if (page is not Page.Menu) return view;

            var menu = Group(new Color(.2f, .27f, .27f), Item("Profile Settings", Color.white, () => Show(Page.Settings)));
            menu.style.position = UnityEngine.UIElements.Position.Absolute;
            menu.style.top      = 62;
            menu.style.right    = 16;
            menu.style.width    = 230;
            view.Add(menu);
            return view;
        }

        private VisualElement Settings() {
            var back = Button("◀ " + Application.productName, 13, Look.Ink, Color.clear, 44, 0, Back);
            back.style.alignSelf = Align.FlexStart;
            Pad(back, 16, 0);
            var title = Text("Game Center", 17, Look.Ink, true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            Pad(title, 16, 10);

            var card = Look.IsDark ? new Color(.11f, .11f, .12f) : Color.white;
            var view = Column(back, title);
            if (Device.SignedIn is { } player) {
                view.Add(Caption("Nickname"));
                view.Add(Group(card, Item(player.name, Look.Ink, null)));
                view.Add(Group(card, Item("Sign Out", Look.Warning, () => {
                    Device.SignOut();
                    Redraw();
                }, TextAnchor.MiddleCenter)));
                return view;
            }

            view.Add(Caption("Sign in with"));
            var accounts = new ScrollView();
            foreach (var account in Device.accounts) accounts.Add(Group(card, Item(account.name, Look.Accent, () => SignIn(account))));
            accounts.Add(Group(card, Item("Use another account", Look.Accent, () => SignIn(Device.Add()))));
            view.Add(accounts);
            return view;

            void SignIn(SimulatedAccount account) {
                Device.SignIn(account);
                Redraw();
            }

            VisualElement Caption(string text) {
                var caption = Text(text.ToUpperInvariant(), 13, Look.Muted);
                Pad(caption, 32, 6);
                return caption;
            }
        }

        private static VisualElement Group(Color fill, VisualElement item) {
            var group = Column(item);
            group.style.marginLeft      = group.style.marginRight = 16;
            group.style.marginBottom    = 16;
            group.style.backgroundColor = fill;
            Round(group, 12, 12);
            return group;
        }

        // Without an action it is there for the look only.
        private static VisualElement Item(string text, Color color, Action clicked, TextAnchor align = TextAnchor.MiddleLeft) {
            VisualElement item;
            if (clicked == null) {
                item = Text(text, 17, color);
                item.style.minHeight = 50;
            } else item = Button(text, 17, color, Color.clear, 50, 0, clicked);
            item.style.unityTextAlign          = align;
            item.style.unityFontStyleAndWeight = FontStyle.Normal;
            item.style.letterSpacing           = 0;
            Pad(item, 16, 4);
            return item;
        }

        private void Show(Page next) {
            page = next;
            Redraw();
        }
    }
}