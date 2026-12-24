using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    /// <summary>The player's Game Center profile, as iOS shows it over the game. Its rows are there for the look only.</summary>
    internal sealed class GameCenterProfileStandIn : PlatformStandIn {
        private static readonly Color Panel = new(1, 1, 1, .1f);

        private readonly string player;

        internal GameCenterProfileStandIn(string player) { this.player = player; }

        protected override Place Position => Place.Full;
        // Dark in both themes.
        protected override Color Background => new(.11f, .29f, .36f);

        protected override void Back() { Close(); }

        protected override VisualElement Draw() {
            var close = IconButton(new StandInIcon(StandInIcon.Mark.Close, 16, Color.white), Close);
            close.style.backgroundColor = Panel;
            Round(close, 22, 22);
            var bar = Row(close);
            bar.style.justifyContent = Justify.FlexEnd;
            Pad(bar, 16, 12);

            var title = Text(player, 26, Color.white, true);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            Pad(title, 20, 20);
            return Column(bar, AccountPanelStandIn.Avatar(player, 116), title, Item("Achievements"), Item("Friends"));

            static VisualElement Item(string text) {
                var item = Text(text, 17, Color.white);
                item.style.minHeight       = 50;
                item.style.marginLeft      = item.style.marginRight = 16;
                item.style.marginBottom    = 16;
                item.style.unityTextAlign  = TextAnchor.MiddleLeft;
                item.style.backgroundColor = Panel;
                Pad(item, 16, 4);
                Round(item, 12, 12);
                return item;
            }
        }
    }
}