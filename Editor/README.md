# Developer setup

Open RiseOn/Auth/Settings. Issues appear first with buttons to the owning tool. Google setup owns AppId/WebClientId; Apple Build Settings owns the Game Center entitlement. iOS developers install Apple GameKit/Core on macOS first. Windows needs no Apple SDK for either simulation profile. Missing/wrong iOS SDKs block builds and link to installation instructions. Auth does not duplicate vendor settings or manage iCloud.

Not set up is informational until an explicit build request is evaluated. Tester/Marketing can continue without registration; Final remains strict. Keep the Google-generated default manifest. Once setup has started, choose Apply suppression to update only SUPPRESS_GAME_PROFILE_CREATION. Suppression defers profile creation; automatic sign-in, welcome UI, and platform history can still appear. Malformed or partial vendor setup must be fixed through its owning tool.

Editor scenarios cover success, cancellation, InternalError, no callback, native busy, and configuration errors. Overlay controls handle pending callbacks, account changes/loss, and duplicate events. Fixtures stay in Library and never enter builds; simulation does not prove console/account/native availability.

See the [main README](../README.md).
