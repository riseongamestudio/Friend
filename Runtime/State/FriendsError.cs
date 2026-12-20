using RiseOn.Auth;

namespace RiseOn.Friend {
    public sealed class FriendsError {
        public FriendsCode Code { get; }
        public string Operation { get; }
        public AuthPlatform Platform { get; }
        public string Message { get; }
        public string VendorDomain { get; }
        public string VendorCode { get; }
        internal FriendsError(FriendsCode code, string operation, AuthPlatform platform, string message = null, string vendorDomain = null, string vendorCode = null) {
            Code = code; Operation = operation; Platform = platform; Message = message; VendorDomain = vendorDomain; VendorCode = vendorCode;
        }
        public override string ToString() { return $"{Operation}: {Code} ({Platform}; {VendorDomain}/{VendorCode})"; }
    }
    public sealed class FriendsResult<T> {
        public bool Succeeded => Error == null;
        public T Value { get; }
        public FriendsError Error { get; }
        internal FriendsResult(T value) { Value = value; }
        internal FriendsResult(FriendsError error) { Error = error ?? throw new System.ArgumentNullException(nameof(error)); }
    }
}