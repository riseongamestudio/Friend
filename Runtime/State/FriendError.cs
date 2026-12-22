using RiseOn.Auth;

namespace RiseOn.Friend {
    public sealed class FriendError {
        public FriendCode Code { get; }
        public string Operation { get; }
        public AuthPlatform Platform { get; }
        public string Message { get; }
        public string VendorDomain { get; }
        public string VendorCode { get; }
        internal FriendError(FriendCode code, string operation, AuthPlatform platform, string message = null, string vendorDomain = null, string vendorCode = null) {
            Code = code; Operation = operation; Platform = platform; Message = message; VendorDomain = vendorDomain; VendorCode = vendorCode;
        }
        public override string ToString() { return $"{Operation}: {Code} ({Platform}; {VendorDomain}/{VendorCode})"; }
    }
    public sealed class FriendResult<T> {
        public bool Succeeded => Error == null;
        public T Value { get; }
        public FriendError Error { get; }
        internal FriendResult(T value) { Value = value; }
        internal FriendResult(FriendError error) { Error = error ?? throw new System.ArgumentNullException(nameof(error)); }
    }
}