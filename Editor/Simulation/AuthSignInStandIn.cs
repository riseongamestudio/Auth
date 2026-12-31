using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthSignInStandIn : PlatformStandIn {
        private SimulatedAccount selected;
        protected override Place Position => Look.IsIOS ? Place.Sheet : Place.Center;
        protected override float Width => 360;
        protected override Color Background => Look.Page;

        internal async UniTask<SimulatedAccount> ChooseAsync() {
            await ShowAsync();
            return selected;
        }

        internal void Cancel() { Close(); }
        protected override void Back() { Cancel(); }

        protected override VisualElement Draw() {
            var close = IconButton(new StandInIcon(StandInIcon.Mark.Close, 20, Look.Ink), Cancel);
            close.tooltip = "Cancel";
            var heading = Text(Look.IsIOS ? "Game Center" : "Sign in with Play Games", 22, Look.Ink, true);
            heading.style.flexGrow = 1;
            heading.style.flexShrink = 1;
            var bar = Row(heading, close);
            Pad(bar, 20, 12);
            var message = Text(Look.IsIOS ? "Sign in to Game Center" : "Choose an account", 18, Look.Ink);
            Pad(message, 24, 8);
            var accounts = new ScrollView();
            accounts.style.maxHeight = 280;
            foreach (var account in AuthSimulationSettings.instance.accounts) accounts.Add(Account(account.name, () => Pick(account)));
            accounts.Add(Account(Look.IsIOS ? "Use Another Apple Account" : "Add another account", () => Pick(AuthSimulationSettings.instance.Add())));
            var game = Text(Application.productName, 14, Look.Muted);
            Pad(game, 24, 16);
            return Column(bar, Line(Look.Rule), message, accounts, game);

            VisualElement Account(string name, System.Action clicked) {
                var button = Button(name, 17, Look.IsIOS ? Look.Accent : Look.PlayGames, Color.clear, 52, 0, clicked);
                button.style.unityTextAlign = TextAnchor.MiddleLeft;
                button.style.unityFontStyleAndWeight = FontStyle.Normal;
                button.style.letterSpacing = 0;
                Pad(button, 24, 8);
                return button;
            }
        }

        private void Pick(SimulatedAccount account) {
            selected = account;
            Close();
        }
    }
}