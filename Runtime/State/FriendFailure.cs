using System;
using RiseOn.Core;

namespace RiseOn.Friend {
    internal static class FriendFailure {
        internal static Result<T, FriendCode> Of<T>(FriendCode code, string operation, string message = null, string vendorDomain = null, string vendorCode = null, Exception exception = null) =>
            Result<T, FriendCode>.Failure(code, Error(code, operation, message, vendorDomain, vendorCode, exception));

        internal static ResultError Error(FriendCode code, string operation, string message = null, string vendorDomain = null, string vendorCode = null, Exception exception = null) {
            return new(operation, string.IsNullOrWhiteSpace(message) ? Describe(code) : message,
                string.IsNullOrEmpty(vendorDomain) ? null : vendorDomain, string.IsNullOrEmpty(vendorCode) ? null : vendorCode, exception);

            static string Describe(FriendCode code) => code switch {
                FriendCode.NotStarted => "Friend has not started. Check the Friend step in the boot profile and BootstrapSdk.Report.",
                FriendCode.NotSignedIn => "No player is signed in. Call AuthSdk.ConnectAsync first.",
                FriendCode.ConsentRequired => "The player has not granted friends access. Call FriendSdk.RequestFriendsAccessAsync.",
                FriendCode.Denied => "The player denied friends access.",
                FriendCode.Restricted => "Friends access is restricted for this account.",
                FriendCode.Unsupported => "This platform or OS version does not support platform friends.",
                FriendCode.InvalidArgument => "Ask for at least one friend, and do not combine forceReload with a cursor.",
                FriendCode.InvalidPlayer => "The target player belongs to another platform.",
                FriendCode.StaleSession => "The signed-in player or the friends data changed during the call. Load again.",
                FriendCode.StaleCursor => "This cursor belongs to an older query. Load the first page again.",
                FriendCode.Busy => "Another friends request is running. Wait for it to finish.",
                FriendCode.Canceled => "The player closed the platform screen.",
                FriendCode.Configuration => "Friend is not configured for this platform. Check Project Settings > RiseOn > Friend.",
                FriendCode.PhotoFailed => "The friend's photo could not be loaded.",
                _ => "The platform could not complete the request. Retry later."
            };
        }
    }
}