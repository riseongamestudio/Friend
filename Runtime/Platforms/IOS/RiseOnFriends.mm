#import <Foundation/Foundation.h>
#import <GameKit/GameKit.h>
#import <UIKit/UIKit.h>
#import "UnityAppController.h"

typedef void (*RiseOnFriendsCompleted)(int64_t, const char *);
static void Reply(int64_t request, RiseOnFriendsCompleted callback, NSDictionary *value) {
    NSData *data = [NSJSONSerialization dataWithJSONObject:value options:0 error:nil];
    callback(request, [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding].UTF8String);
}
static void Failure(int64_t request, RiseOnFriendsCompleted callback, NSString *code, NSError *error) {
    NSMutableDictionary *value = [@{@"code":code} mutableCopy];
    if (error) { value[@"domain"] = error.domain; value[@"nativeCode"] = [@(error.code) stringValue]; value[@"message"] = error.localizedDescription; }
    Reply(request, callback, value);
}
static NSString *ErrorCode(NSError *error) {
    if (![error.domain isEqualToString:GKErrorDomain]) return @"Unavailable";
    switch (error.code) {
        case GKErrorCancelled: return @"Canceled";
        case GKErrorNotAuthenticated: return @"NotSignedIn";
        case GKErrorFriendListRestricted: case GKErrorParentalControlsBlocked: case GKErrorUnderage: return @"Restricted";
        case GKErrorFriendListDenied: case GKErrorNotAuthorized: case GKErrorUserDenied: return @"Denied";
        case GKErrorNotSupported: case GKErrorAPINotAvailable: case GKErrorFriendRequestNotAvailable: return @"Unsupported";
        case GKErrorFriendListDescriptionMissing: case GKErrorGameUnrecognized: return @"Configuration";
        case GKErrorInvalidPlayer: return @"InvalidPlayer";
        case GKErrorInvalidParameter: return @"InvalidArgument";
        default: return @"Unavailable";
    }
}
static int Access(GKFriendsAuthorizationStatus status) API_AVAILABLE(ios(14.5)) {
    switch (status) {
        case GKFriendsAuthorizationStatusNotDetermined: return 1;
        case GKFriendsAuthorizationStatusAuthorized: return 2;
        case GKFriendsAuthorizationStatusDenied: return 3;
        case GKFriendsAuthorizationStatusRestricted: return 4;
    }
    return 0;
}
// iOS presents only from the screen on top, so walk up past any popup that is already open.
static UIViewController *TopController(void) {
    UIViewController *top = UnityGetGLViewController();
    while (top.presentedViewController != nil && !top.presentedViewController.isBeingDismissed) top = top.presentedViewController;
    return top;
}

extern "C" void RiseOnFriends_Call(int64_t request, const char *operation, const char *target, RiseOnFriendsCompleted callback) {
    NSString *op = [NSString stringWithUTF8String:operation]; NSString *playerId = target ? [NSString stringWithUTF8String:target] : nil;
    dispatch_async(dispatch_get_main_queue(), ^{
        GKLocalPlayer *local = GKLocalPlayer.localPlayer;
        if (!local.isAuthenticated) { Failure(request, callback, @"NotSignedIn", nil); return; }
        if ([op isEqualToString:@"show"]) {
            if (@available(iOS 15.0, *)) {
                UIViewController *controller = TopController();
                if (!controller || controller.presentedViewController || local.isPresentingFriendRequestViewController) { Failure(request, callback, @"Busy", nil); return; }
                NSError *error = nil; BOOL presented = [local presentFriendRequestCreatorFromViewController:controller error:&error];
                if (error) Failure(request, callback, ErrorCode(error), error);
                else if (presented) Reply(request, callback, @{@"presentation":@0});
                else Failure(request, callback, @"Unavailable", nil);
            } else Failure(request, callback, @"Unsupported", nil);
            return;
        }
        if (@available(iOS 14.5, *)) {
            [local loadFriendsAuthorizationStatus:^(GKFriendsAuthorizationStatus status, NSError *error) {
                if (error) { Failure(request, callback, ErrorCode(error), error); return; }
                if ([op isEqualToString:@"check"]) { Reply(request, callback, @{@"access":@(Access(status))}); return; }
                if (status == GKFriendsAuthorizationStatusDenied || status == GKFriendsAuthorizationStatusRestricted) { Failure(request, callback, status == GKFriendsAuthorizationStatusDenied ? @"Denied" : @"Restricted", nil); return; }
                if (status != GKFriendsAuthorizationStatusAuthorized && ![op isEqualToString:@"request"]) { Failure(request, callback, @"ConsentRequired", nil); return; }
                if ([op isEqualToString:@"photo"]) {
                    [local loadFriendsWithIdentifiers:@[playerId] completionHandler:^(NSArray<GKPlayer *> *players, NSError *loadError) {
                        if (loadError) { Failure(request, callback, ErrorCode(loadError), loadError); return; }
                        GKPlayer *player = players.firstObject;
                        if (!player || ![player.gamePlayerID isEqualToString:playerId]) { Failure(request, callback, @"InvalidPlayer", nil); return; }
                        [player loadPhotoForSize:GKPhotoSizeNormal withCompletionHandler:^(UIImage *photo, NSError *photoError) {
                            if (photoError) Failure(request, callback, @"PhotoFailed", photoError);
                            else Reply(request, callback, photo ? @{@"photo":[UIImagePNGRepresentation(photo) base64EncodedStringWithOptions:0]} : @{});
                        }];
                    }];
                    return;
                }
                [local loadFriends:^(NSArray<GKPlayer *> *friends, NSError *loadError) {
                    if (loadError) { Failure(request, callback, ErrorCode(loadError), loadError); return; }
                    if ([op isEqualToString:@"request"]) { Reply(request, callback, @{@"access":@2}); return; }
                    NSMutableArray *rows = [NSMutableArray array];
                    for (GKPlayer *player in friends) {
                        if (player.gamePlayerID.length == 0) continue;
                        NSMutableDictionary *row = [@{@"id":player.gamePlayerID} mutableCopy];
                        if (player.displayName) row[@"name"] = player.displayName; [rows addObject:row];
                    }
                    Reply(request, callback, @{@"players":rows, @"fresh":@YES});
                }];
            }];
        } else Failure(request, callback, @"Unsupported", nil);
    });
}
