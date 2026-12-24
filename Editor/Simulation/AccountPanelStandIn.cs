using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>The account panel of RiseOnAuth.mm, with the account of the simulated device. Its second button opens a stand-in of the device's Game Center settings.</summary>
    internal sealed class AccountPanelStandIn : PlatformStandIn {
        private const int AccountPoll = 250;

        protected override Place Position => Place.Bottom;
        protected override Color Background => Look.IsDark ? new Color(.11f, .11f, .12f) : new Color(.95f, .95f, .97f);

        private static string Player => AuthSimulationSettings.instance.SignedIn?.name;

        protected override void Back() { Close(); }

        protected override VisualElement Draw() {
            var words = GameCenterWords.English;
            var name  = Player;

            var title = Text("Game Center", 17, Look.Ink, true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.flexGrow       = 1;
            title.style.marginLeft     = 44;
            var bar = Row(title, IconButton(new StandInIcon(StandInIcon.Mark.Close, 14, Look.Muted), Close));
            Pad(bar, 8, 8);

            var content = new VisualElement();
            Pad(content, 20, 8);
            content.style.paddingBottom = 20;
            if (name != null) {
                content.Add(Avatar(name, 88));
                var label = Text(name, 22, Look.Ink);
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                Pad(label, 0, 16);
                content.Add(label);
                var profile = Button(words[1], 17, Color.white, Look.Accent, 50, 12, () => new GameCenterProfileStandIn(name).ShowAsync().Forget());
                profile.style.marginBottom = 16;
                content.Add(profile);
            }
            var way   = Text($"{words[2]} › Game Center", 17, Look.Ink, true);
            var there = Text(name == null ? words[7] : string.Join(" · ", words[3], words[4], words[5], words[6]), 15, Look.Muted);
            var settings = Button("", 0, Color.clear, Look.IsDark ? new Color(.17f, .17f, .18f) : Color.white, 50, 14, () => new GameCenterSettingsStandIn().ShowAsync().Forget());
            settings.style.alignItems = Align.FlexStart;
            settings.style.unityFontStyleAndWeight = FontStyle.Normal;
            settings.style.letterSpacing = 0;
            there.style.unityTextAlign = TextAnchor.UpperLeft;
            Pad(settings, 16, 14);
            settings.Add(way);
            settings.Add(there);
            content.Add(settings);

            var view = Column(bar, content);
            view.schedule.Execute(() => {
                if (Player != name) Redraw();
            }).Every(AccountPoll);
            return view;
        }

        internal static VisualElement Avatar(string name, float size) {
            var picture = Text(name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : "?", size * .48f, Color.white);
            picture.style.width           = picture.style.height = size;
            picture.style.alignSelf       = Align.Center;
            picture.style.unityTextAlign  = TextAnchor.MiddleCenter;
            picture.style.backgroundColor = new Color(.6f, .9f, .62f);
            Round(picture, size / 2, size / 2);
            return picture;
        }
    }
}