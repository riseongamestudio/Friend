# RiseOn Friend

## Contents
This package provides the Friend runtime, editor settings, native adapters, and tests.

## Requirements
Unity 6000.7.0f1 or newer in the RiseOn 6.7 line. Install Odin Inspector 4.1 and define `ODIN_INSPECTOR_4_1`.

## Installation
Add `com.riseon.friend` from the RiseOn registry. For local development use `https://github.com/riseongamestudio/Friend.git` or `file:D:/Unity/Projects/Friend`. The package folder is the repository root.

<!-- riseon:self-install -->
```json
"com.riseon.friend": "4.0.7"
```
<!-- /riseon:self-install -->

The package uses RiseOn Auth, Bootstrap, Debug, and Core.

## Overview
The package exposes a platform-neutral friends session and native adapters for Google Play Games and Apple Game Center. The game owns presentation and storage of friend rows.

## Quick start
Boot Auth before Friend, await the Friend boot step, then call the session APIs from the main thread. Read `FriendSdk.State` as a `FriendState` and inspect `FriendAccess` before requesting the list. Check the `FriendResult<T>` returned by `FriendSdk.LoadFriendsAsync` and handle `FriendError.Code` explicitly. Clear cached rows and photos when `InvalidationVersion` changes.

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
