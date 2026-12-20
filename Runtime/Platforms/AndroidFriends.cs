using System;
using System.Threading.Tasks;
using RiseOn.Auth;
using UnityEngine;

namespace RiseOn.Friend {
    internal sealed class AndroidFriends : IFriendsPlatform {
        private readonly AndroidJavaObject bridge;
        private bool disposed;
        public AuthPlatform Platform => AuthPlatform.Android;
        internal AndroidFriends() {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            bridge = new AndroidJavaObject("com.riseon.friend.FriendsBridge", activity);
        }
        private Task<NativeReply> Call(string method, params object[] args) {
            var completed = new TaskCompletionSource<NativeReply>();
            var values = new object[args.Length + 1]; Array.Copy(args, values, args.Length); values[args.Length] = new Callback(completed);
            bridge.Call(method, values); return completed.Task;
        }
        public async Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false) {
            var reply = await Call("check", resume); var error = reply.Error("CheckAccess", Platform);
            return error == null ? new((FriendsAccess)reply.access) : new(error);
        }
        public async Task<FriendsResult<FriendsAccess>> RequestAccess() {
            var reply = await Call("request"); var error = reply.Error("RequestFriendsAccess", Platform);
            return error == null ? new((FriendsAccess)reply.access) : new(error);
        }
        public async Task<FriendsResult<NativePage>> Load(int count, bool first, bool force) {
            var reply = await Call("load", count, first, force); var error = reply.Error("LoadFriends", Platform);
            if (error != null) return new(error);
            var records = new FriendRecord[reply.players?.Length ?? 0];
            for (var i = 0; i < records.Length; i++) {
                var player = reply.players[i]; var url = player.photo;
                records[i] = new FriendRecord { id = player.id, name = player.name, photo = () => FriendsPhoto.Download(url) };
            }
            return new(new NativePage { players = records, more = reply.more, fresh = reply.fresh });
        }
        public async Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) {
            var reply = await Call("show", target?.Id); var error = reply.Error("ShowAddFriend", Platform);
            return error == null ? new((FriendPresentation)reply.presentation) : new(error);
        }
        public void Invalidate() { if (!disposed) bridge.Call("invalidate"); }
        public void Dispose() { if (disposed) return; disposed = true; bridge.Call("dispose"); bridge.Dispose(); }
        private sealed class Callback : AndroidJavaProxy {
            private readonly TaskCompletionSource<NativeReply> completed;
            internal Callback(TaskCompletionSource<NativeReply> completed) : base("com.riseon.friend.FriendsBridge$Callback") { this.completed = completed; }
            [UnityEngine.Scripting.Preserve] public void complete(string json) {
                FriendsThread.Post(() => { try { completed.TrySetResult(NativeReply.Parse(json)); } catch (Exception error) { completed.TrySetException(error); } });
            }
        }
    }
}