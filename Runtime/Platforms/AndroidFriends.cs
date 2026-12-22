using System;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEngine;

namespace RiseOn.Friend {
    internal sealed class AndroidFriends : IFriendPlatform {
        private readonly AndroidJavaObject bridge;
        private bool disposed;
        public AuthPlatform Platform => AuthPlatform.Android;
        internal AndroidFriends() {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            bridge = new AndroidJavaObject("com.riseon.friend.FriendBridge", activity);
        }
        private UniTask<NativeReply> Call(string method, params object[] args) {
            var completed = new UniTaskCompletionSource<NativeReply>();
            var values = new object[args.Length + 1]; Array.Copy(args, values, args.Length); values[args.Length] = new Callback(completed);
            bridge.Call(method, values); return completed.Task;
        }
        public async UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) {
            return (await Call("check", resume)).To("CheckAccess", reply => (FriendAccess)reply.access);
        }
        public async UniTask<Result<FriendAccess, FriendCode>> RequestAccess() {
            return (await Call("request")).To("RequestFriendsAccess", reply => (FriendAccess)reply.access);
        }
        public async UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) {
            return (await Call("load", count, first, force)).To("LoadFriends", Page);

            static NativePage Page(NativeReply reply) {
                var records = new FriendRecord[reply.players?.Length ?? 0];
                for (var i = 0; i < records.Length; i++) {
                    var player = reply.players[i]; var url = player.photo;
                    records[i] = new FriendRecord { id = player.id, name = player.name, photo = () => FriendPhoto.Download(url) };
                }
                return new NativePage { players = records, more = reply.more, fresh = reply.fresh };
            }
        }
        public async UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) {
            return (await Call("show", target?.Id)).To("ShowAddFriend", reply => (FriendPresentation)reply.presentation);
        }
        public void Invalidate() { if (!disposed) bridge.Call("invalidate"); }
        public void Dispose() { if (disposed) return; disposed = true; bridge.Call("dispose"); bridge.Dispose(); }
        private sealed class Callback : AndroidJavaProxy {
            private readonly UniTaskCompletionSource<NativeReply> completed;
            internal Callback(UniTaskCompletionSource<NativeReply> completed) : base("com.riseon.friend.FriendBridge$Callback") { this.completed = completed; }
            [UnityEngine.Scripting.Preserve] public void complete(string json) {
                FriendThread.Post(() => { try { completed.TrySetResult(NativeReply.Parse(json)); } catch (Exception error) { completed.TrySetException(error); } });
            }
        }
    }
}