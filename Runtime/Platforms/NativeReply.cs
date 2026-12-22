using System;
using Cysharp.Threading.Tasks;
using RiseOn.Auth;
using RiseOn.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace RiseOn.Friend {
    [Serializable] internal sealed class NativeReply {
        public string code, domain, nativeCode, message, photo;
        public int access, presentation;
        public bool more, fresh;
        public NativePlayer[] players;
        internal Result<T, FriendCode> To<T>(string operation, Func<NativeReply, T> value) {
            if (string.IsNullOrEmpty(code) || code is "Success") return Result<T, FriendCode>.Success(value(this), FriendCode.Success);
            return FriendFailure.Of<T>(Enum.TryParse<FriendCode>(code, out var parsed) ? parsed : FriendCode.Unavailable, operation, message, domain, nativeCode);
        }
        internal static NativeReply Parse(string json) { return JsonUtility.FromJson<NativeReply>(json) ?? throw new InvalidOperationException("The native friends bridge returned no result."); }
    }
    [Serializable] internal sealed class NativePlayer { public string id, name, photo; }
    internal static class FriendPhoto {
        internal static async UniTask<Result<AuthPhoto, AuthCode>> Download(string url) {
            if (string.IsNullOrEmpty(url)) return Result<AuthPhoto, AuthCode>.Success(null, AuthCode.Success);
            using var request = UnityWebRequestTexture.GetTexture(url);
            var operation = request.SendWebRequest(); var completed = new UniTaskCompletionSource<bool>();
            operation.completed += _ => completed.TrySetResult(true); if (operation.isDone) completed.TrySetResult(true); await completed.Task;
            if (request.result is not UnityWebRequest.Result.Success) return Result<AuthPhoto, AuthCode>.Failure(AuthCode.PhotoFailed, new("LoadPhoto", string.IsNullOrWhiteSpace(request.error) ? "The friend photo download failed." : request.error, "UnityWebRequest", request.responseCode.ToString()));
            var texture = DownloadHandlerTexture.GetContent(request);
            try { return Result<AuthPhoto, AuthCode>.Success(texture == null ? null : new AuthPhoto(texture.EncodeToPNG()), AuthCode.Success); }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }
    }
}