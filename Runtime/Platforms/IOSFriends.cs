#if UNITY_IOS
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AOT;
using RiseOn.Auth;

namespace RiseOn.Friend {
    internal sealed class IOSFriends : IFriendsPlatform {
        private delegate void Completed(long id, string json);
        private static readonly Completed callback = Complete;
        private static readonly Dictionary<long, (IOSFriends owner, TaskCompletionSource<NativeReply> completion)> pending = new();
        private static long serial;
        private bool disposed;
        [DllImport("__Internal")] private static extern void RiseOnFriends_Call(long id, string operation, string target, Completed completed);
        public AuthPlatform Platform => AuthPlatform.IOS;
        private Task<NativeReply> Call(string operation, string target = null) {
            if (disposed) return Task.FromResult(new NativeReply { code = "StaleSession" });
            var id = ++serial; var completion = new TaskCompletionSource<NativeReply>(); pending.Add(id, (this, completion));
            try { RiseOnFriends_Call(id, operation, target, callback); }
            catch (Exception error) { pending.Remove(id); completion.SetException(error); }
            return completion.Task;
        }
        [MonoPInvokeCallback(typeof(Completed))] private static void Complete(long id, string json) {
            FriendsThread.Post(() => { if (!pending.Remove(id, out var item)) return; var completion = item.completion; try { completion.TrySetResult(NativeReply.Parse(json)); } catch (Exception error) { completion.TrySetException(error); } });
        }
        public async Task<FriendsResult<FriendsAccess>> CheckAccess(bool resume = false) {
            var reply = await Call("check"); var error = reply.Error("CheckAccess", Platform); return error == null ? new((FriendsAccess)reply.access) : new(error);
        }
        public async Task<FriendsResult<FriendsAccess>> RequestAccess() {
            var reply = await Call("request"); var error = reply.Error("RequestFriendsAccess", Platform); return error == null ? new((FriendsAccess)reply.access) : new(error);
        }
        public async Task<FriendsResult<NativePage>> Load(int count, bool first, bool force) {
            var reply = await Call("load"); var error = reply.Error("LoadFriends", Platform); if (error != null) return new(error);
            var rows = new FriendRecord[reply.players?.Length ?? 0];
            for (var i = 0; i < rows.Length; i++) {
                var row = reply.players[i]; var id = row.id;
                rows[i] = new FriendRecord { id = id, name = row.name, photo = () => Photo(this, id) };
            }
            return new(new NativePage { players = rows, fresh = true });

            static async Task<RiseOn.Auth.AuthResult<AuthPhoto>> Photo(IOSFriends context, string id) {
                var generation = AuthSdk.State.Generation;
                var reply = await context.Call("photo", id); var error = reply.Error("LoadPhoto", AuthPlatform.IOS);
                if (error != null) FriendSdk.PhotoError(generation, error);
                return error == null ? RiseOn.Auth.AuthResult<AuthPhoto>.Success(string.IsNullOrEmpty(reply.photo) ? null : new AuthPhoto(Convert.FromBase64String(reply.photo)))
                    : RiseOn.Auth.AuthResult<AuthPhoto>.Failure(new(AuthCode.PhotoFailed, "LoadPhoto", AuthPlatform.IOS, error.Message, error.VendorDomain, error.VendorCode));
            }
        }

        public async Task<FriendsResult<FriendPresentation>> Show(AuthPlayer target) {
            var reply = await Call("show"); var error = reply.Error("ShowAddFriend", Platform); return error == null ? new((FriendPresentation)reply.presentation) : new(error);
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