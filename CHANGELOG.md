# Change log

Integrators and maintainers read changes according to [Keep a Changelog ](https://keepachangelog.com/en/1.1.0/) .

## [Unreleased]

## [4.0.0] - 2026-12-17

### Changed

- Breaking rename for `com.riseon.friend@4.0.0`: replace package ID `com.riseon.friends` with `com.riseon.friend`. Use namespace `RiseOn.Friend` and `FriendSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.

### Fixed

- Stop retired load, consent and resume operations immediately after synchronous state observers change the account, sign out or shut Friend down. Preserve replacement state and report StaleSession for retired completions.
- Correct current Friend menu links, Auth 4.0.0 ownership documentation and generator documentation links.
- Retain session ownership through reentrant startup, shutdown and synchronous observer attachment. Retired startup cannot leave an orphan host or erase a replacement session.
- Ignore late native failures from retired account operations across load, consent, presentation, access checks and resume.
- Place Bootstrap navigation before access-reason editing and end the settings GUI event after opening Bootstrap.


## [3.0.1] - 2026-12-09

- Dev uses Auth 3.0.1 to create a common emulator dock that covers the theme of all child controls; CI checks contract operation name on each commit and tag.

## [3.0.0] - 2026-12-08


### Change

- Dev configures boot schedule according to Bootstrapper 4.0.0 profile; pack declares by default via `CreateDefaults()` and keeps its own business configuration.
- The consumer receives a clear error when waiting before activating or when the profile turns off the step; RiseOn dependency matches the versions checked in the local sandbox.

## [2.0.1] - 2026-12-07

### Change

- The integrated dev installs `com.riseon.utils` at least 5.1.3 according to the served registry version.

- Integrated dev uses the same batch versions: `com.riseon.auth` 2.0.1.

- The integrated dev installs `com.riseon.bootstrapper` 3.0.1 according to the dependency table in README.

## [2.0.0] - 2026-12-06

Those who upgraded from 1.0.0 renamed public result according to the instructions below (major 2.0.0).

### Change

- Dev sees **Apply access reason** in the Undo group after writing the reason; The checker verifies that Undo/Redo restores the correct value.

- Maintainer uses FriendsActions as a source of action names for buttons, dialogs, Undo, and instructions; The tester runs contract checks to catch discrete names on the source and package-wide documents.

- Dev opens page with empty reason finds neutral suggestion and **Apply access reason** is locked; The red error only appears after editing the field or trying **Apply access reason**. Dev presses **Apply access reason** to successfully retrieve the reason from the asset when returning, without keeping the old draft.
- Dev fixes empty/space reason to see red error next to field; **Apply access reason** is disabled. Dev keeps draft invalid when leaving page with Keep draft; The asset recording error still appears and the draft is kept when returning.

- Dev exports iOS with valid DTD plist to Xcode; Friends retains keys other than the reason for accessing friends.
- Game changes `Result<T>` to `FriendsResult<T>`.
- The game uses `Succeeded` , `Value` , `Error` for results and `VendorDomain` / `VendorCode` for native error metadata; The game can use all three social namespaces without needing an alias.
- Dev selects a tab in the global simulation dock, scrolls the control area when narrowed, and clicks Bring controls forward to raise the dock; The dev still configures the Overlay order of the pack.
- Dev runs startup through BootStep; The pre-startup API returned a clear error. Game on desktop/WebGL receives Unsupported, Boot says NotApplicable and does not call native SDK.
- Developers install Bootstrapper 3.0.0, Debug 3.0.0, and Utils 5.1.1.
- Dev installs Auth 2.0.0 from RiseOn registry.
- The game changes FriendsError.Domain/NativeCode to VendorDomain/VendorCode. Dev selects **Apply access reason** or **Discard unapplied reason** for the reason draft when leaving the page; The operation to replace reason in export has its own button.
- Dev moves `Assets/Resources/RiseOnFriendsSettings.asset` to `Assets/RiseOn/Friends/Resources/RiseOnFriendsSettings.asset` using Project window and keeps `.meta` ; The tool does not automatically convert assets.

## [1.0.0] - 2026-12-05

### Added

- The game uses FriendsSdk to read the list, request permission to read and open the platform friend UI via session Auth 1.0.0.
- The sticky state/invalidation tracking game has a version, a disposable cursor, a Busy/cancel waiter, and data that is 30 calendar days overdue.
- Configurator Preview/Apply iOS reason; Friends automatically exports NSGKFriendListUsageDescription and blocks builds when missing/conflicting.
- Testers use simulation UIDocument, DebugElement, Unity tests and semantic analyzer ROFR001.
- The maintainer checks the completion of the public image through a matrix of 90 invalidation/time/result combinations, along with a valid image, target identity, waiter cancellation, and callback from the worker thread.

### Changed

- Game receives `IReadOnlyList<FriendPlayer>` in `FriendPage.Players`; `FriendPlayer.Identity` provides `AuthPlayer` to the service target. First public release of the FriendPlayer API.

### Fixed

- The game does not receive Success images after the Friends lease ends in the last await Auth; Friends checks the completion of `FriendPlayer.LoadPhotoAsync` on Auth 1.0.0, keeping the native error intact.

- The maintainer checks the DLL analyzer against a specific build, regardless of the clone path or Git revision.
- Integrators choose Android adapters according to runtime platform; Android managed code is also compiled in iOS.
- Maintainers use static local helpers with clear context for Debug and iOS images; The simulated field fixture keeps the name with SerializeField and internal permissions.

### Migration

- Upgrader changed element declaration `AuthPlayer` taken from the page to `FriendPlayer`, kept `player.LoadPhotoAsync(token)` and passed `player.Identity` when another API needed `AuthPlayer`. `Identity.LoadPhotoAsync` returns `InvalidPlayer` with instructions; no alias/shim/implicit conversion. Initial release using the FriendPlayer API; There is no old version of AuthPlayer on the registry.

- The new integrator adds AuthSdk.Boot then FriendsSdk.Boot, registers invalidation, and deletes any copies/images/derived data when the invalidation version changes. The integrator installs the Apple Authentication SDK on macOS according to Auth and prepares the iOS account before the build.
