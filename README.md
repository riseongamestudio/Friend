# RiseOn Friend

## Contents
This package provides the Friend runtime, editor settings, native adapters, and tests.

## Requirements
Unity 6000.7.0f1 or newer in the RiseOn 6.7 line. Install Odin Inspector 4.1 and define `ODIN_INSPECTOR_4_1`.

## Installation
Add `com.riseon.friend` from the RiseOn registry. For local development use `https://github.com/riseongamestudio/Friend.git` or `file:<checkout folder>/Friend`. The package folder is the repository root.

<!-- riseon:self-install -->
```json
"com.riseon.friend": "4.0.7"
```
<!-- /riseon:self-install -->

The package uses RiseOn Auth, Bootstrap, Debug, and Core.

## Overview
The package exposes a platform-neutral friends session and native adapters for Google Play Games and Apple Game Center. The game owns presentation and storage of friend rows.

## Quick start
Include `AuthSdk.Boot` and `FriendSdk.Boot` in the boot plan. A call made before Boot finishes waits for it; if Boot fails or the platform is unsupported it returns that code.

```csharp
var page = await FriendSdk.LoadFriendsAsync(20, token: token);
if (page.IsSuccess) Show(page.Value);
else if (page.Code is FriendCode.ConsentRequired) await FriendSdk.RequestFriendsAccessAsync(token);
else Debug.Log($"{page.Code}: {page.Error.Message}");
```

Every call returns a `RiseOn.Core.Result<T, FriendCode>`: reading `Value` of a failed result throws. Canceling the token throws `OperationCanceledException`; a player closing a platform screen is a result code.

`FriendSdk.State` can be read at any time and `FriendSdk.IsReady` is true after Boot. `FriendSdk.StateChanged` raises later changes on the main thread; read `State` after subscribing. Clear cached rows and photos when `InvalidationVersion` changes.

## Errors

| Code | Meaning | What to do |
|---|---|---|
| Success | The call worked | Read `Value` |
| NotStarted | Friend Boot did not start | Add Friend to the boot plan and check `BootstrapSdk.Report` |
| NotSignedIn | No signed-in player | Call `AuthSdk.ConnectAsync` |
| ConsentRequired | Friends access is not granted | Call `RequestFriendsAccessAsync` from a button |
| Denied / Restricted | The player or account refuses friends access | Hide the friend list |
| Unsupported | The platform cannot do this | Hide the feature |
| InvalidArgument / InvalidPlayer | An argument is wrong | Fix the call; see `Error.Message` |
| StaleSession / StaleCursor | The account or list changed | Load the first page again |
| Busy | The same kind of request is running | Wait for it |
| Canceled | The player or platform canceled | Offer the action again |
| Configuration | Setup is missing or wrong | Fix Project Settings > RiseOn > Friend |
| Unavailable / PhotoFailed | The platform could not answer | Retry later or show a placeholder |

## Components
- `RiseOn.Friend` runtime API and friend state.
- Android and iOS platform adapters.
- Editor settings and validation for iOS usage descriptions.
- Debug and simulation assemblies for development builds.

## Change log
See `CHANGELOG.md` for the current release history.

## License
See `LICENSE.md`.

## Headless authoring

Core 8.0.21 exposes typed local access-reason actions:

- `friend.settings.create` with `{"reason":"Game-specific friends access reason"}` creates official settings when absent. Existing settings are retained.
- `friend.settings.preview` with the same input reviews the access-reason asset and metadata changes.
- `friend.settings.apply` writes that explicit reason through the official editor writer, saves it durably, and returns `noOp` when current.
- `friend.settings.validate` accepts `{}` and validates the currently applied local access reason.

Reason text is required, nonempty and preserved exactly. Unknown/duplicate fields and coerced scalar types are rejected. An unmodified preview, current revision and Core mutation transaction outside Play mode are required for writes. Ambiguous settings, package-owned assets, occupied paths and orphan metadata fail closed. Readback verifies every written file; authoring needs no script compilation. These actions never sign in, load friends, prompt consent, contact accounts/devices, modify simulation or replace an exported Info.plist.
