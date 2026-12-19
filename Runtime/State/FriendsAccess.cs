namespace RiseOn.Friend {
    public enum FriendsAccess { Unknown, ConsentRequired, Granted, Denied, Restricted, Unsupported }
    public enum FriendsCode { Success, NotStarted, NotSignedIn, ConsentRequired, Denied, Restricted, Unsupported, InvalidArgument, InvalidPlayer, StaleSession, StaleCursor, Busy, Canceled, Configuration, Unavailable, PhotoFailed }
    public enum FriendPresentation { Presented, Closed }
    public enum FriendsInvalidation { None, SessionChanged, AccessChanged, Reloaded, Expired, Shutdown }
}