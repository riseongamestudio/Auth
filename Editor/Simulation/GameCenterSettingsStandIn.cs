using System;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>Settings of the device, which opens on its front page as from iOS 26 on, with the accounts of the simulated device under Game Center.</summary>
    internal sealed class GameCenterSettingsStandIn : PlatformStandIn {
        protected override Place Position => Place.Full;
        protected override Color Background => Look.IsDark ? Color.black : new Color(.95f, .95f, .97f);

        private bool front = true;

        private static AuthSimulationSettings Device => AuthSimulationSettings.instance;

        protected override void Back() { Close(); }

        protected override VisualElement Draw() {
            var back = Button("◀ " + Application.productName, 13, Look.Ink, Color.clear, 44, 0, Close);
            back.style.alignSelf = Align.FlexStart;
            Pad(back, 16, 0);
            var title = Text(front ? "Settings" : "Game Center", 17, Look.Ink, true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            Pad(title, 16, 10);

            var view = Column(back, title);
            if (front) {
                view.Add(Item("Game Center", Look.Ink, () => {
                    front = false;
                    Redraw();
                }));
                return view;
            }

            if (Device.SignedIn is { } player) {
                view.Add(Caption("Nickname"));
                view.Add(Item(player.name, Look.Ink, null));
                view.Add(Item("Sign Out", Look.Warning, () => {
                    Device.SignOut();
                    Redraw();
                }, TextAnchor.MiddleCenter));
                return view;
            }

            view.Add(Caption("Sign in"));
            var accounts = new ScrollView();
            foreach (var account in Device.accounts) accounts.Add(Item(account.name, Look.Accent, () => SignIn(account)));
            accounts.Add(Item("Use another account", Look.Accent, () => SignIn(Device.Add())));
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

            // Without an action it is there for the look only.
            VisualElement Item(string text, Color color, Action clicked, TextAnchor align = TextAnchor.MiddleLeft) {
                VisualElement item = clicked == null ? Text(text, 17, color) : Button(text, 17, color, Color.clear, 50, 0, clicked);
                item.style.minHeight               = 50;
                item.style.marginLeft              = item.style.marginRight = 16;
                item.style.marginBottom            = 16;
                item.style.backgroundColor         = Look.IsDark ? new Color(.11f, .11f, .12f) : Color.white;
                item.style.unityTextAlign          = align;
                item.style.unityFontStyleAndWeight = FontStyle.Normal;
                item.style.letterSpacing           = 0;
                Pad(item, 16, 4);
                Round(item, 12, 12);
                return item;
            }
        }
    }
}