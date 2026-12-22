namespace RiseOn.Friend {
    public enum FriendAccess { Unknown, ConsentRequired, Granted, Denied, Restricted, Unsupported }
    public enum FriendCode { Success, NotStarted, NotSignedIn, ConsentRequired, Denied, Restricted, Unsupported, InvalidArgument, InvalidPlayer, StaleSession, StaleCursor, Busy, Canceled, Configuration, Unavailable, PhotoFailed }
    public enum FriendPresentation { Presented, Closed }
    public enum FriendInvalidation { None, SessionChanged, AccessChanged, Reloaded, Expired, Shutdown }
}