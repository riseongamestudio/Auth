# Developer setup

Open **RiseOn > Auth** or **Edit > Project Settings > RiseOn > Auth**. **Open Bootstrap**, under the issues, opens the shared profile settings. Issues appear first with buttons to the owning tool. Google setup owns AppId/WebClientId; Apple Build Settings owns the Game Center entitlement. iOS developers install Apple GameKit/Core on macOS first. Windows needs no Apple SDK for either simulation profile. Missing/wrong iOS SDKs block builds and link to installation instructions. Auth does not duplicate vendor settings or manage iCloud.

Not set up is informational until an explicit build request is evaluated. Tester/Marketing can continue without registration; Final remains strict. Keep the Google-generated default manifest. Google profile creation reads SUPPRESS_GAME_PROFILE_CREATION: absent/false is Google default and true is Defer. Existing true stays intact on refresh. Use Google profile creation default removes the override; Defer Google profile creation writes true. Both explicit changes preserve unrelated XML, support Undo/redo, and reject stale snapshots. A choice captured before navigation or refresh is rejected. No manifest reads occur during repaint. Automatic sign-in, welcome UI, and platform history can still appear. Malformed or partial vendor setup must be fixed through its owning tool.

Editor scenarios cover success, cancellation, InternalError, no callback, native busy, and configuration errors. The settings page handles pending callbacks, account changes/loss, and duplicate events. Fixtures stay in UserSettings/RiseOn and never enter builds; simulation does not prove console/account/native availability.

See the [main README](../README.md).
Successful sign-in shows a top greeting based on the captured Play Games animation and Game Center banner. It uses the simulated player name and avatar initial. Account selection and sign-in results are unchanged.

The Android Profile overview follows the device capture: account header, avatar with level, player name and statistics. The deeper account controls and iOS Settings content retain their existing implementation; the supplied iOS profile capture is a different screen.

Android account and greeting text use the shared Google Sans Stand-in subsets. The Game Center guide uses the shared iOS system card; the Settings contents remain minimal.
