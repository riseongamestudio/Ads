# Debugger

Integration Dev see [RiseOn Ads ](../../README.md) for general installation and configuration.

Pack debug window for test build. The dev reader attaches it to the game's cheat menu and the tester uses it on the computer.

## Open the window

| Method | Behavior |
|---|---|
| `AdsDebugger.Show()` | Open the window. While it's open, it doesn't do anything |
| `AdsDebugger.Hide()` | Close the window (the **Close** button in the window also calls this function) |
| `AdsDebugger.IsShowing` | The window is open |

- Call only on Unity thread.
- Pack does not open the window itself and has no floating button: only `AdsDebugger.Show()` opens it. The game calls this function from its cheat menu, so the store version has no way to open the window.

## In the window

- **Advertising ID** of the device: GAID on Android, IDFA on iOS, with **Copy** button. Testers register this ID on AdMob and LevelPlay so that the machine can receive test ads without having to change the unit id or rebuild:
  - AdMob: paste into Settings → Test devices on the AdMob website. The machine receives test ads from real units.
  - LevelPlay: paste into Settings → Test devices, then select the ad source to test and click **Test ads**. The machine only receives advertisements from that network, and LevelPlay automatically returns the configuration to the same within an hour ([Unity, Integration testing ](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/integration-testing) ).

  MAX does not need this ID: tester enables test ads in Mediation Debugger (button below) ([AppLovin, Test Mode ](https://support.applovin.com/en/max/unity/testing-networks/test-mode/) ).
- If the ID cannot be read, the window writes the reason instead of the ID:
  - Android: user has deleted advertising ID (Settings → Privacy → Ads), or Google Play services error (error window it returns).
  - iOS: app is not allowed to track (ATT), so IDFA is all 0. The **Tracking (ATT)** line records the status. The status `Denied` has an additional button to open the app's Settings to turn it back on. `Restricted` , Screen Time or device management is blocking this permission, the app's Settings do not have a switch to turn it on.
  - Editor and other platforms: no advertising ID.
- Each running mediation has a button that opens the debug tool for that SDK:

  | Mediation | Tools |
  |---|---|
  | AdMob | Ad Inspector (only opens on devices registered for testing) |
  | MAX | Mediation Debugger |
  | LevelPlay | Test Suite |

  If the tool cannot be opened, the text below the button says what to do. On Android the tool is a separate Activity, the game is paused; When the window is open, that pause does not count as the player leaving the game, so return without turning on the open ad app. LevelPlay only opens Test Suite when prompted at initialization: the first click on a machine only saves the flag to `PlayerPrefs` ( `RiseOn.Ads.LevelPlay.TestSuite` ). The tester completely closes the app and then reopens it, from there the button opens the Test Suite. The flag stays on the device until app data is deleted.

## Layer and touch

- Developer opens debugger using UIDocument/UI Toolkit, no need for EventSystem; The game owns the EventSystem and the game's input module. Pack does not create or delete them.
- Developer adjusts **Debugger Order** on Project Settings > RiseOn > Ads page; default 25000 in tool range 20000–29999. UIDocument has a blurred background that covers the screen, receiving the UI Toolkit pointer on the window.
- Developers automatically bypass gameplay input reading directly from `Input` /Input System when `AdsDebugger.IsShowing` ; UI Toolkit callbacks do not block those input paths.
- Tester hides the banner, MRec and native before opening the debugger on the device: the platform view is above the Unity content, touching the ad still activates the ad.
