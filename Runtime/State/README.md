# State and data

The game uses FriendsState.Access separately from Auth's SignedIn. The game keeps track of InvalidationVersion, deletes any user/image/derivative data each time it is changed, and disposes of the view's subscription. Pack replay snapshot on main thread; Observer reentrants are assigned in version order. The game does not keep the cursor after reloading, requesting consent, Android resume or changing accounts.

Maintainer keeps native operation after caller cancels waiter. Gate Busy only releases when native is complete; callbacks belonging to the old session do not publish new state/data. The game keeps `FriendPlayer` according to the query and discards the copy when invalidated. Friend deletes the loader when the lease ends; `FriendPlayer.LoadPhotoAsync` checks lease on main thread before request and after await final Auth, does not await after final check. One validity condition for all sources of invalidation, generation, and 30-day period; Existing native/canceled errors are not replaced by lease errors.

Maintainer uses Auth 4.0.0 for session validation, native photo loaders and cancellation; Friend defines FriendsResult; Friend owns the public completion of your photo. The game takes `FriendPlayer.Identity` when another API needs to target AuthPlayer; identity does not have your image loader and refuses to download images directly. The upgrader changes the style of the page element, keeps the `player.LoadPhotoAsync` call, and adds `.Identity` where the target is passed.


| Point · writer → reader | Error | Behavior for user |
|---|---|---|
| F01 · vendor/build → adapter | SDK/linkage/OS | Boot reports configuration or operation returns Configuration/Unsupported; no fake fallback |
| F02 · Auth/native → operation | Late account change/callback | Game received invalidation; old results StaleSession, do not republish data |
| F03 · consent → cache/game | Deny/restrict/revoke | Pack deletes its resources, the game deletes all copies; Only explicit Request opens prompt |
| F04 · native page → DTO/cursor | Busy/count/cursor/overflow | Game receives its own error; bridge copy then release, pack keeps overflow according to query |
| F05 · dev reason/plist → build | Missing/incorrect/unable to record | Configurator sees issue+node; build blocking, draft also to fix |
| F06 · cache/refresh → game | Overdue/refresh error/you revoked | Game clears cache when invalidated; forced refresh stale failed |
| F07 · native UI → caller | Busy/cancel/Messages error | Caller receives original outcome/error; Presented/Closed is not a friend confirmation |
| F08 · lifecycle/bypass → dev | Listener leak/bypass | Pack teardown; view subscription dispose; ROFR001 warns in semantic range |
