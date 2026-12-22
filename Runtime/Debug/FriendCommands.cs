#if UNITY_EDITOR || DEBUG_TOOLS
using System;
using System.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;
using RiseOn.Debug;
using UnityEngine.UIElements;

namespace RiseOn.Friend {
    internal static partial class FriendCommands {
        [DebugElement("Manage platform friends")]
        private static VisualElement Friends() {
            var root = new VisualElement(); var state = new Label(); state.style.whiteSpace = WhiteSpace.Normal; root.Add(state);
            var count = new IntegerField("Page count"); root.Add(count);
            var useTarget = new Toggle("Use first loaded player"); root.Add(useTarget);
            var output = new Label(); output.style.whiteSpace = WhiteSpace.Normal; root.Add(output);
            FriendCursor next = null; AuthPlayer target = null; Action<FriendState> observer = null; long invalidation = -1;
            root.RegisterCallback<AttachToPanelEvent>(_ => { observer = value => {
                state.text = $"{value.Access} · generation={value.Generation} · version={value.Version}\nInvalidated={value.InvalidationVersion} · code={value.Code} · error={value.Error}";
                if (invalidation != value.InvalidationVersion) { invalidation = value.InvalidationVersion; next = null; target = null; }
            }; FriendSdk.StateChanged += observer; observer(FriendSdk.State); });
            root.RegisterCallback<DetachFromPanelEvent>(_ => { FriendSdk.StateChanged -= observer; observer = null; next = null; target = null; });
            Add(root, "Load", async () => Page(await FriendSdk.LoadFriendsAsync(count.value), output, ref next, ref target));
            Add(root, "Next", async () => { if (next == null) { output.text = "No next page"; return; } Page(await FriendSdk.LoadFriendsAsync(count.value, next), output, ref next, ref target); });
            Add(root, "Refresh", async () => Page(await FriendSdk.LoadFriendsAsync(count.value, forceReload: true), output, ref next, ref target));
            Add(root, "Request access", async () => { var result = await FriendSdk.RequestFriendsAccessAsync(); output.text = result.IsSuccess ? result.Value.Access.ToString() : result.ToString(); });
            Add(root, "Show add friend", async () => { var result = await FriendSdk.ShowAddFriendAsync(useTarget.value ? target : null); output.text = result.IsSuccess ? result.Value.ToString() : result.ToString(); });
            return root;

            static void Page(Result<FriendPage, FriendCode> result, Label output, ref FriendCursor next, ref AuthPlayer target) {
                if (!result.IsSuccess) { output.text = result.ToString(); return; }
                next = result.Value.Next; target = result.Value.Players.Count > 0 ? result.Value.Players[0].Identity : null;
                output.text = $"{result.Value.Players.Count} players; next={next != null}";
            }
            static void Add(VisualElement root, string label, Func<Task> action) { root.Add(new Button(async () => { try { await action(); } catch (Exception error) { UnityEngine.Debug.LogException(error); } }) { text = label }); }
        }
    }
}
#endif