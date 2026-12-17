# RiseOn Friend

Game programmers use `com.riseon.friend` to read the Play Games v2/Game Center friend list, request permission and open the platform's friend UI. The game draws its list from `FriendPlayer`; the package owns neither friendship relationships nor a backend.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

| Dependency | Version | Source | Purpose |
|---|---|---|---|
| Unity | 6000.3 | Unity Hub | Editor, Android, iOS; desktop returns Unsupported |
| Odin Inspector | Project license | Asset Store, enable `ODIN_INSPECTOR`  | Gate all assemblies and controls Editor |
| `com.riseon.auth` | 4.0.0 | Registry RiseOn | Session and AuthPlayer |
| `com.riseon.bootstrap` | 5.0.0 | Registry RiseOn | BootStep and boot order |
| `com.riseon.debug` | 4.0.0 | Registry RiseOn | Test menu for dev |
| `com.riseon.core` | 7.0.0 | Registry RiseOn | Editor controls and CodeRename |
| `com.google.play.games` | 2.3.0 | Registry RiseOn | Play Games v2 on Android |
| `com.unity.modules.androidjni` | 1.0.0 | Module Unity | The package's runtime module |
| `com.unity.modules.uielements` | 1.0.0 | Module Unity | The package's runtime module |
| `com.unity.modules.unitywebrequesttexture` | 1.0.0 | Module Unity | The package's runtime module |
| `com.unity.modules.imageconversion` | 1.0.0 | Module Unity | The package's runtime module |
| `com.unity.modules.imgui` | 1.0.0 | Module Unity | The package's runtime module |
| `com.annulusgames.lit-motion` | 2.0.2 | OpenUPM | Fade overlay simulation |
| `com.apple.unityplugin.gamekit` | 4.1.0 | iOS developer installs on Mac | Authentication and Game Center |
| `com.apple.unityplugin.core` | 3.3.0 | iOS developer installs on Mac | Native interop Apple |

## Installation

Integrator adds registry entries to `Packages/manifest.json`; RiseOn's specific scope beats OpenUPM's `com.google` scope:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.google.play.games"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.friend": "4.0.0" }
}
```
<!-- /riseon:self-install -->

Developer uses `file:D:/Unity/Projects/Friend` for local checkout. People who install via Git use `https://github.com/riseongamestudio/Friend.git`. The example targets Friend 4.0.0. Until that version is published, use the reviewed local source with its declared dependency versions.

## Overview

Install Friend 4.0.0 with the dependency versions in package.json. When upgrading from the plural package ID, follow the breaking rename instructions in CHANGELOG; retain asset metadata when moving settings.

Game reads `FriendsResult<T>.Succeeded` , `Value` , `Error` ; The game reads native errors using `Code` , `Operation` , `Platform` , `Message` , `VendorDomain` , `VendorCode` .

The developer opens the simulations simultaneously in Play Mode and then selects the Auth, Friend, or Leaderboard tab in a UI Toolkit dock. The currently selected tab is the only control; Dev press **Bring controls forward** to raise the dock to order 32767. Dev select Overlay order in the settings pack to set the order when selecting the tab again; Dock scrolls vertically when window is narrow. Dev click Hide simulation controls in Auth/Friend or Close simulated native UI in Leaderboard to close that pack's area.

The game starts up via `AuthSdk.Boot` and then depends on BootStep; call `AuthSdk.ConnectAsync` before Boot returns NotStarted. Game builds for desktop/WebGL still go through the validator and receive Unsupported from the API; Boot returns NotApplicable with a reason and each pack logs an error at initialization.


The programmer places `FriendSdk.Boot` after `AuthSdk.Boot` in the boot plan; The Friend step only builds the adapter and registers the Auth snapshot. Boot LocalOnly still builds Friend; All service operations return `NotSignedIn`.

The game calls `LoadFriendsAsync(count)` with a positive number chosen by the game. The game correctly transmits `FriendCursor` and returns it next time; The cursor is consumed once, associated with the session/query, and is not a platform token. The game uses `forceReload: true` on the first page when the player requests a refresh. Caller cancels waiter with `CancellationToken`; native still runs and keeps gate Busy until completed.

The game calls `RequestFriendsAccessAsync()` from the player action. Load and resume do not open consent. Android asks for a new resolution each time you click; canceling consent returns Denied. iOS keeps Denied and Restricted separately. The game receives the original error via `FriendsError.Operation`, `Platform`, `VendorDomain`, `VendorCode`, `Message`; Network errors do not become Denied.

Game calls `ShowAddFriendAsync(target)` to open compare profile Android; target null opens search. iOS ignores the target and opens Messages for the player to choose the recipient. The game does not use Presented/Closed as proof of having sent/accepted an invitation or made a friend. The game actively refreshes when the list needs to be updated. Game Center returns only friends who have also authorized access for the game with the same bundle ID. The game does not have an API to count pending invitations or find names and receive data; Players use a platform UI, with layout/colors managed by the operating system.

## Quick start

The developer attaches the subscription to the view lifecycle and drops all copies when `InvalidationVersion` changes:

```csharp
using System;
using RiseOn.Friend;

long invalidation = -1;
IDisposable subscription = FriendSdk.ObserveState(state => {
    if (invalidation == state.InvalidationVersion) return;
    invalidation = state.InvalidationVersion;
    // Clear the game's friends, photos, and derived data here.
});

var page = await FriendSdk.LoadFriendsAsync(count: 20);
if (page.Succeeded) {
    foreach (var player in page.Value.Players) {
        // DisplayName can be null. Photo completion validates this friend query.
        var version = FriendSdk.State.InvalidationVersion;
        var photo = await player.LoadPhotoAsync();
        if (version != FriendSdk.State.InvalidationVersion) continue;
        // Display the photo only while this query remains valid.
    }
    var next = page.Value.Next;
}

// Dispose when the view closes.
subscription.Dispose();
```

The game reads the element `FriendPage.Players` using `FriendPlayer`. The game still calls `player.LoadPhotoAsync(token)` to receive `RiseOn.Auth.AuthResult<AuthPhoto>`. Friend check lease after all Auth calls are completed: reload, change permissions, request consent, resume Android, change/lose session, shutdown or expire all block old Success, including null images. Native error preserves instance/domain/code; Destroying a waiter does not destroy native or other waiters.

Game transmits `player.Identity` into `FriendSdk.ShowAddFriendAsync` or receives service API `AuthPlayer`; ID/platform/generation/name is preserved. `Identity` only serves as a target and refuses to load images with the guided error `InvalidPlayer`. The game downloads your photos via `FriendPlayer.LoadPhotoAsync`, not `Identity.LoadPhotoAsync`. The integrator will discard received results if the view/query is invalidated before use; pack does not revoke retained game copies.

The game only uses Google friend data for the friend function displayed to the player; Do not send analytics/advertising/research/third parties. Pack only keeps data in memory. The game deletes all derived data/images/copies when invalidated, iOS denied/restricted or expired. The game does not save friend data to save/cloud. Android checks the 30-day time limit at load/resume; Photos also block data expiration. Refresh error of not returning expired cache to success. Reload iOS deletes collected data before receiving new lists, even if you no longer share.

Configurator open **Project Settings > RiseOn > Friend** or **RiseOn/Friend**, enter iOS reason, click **Preview reason changes**, check file/effect then press **Apply access reason**. Build correctly exported reason **Apply access reason** to `NSGKFriendListUsageDescription`; empty reason blocking iOS build. The game localizes itself using `InfoPlist.strings`. When exporting with a different key, the configurator selects **Use export as draft** then **Preview reason changes** / **Apply access reason**, or **Replace access reason in export** according to the file information being displayed. Import/open site/build does not automatically correct conflicts or AppId/entitlement.

The Editor selects Android/iOS that matches Auth simulation. Fixture at `Library/RiseOn/FriendsSimulation` ; overlay uses UIDocument, according to Editor skin and default sortingOrder 30010, editable in 30000–32767 according to studio convention. The tester uses scenarios Paged/Empty/HiddenName/PhotoError, consent/revoke, refresh error, Pending and old Messages/OS errors; account switch/loss uses Auth simulation. The tester completes the Pending callback using the explicit button. Debug only displays state/error/count, not identity; Load/Next/Refresh/Request access/Show are all clicked by the user.

The programmer handles warning **ROFR001** using the corresponding FriendSdk API. Analyzer only applies Friend reference assemblies; Games with duplicate namespaces are still checked. The programmer uses `#pragma warning disable ROFR001` in the bypass section on purpose. Runtime checks the session before operating; analyzer/guard is not proven to catch all bypasses.

Dev opens page with empty reason and sees neutral suggestion; After editing the field or trying **Apply access reason** with an empty reason/space, the dev sees a red error next to the field and the button **Apply access reason** is disabled; The asset recording error appears next to the field and draft and when returning to the page. Dev **Apply access reason** successfully retrieved the current reason from the asset when reopening the page. Dev leaves the page with an invalid draft select **Keep draft** or **Discard unapplied reason**; with valid draft select **Apply access reason** or **Discard unapplied reason**; dev replace reason in export via **Replace access reason in export** separately.

## Components

| Read maintainer | Responsibility |
|---|---|
| [Runtime/State](Runtime/State/README.md) | Main thread, sticky state, invalidation and errors |
| [Runtime/Platforms](Runtime/Platforms/README.md) | Native buffers/consent/UI and ownership image |
| [Editor](Editor/README.md) | **Preview reason changes** / **Apply access reason**, build validation, simulation |
| [Generator~](Generator~/README.md) | Source/build/check analyzer |
| Tests/Editor, Tests/PlayMode | Tester running Unity Test Runner with testable package |

Acceptors differentiate Editor/compile tests from native runtime. The SignedIn, consent/revoke, image, real pagination, compare/search/Messages branch requires a test/console/provisioning account with the correct game and a real iOS device; simulator does not replace that check.

Reconcile maintainer [PlayersClient](https://developers.google.com/android/reference/com/google/android/gms/games/PlayersClient), [Associate Friend](https://developer.android.com/games/pgs/android/friends), [Google terms](https://developer.android.com/games/pgs/terms#privacy_and_data_protection), [GameKit friends](https://developer.apple.com/documentation/gamekit/connecting-players-with-their-friends-in-your-game) and [Messages friend request](https://developer.apple.com/documentation/gamekit/gklocalplayer/presentfriendrequestcreator(from:)-7j1kn).

## Change log

The upgrader reads [CHANGELOG ](CHANGELOG.md) .

## Startup profile

Dev configures on/off, blocking/background, predecessor, weight, text, error action and slow threshold in **Project Settings > RiseOn > Bootstrap**, per profile. Pack only declares `CreateDefaults()` and required dependencies; Business settings still belong to this pack.

Auto defaults to triggering a one-time boot from the first scene (unassigned scene uses Default). Dev wants to proactively turn off Auto and call `BootstrapSdk.Start(BootProfiles.Gameplay)` after generating key profile on Bootstrap page; The function returns the same `BootRun` when called back with the profile. Dev `await BootstrapSdk.Completed` to wait for the blocking step or call `WhenReady()` on the pack's corresponding BootStep to read the step results. Wait before activation or disabled step gives clear error; Other profiles after activation are rejected. Dev reads Snapshot/Report to see background steps.

## License

Distributor reads [MIT](LICENSE.md); The vendor SDK holds the vendor's own license.
