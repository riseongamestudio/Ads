# Debugger

For installation and setup, see [RiseOn Ads](../../README.md).

The pack's debug window for test builds. Add it to your game's cheat menu; testers use it on the device.

## Open the window

| Method | Behavior |
|---|---|
| `AdsDebugger.Show()` | Opens the window. Does nothing if it is already open |
| `AdsDebugger.Hide()` | Closes the window (the window's **Close** button calls this too) |
| `AdsDebugger.IsShowing` | Whether the window is open |

- Call these on the Unity thread only.
- The pack never opens the window itself and has no floating button: only `AdsDebugger.Show()` opens it. Call it from your cheat menu, which the store build does not have, so players cannot open the window.

## In the window

- The device's **advertising ID** (GAID on Android, IDFA on iOS) with a **Copy** button. Testers register this ID on AdMob and LevelPlay to get test ads without changing unit ids or rebuilding:
  - AdMob: paste it into Settings → Test devices on the AdMob website. The device then gets test ads from real units.
  - LevelPlay: paste it into Settings → Test devices, choose the ad source to test and click **Test ads**. The device then gets ads from that network only, and LevelPlay restores the normal setup within an hour ([Unity, Integration testing](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/integration-testing)).

  MAX does not need this ID: turn on test ads in Mediation Debugger (button below) ([AppLovin, Test Mode](https://support.applovin.com/en/max/unity/testing-networks/test-mode/)).
- If the ID cannot be read, the window shows the reason instead:
  - Android: the user deleted the advertising ID (Settings → Privacy → Ads), or Google Play services returned an error (shown in the window).
  - iOS: the app is not allowed to track (ATT), so the IDFA is all zeros. The **Tracking (ATT)** line shows the status. `Denied` adds a button that opens the app's Settings so you can allow tracking. `Restricted` means Screen Time or device management blocks it, and the app's Settings have no switch for it.
  - Editor and other platforms: there is no advertising ID.
- Each running mediation has a button that opens its SDK's debug tool:

  | Mediation | Tools |
  |---|---|
  | AdMob | Ad Inspector (only opens on devices registered for testing) |
  | MAX | Mediation Debugger |
  | LevelPlay | Test Suite |

  If the tool cannot open, the text under the button says what to do. On Android the tool is a separate Activity and the game is paused; because the window is open, that pause does not count as the player leaving, so no app open ad shows on return. LevelPlay only opens the Test Suite if it was requested at initialization: the first click on a device only saves a flag in `PlayerPrefs` (`RiseOn.Ads.LevelPlay.TestSuite`). Close the app completely and reopen it, then the button opens the Test Suite. The flag stays until the app data is deleted.

## Layer and touch

- The window uses UIDocument/UI Toolkit and needs no EventSystem. Your game owns its EventSystem and input module; the pack does not create or delete them.
- Set **Debugger Order** on Project Settings > RiseOn > Ads (default 25000, range 20000–29999). The window dims the whole screen and receives the UI Toolkit pointer.
- If your gameplay reads input directly from `Input` or the Input System, skip it while `AdsDebugger.IsShowing`: UI Toolkit callbacks do not block those paths.
- Hide the banner, MRec and native ads before opening the window on a device: the platform views are above Unity content, so touching an ad still activates it.
