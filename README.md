# RiseOn Friend

## Contents
This package provides the Friend runtime, editor settings, native adapters, and tests.

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.auth` | Automatic, RiseOn registry | Signed-in player. Brings Google Play Games on Android |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Boot steps and startup order |
| `com.riseon.debug` | Automatic, RiseOn registry | Developer tools |
| `com.riseon.core` | Automatic, RiseOn registry | Settings pages and shared utilities |
| `com.unity.modules.androidjni` | Automatic, built into Unity | Android bridge |
| `com.unity.modules.uielements` | Automatic, built into Unity | UI Toolkit views |
| `com.unity.modules.unitywebrequesttexture` | Automatic, built into Unity | Photo downloads |
| `com.unity.modules.imageconversion` | Automatic, built into Unity | Photo bytes |
| `com.unity.modules.imgui` | Automatic, built into Unity | Editor settings pages |
| `com.riseon.platform` | Automatic, RiseOn registry | Player-facing Editor stand-ins |

The `ODIN_INSPECTOR_4_1` scripting symbol must be defined.

iOS: install Apple's `com.apple.unityplugin.gamekit` package as described in the [Auth README](https://github.com/riseongamestudio/Auth/blob/main/README.md). Windows projects do not need it and must not add it.

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp"] }
  ],
  "dependencies": {
    "com.riseon.friend": "6.1.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Friend.git`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.friend": "file:D:/path/to/Friend"`. Keep the registries above: the dependencies come from them.

## Overview
The package exposes a platform-neutral friends session and native adapters for Google Play Games and Apple Game Center. The game owns presentation and storage of friend rows.

## Quick start
Include `AuthSdk.Boot` and `FriendSdk.Boot` in the boot plan. A call made before Boot finishes waits for it; if Boot fails or the platform is unsupported it returns that code.

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Friend;
using UnityEngine;

public sealed class FriendList  {
    public static async UniTask LoadAsync(CancellationToken token) {
        var page = await FriendSdk.LoadFriendsAsync(20, token: token);
        if (page.IsSuccess) Debug.Log(page.Value);   // draw the friends here
        else if (page.Code is FriendCode.ConsentRequired) await FriendSdk.RequestFriendsAccessAsync(token);
        else Debug.Log($"{page.Code}: {page.Error.Message}");
    }
}
```

Every call returns a `RiseOn.Core.Result<T, FriendCode>`: reading `Value` of a failed result throws. Canceling the token throws `OperationCanceledException`; a player closing a platform screen is a result code.

`FriendSdk.State` can be read at any time and `FriendSdk.IsReady` is true after Boot. `FriendSdk.StateChanged` raises later changes on the main thread; read `State` after subscribing. Clear cached rows and photos when `InvalidationVersion` changes.

## Errors

| Code | Meaning | What to do |
|---|---|---|
| Success | The call worked | Read `Value` |
| NotStarted | Friend Boot did not start | Add Friend to the boot plan and check `BootstrapSdk.Report` |
| NotSignedIn | No signed-in player | Call `AuthSdk.SignInAsync` |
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

Core exposes typed local access-reason actions:

- `friend.settings.create` with `{"reason":"Game-specific friends access reason"}` creates official settings when absent. Existing settings are retained.
- `friend.settings.preview` with the same input reviews the access-reason asset and metadata changes.
- `friend.settings.apply` writes that explicit reason through the official editor writer, saves it durably, and returns `noOp` when current.
- `friend.settings.validate` accepts `{}` and validates the currently applied local access reason.

Reason text is required, nonempty and preserved exactly. Unknown/duplicate fields and coerced scalar types are rejected. An unmodified preview, current revision and Core mutation transaction outside Play mode are required for writes. Ambiguous settings, package-owned assets, occupied paths and orphan metadata fail closed. Readback verifies every written file; authoring needs no script compilation. These actions never sign in, load friends, prompt consent, contact accounts/devices, modify simulation or replace an exported Info.plist.


### Editor simulation

**Project Settings > RiseOn > Friend > Editor simulation** selects the scenario of the next operation. It stays in `UserSettings/RiseOn/FriendSimulation`. `ConsentRequired` asks the player to allow or deny access through the platform permission stand-in. The answer updates the same scenario, so the device asks once until the developer changes it. Android uses the Play Games friends question; iOS shows the applied access reason. Add-friend and profile screens have a way back to the game. Batch mode keeps immediate results.

In Play mode the page offers **Reset simulated session**, **Complete pending**, and **Recheck permission on resume**. Debug's **Manage platform friends** supplies Load, Next, Refresh, Request access, and Show add friend.

Core's `friend.simulation.set` accepts `{"scenario":"ConsentRequired"}` or, in Play mode, `{"operation":"Reset"}`, `{"operation":"Complete"}`, or `{"operation":"Resume"}`. Omitted fields keep their values; `{}` reports the scenario. Create a preview and apply the exact plan through Core's mutation transaction.
