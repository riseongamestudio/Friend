using RiseOn.Auth;
using RiseOn.Platform.Platforms.Editor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.Friend.Editor {
    internal sealed class FriendScreenStandIn : PlatformStandIn {
        private readonly AuthPlayer target;
        internal FriendScreenStandIn(AuthPlayer target) { this.target = target; }
        protected override Place Position => Look.IsIOS ? Place.Sheet : Place.Full;
        internal void Dismiss() { Close(); }
        protected override void Back() { Close(); }

        protected override VisualElement Draw() {
            var title = Text(Look.IsIOS ? "Add Friends" : target == null ? "Add friends" : "Player profile", 20, Look.Ink, true);
            title.style.flexGrow = 1;
            title.style.flexShrink = 1;
            var close = Button(Look.IsIOS ? "Done" : "Close", 17, Look.Accent, Color.clear, 44, 0, Close);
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
}