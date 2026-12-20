# RiseOn Friend

## Contents
This package provides the Friend runtime, editor settings, native adapters, and tests.

## Requirements
Unity 6000.7.0f1 or newer in the RiseOn 6.7 line. Install Odin Inspector 4.1 and define `ODIN_INSPECTOR_4_1`.

## Installation
Add `com.riseon.friend` from the RiseOn registry. For local development use `https://github.com/riseongamestudio/Friend.git` or `file:D:/Unity/Projects/Friend`. The package folder is the repository root.

<!-- riseon:self-install -->
```json
"com.riseon.friend": "4.0.6"
```
<!-- /riseon:self-install -->

The package uses RiseOn Auth, Bootstrap, Debug, and Core.

## Overview
The package exposes a platform-neutral friends session and native adapters for Google Play Games and Apple Game Center. The game owns presentation and storage of friend rows.

## Quick start
Boot Auth before Friend, await the Friend boot step, then call the session APIs from the main thread. Handle `Unsupported`, consent, cancellation, and account invalidation explicitly.

## Components
- `RiseOn.Friend` runtime API and friend state.
- Android and iOS platform adapters.
- Editor settings and validation for iOS usage descriptions.
- Debug and simulation assemblies for development builds.

## Change log
See `CHANGELOG.md` for the current release history.

## License
See `LICENSE.md`.
