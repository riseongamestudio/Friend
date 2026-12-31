using RiseOn.Auth;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Friend.Editor {
    internal sealed class FriendScreenStandIn : PlatformStandIn {
        private readonly AuthPlayer target;
        private string recipient = "";
        internal FriendScreenStandIn(AuthPlayer target) { this.target = target; }
        protected override Place Position => Look.IsIOS ? Place.Sheet : Place.Full;
        protected override Color Background => Look.IsIOS ? Look.Page : Color.white;
        internal void Dismiss() { Close(); }
        protected override void Back() { Close(); }

        protected override VisualElement Draw() => target != null ? Existing() : Look.IsIOS ? Messages() : FindPlayers();

        private VisualElement FindPlayers() {
            var input = new TextField { value = recipient };
            input.textEdition.placeholder = "Find players";
            input.style.flexGrow = 1;
            input.style.fontSize = 22;
            var field = input.Q(className: "unity-base-text-field__input");
            field.style.backgroundColor = Color.clear;
            field.style.color = new Color(.36f, .38f, .4f);
            Border(field, 0, Color.clear);
            Pad(field, 8, 0);
            input.RegisterValueChangedCallback(change => recipient = change.newValue);
            var bar = Row(IconButton(new StandInIcon(StandInIcon.Mark.Back, 22, new Color(.36f, .38f, .4f)), Close), input);
            Pad(bar, 12, 0);
            bar.style.minHeight = 52;
            var page = Column(bar, Line(new Color(.9f, .9f, .9f)));
            var art = new FindPlayersArt();
            art.style.width = 140;
            art.style.height = 80;
            art.style.marginTop = 60;
            art.style.alignSelf = Align.Center;
            page.Add(art);
            GoogleTypeface(page);
            page.style.flexGrow = 1;
            return page;
        }

        private VisualElement Messages() {
            var title = Text("New Message", 17, Look.Ink, true);
            title.style.flexGrow = 1;
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            var close = IconButton(new StandInIcon(StandInIcon.Mark.Close, 18, Look.Ink), Close);
            close.style.backgroundColor = Look.Button;
            Round(close, 22, 22);
            var bar = Row(title, close);
            Pad(bar, 20, 12);
            var to = new TextField("To:") { value = recipient };
            to.style.fontSize = 17;
            to.RegisterValueChangedCallback(change => recipient = change.newValue);
            Pad(to, 20, 12);
            var input = to.Q(className: "unity-base-text-field__input");
            input.style.backgroundColor = Color.clear;
            input.style.color = Look.Ink;
            Border(input, 0, Color.clear);
            var self = AuthSdk.State.Self?.DisplayName ?? "Simulated player";
            var avatar = PlayerAvatar(self, 88);
            avatar.style.alignSelf = Align.Center;
            var name = Text(self, 17, Look.Ink, true);
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            name.style.marginTop = 10;
            var invitation = Column(avatar, name, Text("Friend Request", 17, Look.Ink));
            invitation[2].style.unityTextAlign = TextAnchor.MiddleCenter;
            invitation.style.marginTop = 100;
            invitation.style.marginLeft = invitation.style.marginRight = 56;
            invitation.style.backgroundColor = Look.IsDark ? new Color(.15f, .15f, .17f) : new Color(.96f, .95f, .97f);
            Pad(invitation, 20, 20);
            Round(invitation, 18, 18);
            var scroll = new ScrollView();
            scroll.style.flexGrow = scroll.style.flexShrink = 1;
            scroll.Add(invitation);
            var page = Column(bar, Line(Look.Rule), to, Line(Look.Rule), scroll);
            page.style.flexGrow = page.style.flexShrink = 1;
            return page;
        }

        private VisualElement Existing() {
            var title = Text(Look.IsIOS ? "Add Friends" : target == null ? "Add friends" : "Player profile", 20, Look.Ink, true);
            title.style.flexGrow = 1;
            title.style.flexShrink = 1;
            var close = Button(Look.IsIOS ? "Done" : "Close", 17, Look.IsIOS ? Look.Accent : Look.PlayGames, Color.clear, 44, 0, Close);
            Pad(close, 12, 0);
            var bar = Row(title, close);
            Pad(bar, 20, 12);
            var content = new ScrollView();
            content.style.flexGrow = 1;
            var heading = Text(Look.IsIOS ? "Invite Friends" : target?.DisplayName ?? "Find friends", 24, Look.Ink, true);
            Pad(heading, 24, 24);
            content.Add(heading);
            var detail = Text(Look.IsIOS ? "Invite friends to Game Center using Messages." : target == null ? "Find friends in Google Play Games." : "Play Games profile", 17, Look.Muted);
            Pad(detail, 24, 8);
            content.Add(detail);
            var page = Column(bar, Line(Look.Rule), content);
            page.style.flexGrow = 1;
            return page;
        }
    }
    internal sealed class FindPlayersArt : VisualElement {
        internal FindPlayersArt() {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += context => {
                var p = context.painter2D;
                p.fillColor = new Color(.74f, .75f, .76f);
                p.BeginPath();
                p.MoveTo(new Vector2(42, 80)); p.LineTo(new Vector2(42, 14));
                p.LineTo(new Vector2(52, 4)); p.LineTo(new Vector2(84, 4));
                p.LineTo(new Vector2(84, 18)); p.LineTo(new Vector2(66, 18));
                p.LineTo(new Vector2(56, 34)); p.LineTo(new Vector2(56, 80));
                p.ClosePath(); p.Fill();
                p.strokeColor = new Color(.5f, .53f, .55f);
                p.lineWidth = 2;
                foreach (var x in new[] { 80f, 94f }) {
                    p.BeginPath(); p.Arc(new Vector2(x, 34), 8, 0, 360); p.Stroke();
                    p.BeginPath(); p.Arc(new Vector2(x, 34), 3, 0, 360); p.Stroke();
                }
                p.BeginPath(); p.MoveTo(new Vector2(58, 48)); p.LineTo(new Vector2(80, 48));
                p.LineTo(new Vector2(80, 80)); p.LineTo(new Vector2(58, 80)); p.ClosePath(); p.Stroke();
                p.strokeColor = new Color(.9f, .9f, .9f);
                p.BeginPath(); p.MoveTo(new Vector2(0, 80)); p.LineTo(new Vector2(140, 80)); p.Stroke();
            };
        }
    }

}