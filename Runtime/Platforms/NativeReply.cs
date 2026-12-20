using System;
using System.Threading.Tasks;
using RiseOn.Auth;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseOn.Friend {
    [Serializable] internal sealed class NativeReply {
        public string code, domain, nativeCode, message, photo;
        public int access, presentation;
        public bool more, fresh;
        public NativePlayer[] players;
        internal FriendsError Error(string operation, AuthPlatform platform) {
            if (string.IsNullOrEmpty(code) || code is "Success") return null;
            return new(Enum.TryParse<FriendsCode>(code, out var value) ? value : FriendsCode.Unavailable, operation, platform, message, domain, nativeCode);
        }
        internal static NativeReply Parse(string json) { return JsonUtility.FromJson<NativeReply>(json) ?? throw new InvalidOperationException("The native friends bridge returned no result."); }
    }
    [Serializable] internal sealed class NativePlayer { public string id, name, photo; }
    internal static class FriendsPhoto {
        internal static async Task<RiseOn.Auth.AuthResult<AuthPhoto>> Download(string url) {
            if (string.IsNullOrEmpty(url)) return RiseOn.Auth.AuthResult<AuthPhoto>.Success(null);
            using var request = UnityWebRequestTexture.GetTexture(url);
            var operation = request.SendWebRequest(); var completed = new TaskCompletionSource<bool>();
            operation.completed += _ => completed.TrySetResult(true); if (operation.isDone) completed.TrySetResult(true); await completed.Task;
            if (request.result is not UnityWebRequest.Result.Success) return RiseOn.Auth.AuthResult<AuthPhoto>.Failure(new(AuthCode.PhotoFailed, "LoadPhoto", AuthPlatform.Android, request.error, "UnityWebRequest", request.responseCode.ToString()));
            var texture = DownloadHandlerTexture.GetContent(request);
            try { return RiseOn.Auth.AuthResult<AuthPhoto>.Success(texture == null ? null : new AuthPhoto(texture.EncodeToPNG())); }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }
    }
}