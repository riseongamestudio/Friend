#if UNITY_IOS
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;

namespace RiseOn.Friend {
    internal sealed class IOSFriends : IFriendPlatform {
        private delegate void Completed(long id, string json);
        private static readonly Completed callback = Complete;
        private static readonly Dictionary<long, (IOSFriends owner, UniTaskCompletionSource<NativeReply> completion)> pending = new();
        private static long serial;
        private bool disposed;
        [DllImport("__Internal")] private static extern void RiseOnFriends_Call(long id, string operation, string target, Completed completed);
        public AuthPlatform Platform => AuthPlatform.IOS;
        private UniTask<NativeReply> Call(string operation, string target = null) {
            if (disposed) return UniTask.FromResult(new NativeReply { code = "StaleSession" });
            var id = ++serial; var completion = new UniTaskCompletionSource<NativeReply>(); pending.Add(id, (this, completion));
            try { RiseOnFriends_Call(id, operation, target, callback); }
            catch (Exception error) { pending.Remove(id); completion.TrySetException(error); }
            return completion.Task;
        }
        [MonoPInvokeCallback(typeof(Completed))] private static void Complete(long id, string json) {
            FriendThread.Post(() => { if (!pending.Remove(id, out var item)) return; var completion = item.completion; try { completion.TrySetResult(NativeReply.Parse(json)); } catch (Exception error) { completion.TrySetException(error); } });
        }
        public async UniTask<Result<FriendAccess, FriendCode>> CheckAccess(bool resume = false) {
            return (await Call("check")).To("CheckAccess", reply => (FriendAccess)reply.access);
        }
        public async UniTask<Result<FriendAccess, FriendCode>> RequestAccess() {
            return (await Call("request")).To("RequestFriendsAccess", reply => (FriendAccess)reply.access);
        }
        public async UniTask<Result<NativePage, FriendCode>> Load(int count, bool first, bool force) {
            return (await Call("load")).To("LoadFriends", Page);

            NativePage Page(NativeReply reply) {
                var rows = new FriendRecord[reply.players?.Length ?? 0];
                for (var i = 0; i < rows.Length; i++) {
                    var row = reply.players[i]; var id = row.id;
                    rows[i] = new FriendRecord { id = id, name = row.name, photo = () => Photo(this, id) };
                }
                return new NativePage { players = rows, fresh = true };
            }

            static async UniTask<Result<AuthPhoto, AuthCode>> Photo(IOSFriends context, string id) {
                var generation = AuthSdk.State.Generation;
                var reply = (await context.Call("photo", id)).To("LoadPhoto", value => value.photo);
                if (!reply.IsSuccess) {
                    FriendSdk.PhotoError(generation, reply.Code, reply.Error);
                    return Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, new("LoadPhoto", reply.Error.Message, reply.Error.VendorDomain, reply.Error.VendorCode));
                }
                return Result<AuthPhoto, AuthCode>.Success(string.IsNullOrEmpty(reply.Value) ? null : new AuthPhoto(Convert.FromBase64String(reply.Value)), AuthCode.Success);
            }
        }

        public async UniTask<Result<FriendPresentation, FriendCode>> Show(AuthPlayer target) {
            return (await Call("show")).To("ShowAddFriend", reply => (FriendPresentation)reply.presentation);
        }
        public void Invalidate() { }
        public void Dispose() {
            disposed = true;
            foreach (var id in new List<long>(pending.Keys)) {
                var item = pending[id]; if (item.owner != this) continue;
                pending.Remove(id); item.completion.TrySetResult(new NativeReply { code = "StaleSession" });
            }
        }
    }
}
#endif