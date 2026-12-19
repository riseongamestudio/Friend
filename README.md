# RiseOn Friend

`com.riseon.friend` reads the player's platform friends, requests access, and opens the native friend request UI. The game renders the list from `FriendPlayer`; the package does not own relationships or a backend.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Components](#components)
- [Change log](#change-log)
- [License](#license)

## Requirements

Use Unity 6000.7.0f1 or a later 6000.7 patch. Install Odin Inspector 4.1 separately and enable `ODIN_INSPECTOR_4_1`. The package uses Auth 5.0.5, Bootstrap 6.0.11, Debug 5.0.8, Core 8.0.19, Google Play Games 2.3.0, and the Unity modules listed in `package.json`.

## Installation

Add the RiseOn registry and install the package in `Packages/manifest.json`:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon", "com.google.play.games"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": { "com.riseon.friend": "4.0.3" }
}
```
<!-- /riseon:self-install -->

## Overview

`FriendSdk.Boot` runs after `AuthSdk.Boot`. The package tracks access, invalidation, pagination, consent, and native errors for Android Play Games and iOS Game Center. It never treats a native UI close event as proof that a request was accepted.

## Quick start

Add `FriendSdk.Boot` after `AuthSdk.Boot`, then call `FriendSdk.LoadFriendsAsync(count)` from a user-facing screen. Request access explicitly with `FriendSdk.RequestFriendsAccessAsync()` and open the platform request UI with `FriendSdk.ShowAddFriendAsync(target)`. Dispose observers when the view closes and discard data after invalidation.

## Components

- Runtime API and state: `Runtime/FriendSdk.cs`, `Runtime/State`, and `Runtime/Pages`.
- Platform adapters: `Runtime/Platforms` for Play Games and Game Center.
- Editor settings and simulation: `Editor/Settings` and `Editor/Simulation`.
- Analyzer and tests: `Generator~`, `Tests`, and `Analyzer`.

## Change log

See [CHANGELOG.md](CHANGELOG.md) for migration and release history.

Install from Git with `https://github.com/riseongamestudio/Friend.git?path=/` or use a local checkout: `"com.riseon.friend": "file:D:/path/to/Friend"`.

## License

MIT. See [LICENSE.md](LICENSE.md). Vendor SDKs retain their own licenses.
