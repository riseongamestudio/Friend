# Changelog

Integrators and maintainers follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [6.1.0] - 2026-12-31

- The Android player finder follows the captured search screen. Permissions share the iOS system alert card and the white Play Games friends sheet.

- Editor: redraw friends access from device captures: the white Play Games gaming-community sheet in both themes and the Game Center friends alert on iOS.

- Friends permission now waits for Allow or Deny in the platform stand-in. Add-friend and profile presentations show player screens with a way back to the game; developer controls stay on the settings page or in Debug.
- The settings page and `friend.simulation.set` can reset the session, complete a pending callback, and recheck permission on resume. The unused developer panel page count and layer settings are removed.
- Depends on `com.riseon.auth` 12.0.0 and Platform stand-ins; the internal shared panel and its animation dependency are gone. Batch mode keeps immediate results.

## [6.0.6] - 2026-12-28

- Editor only: the simulated friends moved from `Library` to `UserSettings/RiseOn`, so deleting `Library` no longer loses it. It starts over once.

## [6.0.5] - 2026-12-25

- The popup for a failed start, when chosen in the step's settings, has its own words instead of a general message.
- Google Play Games now comes only through `com.riseon.auth`, so its version is set in one place.
- Requires `com.riseon.auth` 11.0.0, where `AuthSdk.ConnectAsync` is now `AuthSdk.SignInAsync`.

## [6.0.4] - 2026-12-24

- Fixed: the Editor simulation could be iOS while Auth's was Android. It now is what Auth's simulated device is, and its own Platform choice is gone.

## [6.0.3] - 2026-12-24

- Fixed: a game with RiseOn.Core 9 could get an older Auth pack that does not compile with it. This version needs RiseOn.Auth 8.0.0.

## [6.0.2] - 2026-12-24

- Fixed: the player's way back from a Game Center or Play Games screen could count as a new visit and show an App Open ad. The pack now marks the screen before it opens.

## [6.0.1] - 2026-12-23

- Fixed: on iOS, Game Center's friend request screen answered `Busy` while another native popup was open. It now opens on top of it.

## [6.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. The default is to continue, as before.

## [5.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- **Breaking:** `FriendResult<T>` and `FriendError` -> `RiseOn.Core.Result<T, FriendCode>` and `ResultError` (`Succeeded` -> `IsSuccess`, `Error.Code` -> `Code`); `FriendState.Error` is a `ResultError` next to `FriendState.Code`.
- **Breaking:** awaitable calls return `UniTask`, and canceling the token throws `OperationCanceledException`.
- **Breaking:** `FriendSdk.ObserveState(callback)` -> the `FriendSdk.StateChanged` event; read `FriendSdk.State` after subscribing. Subscribers stay across Shutdown.
- `FriendSdk.IsReady` is new, and calls made before Boot wait for it.
- No App Open ad follows the friend access and add-friend screens.
- Use singular Friend type names throughout the API, editor, analyzer and native bridge.
- The menu opens Friend directly, without a "Settings" child.
- The link to Bootstrap is the shared one, in the same place on every settings page.

## [4.0.7] - 2026-12-20

### Added

- Add typed headless local authoring create/validate/preview/apply actions, guarded Core mutations, stale-plan checks, settings ownership protection, explicit file previews and verified readback. Pin Core 8.0.21.

### Fixed

- Align the launcher bundle manifest with the existing tooling pin so checksum verification includes the shared rename tools.

- Bind headless action descriptions and missing-reason diagnostics to the shared action labels; stale-plan errors identify the exact preview action to retry.

## [4.0.6] - 2026-12-19

- Published the Unity 6000.7 package as `com.riseon.friend`.
- Standardized all assemblies on `ODIN_INSPECTOR_4_1`.
- Updated the Android and iOS adapters to the singular package namespace.
- Removed obsolete references from current metadata and instructions. Historical release facts remain below.

## [4.0.4] - 2026-12-19

- Added the current friend session and native adapter contracts.

## [3.0.6] - 2026-12-18

- Released the exclusive `ODIN_INSPECTOR_4_1` gate with current UPM validation.

## [3.0.4] - 2026-12-18

- Published with corrected Odin 4.1 release tooling and the exclusive `ODIN_INSPECTOR_4_1` gate.

## [3.0.3] - 2026-12-18

- Released the exclusive `ODIN_INSPECTOR_4_1` gate with corrected UPM tooling.
- Required the licensed Odin Inspector 4.1 symbol `ODIN_INSPECTOR_4_1` exclusively.

## [3.0.2] - 2026-12-18

- Normalized the Odin Inspector 4.1 symbol across source, tests, and generated evidence.

## [3.0.1] - 2026-12-09

- Auth 3.0.1 themes all child controls in the shared simulation dock. CI checks action-name contracts on each commit and tag.

## [3.0.0] - 2026-12-08

### Changed

- Boot schedules use Bootstrapper 4.0.0 profiles. The pack declares defaults through `CreateDefaults()` and preserves its business settings.
- Waiting before activation or on a profile-disabled step returns a clear error. RiseOn dependencies match versions verified in the local sandbox.

## [2.0.1] - 2026-12-07

### Changed

- Integrations use the served `com.riseon.utils` 5.1.3 or later.
- Integrations use the matching `com.riseon.auth` 2.0.1 release.
- Integrations use `com.riseon.bootstrapper` 3.0.1 as listed in that release's dependency table.

## [2.0.0] - 2026-12-06

Upgrade from 1.0.0 using the public-result renames below.

### Changed

- Writing the access reason records **Apply access reason** in Undo. Undo/Redo restores the exact value.
- FriendsActions owns action names used by buttons, dialogs, Undo, and instructions. Contract checks detect inconsistent names across source and documentation.
- An initially empty reason shows neutral guidance and disables **Apply access reason**. Errors appear after editing or attempting the action. Returning after a successful Apply reads the asset rather than an old draft.
- Empty or whitespace-only drafts show an inline error and disable **Apply access reason**. Keep draft preserves an invalid draft and its error when leaving and returning.
- iOS exports preserve valid Xcode plist DTDs and every unrelated key.
- Games use `FriendsResult<T>` instead of the old result wrapper.
- Results use `Succeeded`, `Value`, and `Error`; native failure metadata uses `VendorDomain` and `VendorCode`. Games can import all three social namespaces without aliases.
- The shared simulation dock supports tabs, scrolling in narrow layouts, Bring controls forward, and the pack's Overlay order.
- Startup runs through BootStep with explicit pre-start errors. Desktop/WebGL returns Unsupported, Boot reports NotApplicable, and native SDKs are not called.
- Dependencies were Bootstrapper 3.0.0, Debug 3.0.0, Utils 5.1.1, and Auth 2.0.0 from RiseOn.
- Renamed FriendsError.Domain/NativeCode to VendorDomain/VendorCode. Leaving with a reason draft offers **Apply access reason** or **Discard unapplied reason**; changing the exported reason has a separate action.
- Move `Assets/Resources/RiseOnFriendsSettings.asset` to `Assets/RiseOn/Friends/Resources/RiseOnFriendsSettings.asset` through the Project window, preserving `.meta`. Tools do not move the asset automatically.

## [1.0.0] - 2026-12-05

### Added

- FriendsSdk reads friends, requests access, and opens native friend UI through an Auth 1.0.0 session.
- Games observe sticky state and versioned invalidation. Cursors are single-use, cancellation removes a waiter while Busy remains until native completion, and data expires after 30 calendar days.
- Preview/Apply configures the iOS reason. Export writes NSGKFriendListUsageDescription and blocks missing or conflicting values.
- Acceptance tools include simulation UIDocument, DebugElement, Unity tests, and semantic analyzer ROFR001.
- Public photo completion is checked across 90 invalidation/timing/result combinations, valid photos, target identity, cancellation, and worker-thread callbacks.

### Changed

- Games receive `FriendPlayer` through `FriendPage.Players` and use `FriendPlayer.Identity` as the service target.

### Fixed

- Photo completion cannot report success after the Friends lease ends during the final Auth await. `FriendPlayer.LoadPhotoAsync` validates completion on Auth 1.0.0 while preserving native failures.
- Analyzer DLL verification uses deterministic builds independent of clone paths and Git revisions.
- Android adapter selection follows the runtime platform. Android managed code is also compiled for iOS checks.
- Debug and iOS photo helpers use static local functions with explicit context. Simulation fixture fields retain their names with SerializeField and internal visibility.

### Migration

- Replace `AuthPlayer` declarations for page elements with `FriendPlayer`, keep `player.LoadPhotoAsync(token)`, and pass `player.Identity` to APIs needing `AuthPlayer`. `Identity.LoadPhotoAsync` returns InvalidPlayer with guidance. No alias, shim, or implicit conversion exists. The first registry release already used FriendPlayer; no earlier AuthPlayer release was served.
- New integrations order AuthSdk.Boot before FriendsSdk.Boot, subscribe to invalidation, and clear cached players, photos, and derived data when its version changes. Install authentication Apple SDKs on macOS as documented by Auth and configure the iOS access reason before building.
