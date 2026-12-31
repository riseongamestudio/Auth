using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Auth.Editor {
    internal sealed class AuthGreetingStandIn : PlatformStandIn {
        private readonly string player;
        private readonly CancellationTokenSource lifetime = new();
        private int phase;
        private bool finished;

        internal AuthGreetingStandIn(string player) { this.player = player; }

        protected override Place Position => Place.Top;
        protected override float Width => Look.IsIOS ? 388 : phase < 2 ? 56 : 368;
        protected override float Dim => 0;
        protected override Color Background => Color.clear;

        internal async UniTask PresentAsync() {
            var closed = ShowAsync();
            try {
                if (!Look.IsIOS) {
                    await UniTask.Delay(200, ignoreTimeScale: true, cancellationToken: lifetime.Token);
                    phase = 1;
                    Redraw();
                    await UniTask.Delay(350, ignoreTimeScale: true, cancellationToken: lifetime.Token);
                    phase = 2;
                    Redraw();
                }
                await UniTask.Delay(2500, ignoreTimeScale: true, cancellationToken: lifetime.Token);
                Close();
                await closed.AttachExternalCancellation(lifetime.Token);
            } catch (OperationCanceledException) when (lifetime.IsCancellationRequested) {
            } finally {
                finished = true;
                lifetime.Dispose();
            }
        }

        internal void Dismiss() {
            if (!finished) lifetime.Cancel();
            Close();
        }

        protected override VisualElement Draw() {
            var fill = Look.IsDark ? (Color) new Color32(0x20, 0x21, 0x24, 255) : Color.white;
            var ink = Look.IsDark ? Color.white : (Color) new Color32(0x20, 0x21, 0x24, 255);
            if (Look.IsIOS) {
                fill = PlatformLook.Clear(0, .44f, .5f);
                ink = Color.white;
            }
            var content = Row();
            if (!Look.IsIOS) GoogleTypeface(content);
            content.style.height = Look.IsIOS ? 38 : 56;
            content.style.backgroundColor = fill;
            Round(content, Look.IsIOS ? 10 : 28, Look.IsIOS ? 10 : 28);
            Pad(content, Look.IsIOS ? 8 : 4, 4);
            if (!Look.IsIOS && phase < 2) {
                content.style.justifyContent = Justify.Center;
                if (phase == 1) content.Add(new PlayGamesMark(32));
                return content;
            }
            content.Add(AuthPlayerAvatar.Create(player, Look.IsIOS ? 22 : 48));
            var words = Look.IsIOS
                ? Column(Text("Signed in as " + player, 14, ink, true))
                : Column(Text("Hi, " + player + "!", 17, ink), Text("Level 1", 17, ink));
            if (!Look.IsIOS) GoogleTypeface(words[0], true);
            words.style.marginLeft = 10;
            words.style.flexShrink = 1;
            content.Add(words);
            return content;
        }
    }

    internal static class AuthPlayerAvatar {
        internal static VisualElement Create(string name, float size) {
            var avatar = new Label(string.IsNullOrEmpty(name) ? "" : name[..1].ToUpperInvariant());
            avatar.style.width = avatar.style.height = size;
            avatar.style.flexShrink = 0;
            avatar.style.marginLeft = avatar.style.marginRight = avatar.style.marginTop = avatar.style.marginBottom = 0;
            avatar.style.paddingLeft = avatar.style.paddingRight = avatar.style.paddingTop = avatar.style.paddingBottom = 0;
            avatar.style.backgroundColor = (Color) new Color32(0x78, 0xE6, 0x92, 255);
            avatar.style.color = Color.white;
            avatar.style.fontSize = size * .46f;
            avatar.style.unityTextAlign = TextAnchor.MiddleCenter;
            avatar.style.borderTopLeftRadius = avatar.style.borderTopRightRadius = avatar.style.borderBottomLeftRadius = avatar.style.borderBottomRightRadius = size / 2;
            return avatar;
        }
    }

    internal sealed class PlayGamesMark : VisualElement {
        internal PlayGamesMark(float size) {
            style.width = style.height = size;
            generateVisualContent += context => {
                var p = context.painter2D;
                var s = contentRect.width / 32;
                p.fillColor = (Color) new Color32(0x00, 0xE6, 0xA0, 255);
                p.BeginPath();
                p.MoveTo(new Vector2(5, 2) * s);
                p.LineTo(new Vector2(29, 16) * s);
                p.LineTo(new Vector2(5, 30) * s);
                p.ClosePath();
                p.Fill();
                p.fillColor = (Color) new Color32(0x1F, 0x1F, 0x1F, 255);
                foreach (var point in new[] { new Vector2(9, 12), new Vector2(9, 20), new Vector2(16, 16) }) {
                    p.BeginPath();
                    p.Arc(point * s, 3 * s, 0, 360);
                    p.Fill();
                }
            };
        }
    }
}