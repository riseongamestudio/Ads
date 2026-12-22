# RiseOn.Ads

Developer configures ads at Project Settings > RiseOn > Ads and runs `AdsSdk.Boot` through Bootstrap after `ConsentSdk.Boot` ; default step runs in the background. Developer keeps remove-ads, spacing and ads rules when returning to the game in a class `IAdsManager` ; Projects that do not have their own manager use `DefaultAdsManager` .

Package `com.riseon.ads`, namespace `RiseOn.Ads`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Components](#components)
- [AdsSdk](#adssdk)
- [Project settings](#project-settings)
  - [Unit test of the network](#unit-test-of-the-network)
- [Manager class](#manager-class)
- [DefaultAdsManager](#defaultadsmanager)
- [In the Editor](#in-the-editor)
- [Other platforms](#other-platforms)
- [Quick start](#quick-start)
- [Consent of the SDK](#consent-of-the-sdk)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

The following dependencies are automatically installed by Package Manager according to `package.json` ; project does not need to enable additional modules manually.

| Dependency | Version | Purpose |
| --- | --- | --- |
| `com.unity.modules.screencapture` | 1.0.0 | Capture the background for a mock ad in Editor |
| `com.unity.modules.audio` | 1.0.0 | Sound of simulated advertising |
| `com.unity.modules.androidjni` | 1.0.0 | Runtime Android Java Bridge |
| `com.unity.modules.jsonserialize` | 1.0.0 | Copy configuration using JsonUtility |
| `com.unity.modules.imgui` | 1.0.0 | Inspector and configuration page in Editor |


| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 | | Version being used for development |
| [Odin Inspector](https://odininspector.com) | Install manually from Asset Store | Settings page items |
| `com.riseon.bootstrap` 10.0.5 | Resolved automatically from the RiseOn registry | Developers use AdsSdk.Boot to initialize ads |
| `com.unity.modules.uielements` 1.0.0 | Resolved automatically from `package.json` | Developer opens debugger with UIDocument |
| `com.riseon.consent` 7.0.2 | Resolved automatically from `package.json`  | The UMP and ATT streams that mediation waits for |
| `com.riseon.core` 8.0.0 | Resolved automatically from `package.json`  | Settings page items |
| `com.riseon.serialization` 5.0.0 | Resolved automatically from `package.json`  | Settings of each format, mediation list |
| `com.cysharp.unitask` 2.5.11 | Resolved automatically from `package.json` , from OpenUPM | Methods `async` |
| `com.unity.ugui` 2.7.0 | Resolved automatically from `package.json`  | Curtains and ad samples in the Editor |
| At least one adapter |  `com.riseon.ads.admob` , `com.riseon.ads.max` or `com.riseon.ads.levelplay`  | Mediation runs ads |
|  `com.riseon.remoteconfig` 4.0.0 (optional) | Install manually | Open the Remote Config key selection boxes: the box at the end of the **Mediations** line of each format in the Formats section, and the box at the end of the line of each field `AdRemoteSetting` of the manager class (spacing, end card... of `DefaultAdsManager` ). Without a pack, the boxes are dim and say **No Remote Config** |

"Auto-install" means Package Manager automatically gets the version from the Unity Registry and the registry declared in the manifest, even when installing the package using git URL. Odin is not available on UPM so it must be installed into the project first. Without Odin, the project reports an error from `RiseOn.Ads.Requirements` .

## Installation

**Registry RiseOn** (recommended): add RiseOn registry with scope `com.riseon` , and OpenUPM with scope `com.cysharp` , `com.google` (UniTask, External Dependency Manager of `com.riseon.consent` ), to `Packages/manifest.json` , then add the package and adapter needed:

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    {
      "name": "RiseOn",
      "url": "https://upm.riseongamestudio.com",
      "scopes": ["com.riseon"]
    },
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": ["com.cysharp", "com.google"]
    }
  ],
  "dependencies": {
    "com.riseon.ads": "10.0.16"
  }
}
```
<!-- /riseon:self-install -->

Each adapter needs to add the registry of the SDK it uses, see the adapter's README.

**Git URL**: dependencies are still taken by version from the registry, so the manifest needs OpenUPM as in the example above; `com.riseon.core` , `com.riseon.consent` and `com.riseon.serialization` are obtained from the RiseOn registry, or installed using git URL first in this order. Then *Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Ads.git?path=/Core
```

**Local directory**: `"com.riseon.ads": "file:D:/path/to/Ads/Core"` .

## Overview

- Developer uses `AdsSdk.Boot` to initialize the mediation SDK; step requires Consent, and requires RemoteConfig when installing optional packs. The step is completed when the SDK is initialized, without waiting for the ad to load; mediations initialize in parallel.
- `AdsSdk.IsReady` is true once Boot started ads; `await AdsSdk.Boot.WhenReady(token)` waits for it. The `Show...Async` calls wait by themselves and show nothing when ads did not start; `CanShow` and `CanShowCollapsible` are `false` until then; `ShowBanner` and `ShowMRec` are kept and applied at the start. `Chain()`, `CollapsibleChain()`, the native block handles, `Serves` and `SecondsSinceDisplay` throw `InvalidOperationException` before `IsReady`.
- Developers handle `Succeeded` when the SDKs have been initialized, `Degraded` has source when only part of the SDK fails, `Failed` holds the original exception when all SDKs fail, `Skipped` has a reason when consent does not allow advertising or has not configured the format, and `NotApplicable` on players other than Android/iOS. Developer uses Bootstrap's Retry to rerun the step. Pack only updates the consent of the running SDK when privacy changes, does not initialize the SDK itself.
- **Manager class**: each project has a maximum of one class `partial` that installs `IAdsManager` , the place for the game's advertising rules. The class's fields appear in the Manager section of the page; pack creates instance in `AdsSdk.Boot` and calls `Started` after mediation is ready. Without a separate class, the pack runs `DefaultAdsManager` , which rules most studio games run (see " `DefaultAdsManager` "); If the game needs another rule, then copy it into a separate class.
- **Tools for game rules**: `AdPacing` (spacing a format, field of manager), `AdCollapsiblePlan` and `AdCollapsiblePlan.Pick` (how to run collapsible, loading by weight), `AdsSdk.SetSuppressed` (block format, like when a player buys remove-ads), `AdsSdk.Launches` (how many times a game is opened on the device), `AdsSdk.SecondsSinceDisplay` (number of seconds since last format), `AdRemoteSetting<T>` (value on page, can be replaced by Remote Config key).
- **Mediation**: an advertising SDK, a pure C# class that implements the format interfaces it serves ( `IAdMediationBanner` , `IAdMediationFullScreen` , `IAdMediationNativeCollapsible` ...). Every mediation class in the project has an entry in the page's Mediations list.
- ** `AdFullScreenFormat` **: full-screen formats, same value as `AdFormat` ; The function only serves full-screen ads ( `AdChain.Then` , `AdsSdk.ShowAsync` , `AdsSdk.CanShow` , event `Displayed` ) that receives this type, so it cannot transmit the wrong banner; collapsible has its own function ( `AdsSdk.CanShowCollapsible` ...). `ToFormat()` changed to `AdFormat` ; With a `AdFormat` , `IsFullScreen()` checks if it is full-screen before the dev chooses which `AdFullScreenFormat` to use.
- **Preference list**: each format has a list of mediation ids, best first, common for Android and iOS, or separate for each platform when each platform uses a different mediation. An empty list disables that formatting. Latch order before mediation starts and holds throughout opening; Each mediation only loads formats that have its name. Mediation that is not on any list will not start. Try full-screen ads one by one and take the first mediation that has an available ad; banner, MRec and the native box get the first mediation that has been started, so mediations that do not have a platform's unit id do not appear in that platform's list.
- **Formatting settings**: how the formatting appears (banner position and style, MRec position, native close button...) set once on the page, common to both platforms; Any mediation that serves that format will follow suit. The color of native ad depends on the device's light or dark theme, there is no setting.
- **Key Remote Config**: any format that selects the Remote Config key at the end of the mediation row on its bar (see below) will read the list from that key, instead of the list on the page, before mediation starts.
- **Consent**: pack [Consent](https://github.com/riseongamestudio/Consent) runs UMP + ATT via `ConsentSdk.Boot` . The pack gives `ConsentState` to each mediation before starting, and gives it back when the player changes their selection in the privacy form.
- ** `AdChain` **: one or more full-screen ads connected together (interstitial then end card...). The black native full-screen cover is located under the ads of the chain: where the ad is not covered (rabbit ears...) and the space between the two ads is black, the game is not exposed, and the game stops until the last ad closes. Ads that the SDK reports closing via Unity's player loop (rewarded by AdMob on iOS) have no cover and no following steps. The chain has only one App Open ad with no curtain, the game is exposed around the ad; banner, MRec, and native tiles leave the screen during their display (see [Chain ](Runtime/Chain/README.md) ).
- ** `AdCollapsibleChain` **: native collapsibles connected; The first ad slides in, the last ad slides out, there's no sliding between ads. Half-screen cover, panel background color according to the device's theme, only shown below the ad, not at the end. `AdsSdk.ShowCollapsibleAsync(plan)` builds a sequence according to the steps of a plan.
- ** `NativeRectHandle` **: each place in the game that shows a native ad box calls once `AdsSdk.CreateNativeMRec(sizePx, roundCornerPx)` (a native MRec block, like an MRec place on a level) or `AdsSdk.CreateNativeInFeed(sizePx, roundCornerPx)` (a line in the list, a cell in the grid), gets a cell of that size; Each format has its own unit id and **Cache Size**. The game places cells with `SetPosition(positionPx)` (pixels, calculated from the upper left corner of the screen), turns on with `Show(onDisplayed)` , turns off with `Hide()` , removes cells with `Dispose()` . The game only turns on and off: the box that is on when there is no ad will appear as soon as there is an ad, the current box will automatically change to a new ad. `onDisplayed` until the first ad of that popup appears on the screen. The disabled cell does not keep any ads that have not appeared: that ad is returned to the inventory for another cell to use. The inventory stores the number of ads placed in the **Cache Size** box of the format on the page (common or separate inventory between formats depending on mediation, see its README), so any screen that displays multiple boxes at the same time will increase that number. Developer creates the cell after `AdsSdk.Boot` is ready.
- ** `AdsDebugger` **: debug window for test build, game opens with `AdsDebugger.Show()` from cheat menu. The window displays the device's advertising ID with a copy button, to register the device as a test device on AdMob and LevelPlay (MAX enables test ads in Mediation Debugger), and a button to open the debug tool of each running mediation (Ad Inspector, Mediation Debugger, Test Suite).
- **In Editor**: Play mode does not call the SDK for banner, MRec and full-screen ads; pack draws a fake ad stating the name of the mediation that will serve it (see below). Native still uses the mediation preview.

## Components

| Component | Purpose | Audience |
|---|---|---|
| [Chain](Runtime/Chain/README.md) | Connect full-screen and collapsible ads | Dev writes a stream that displays ads |
| [Cover](Runtime/Cover/README.md) | Shade, pause and native class order | Dev integrates or maintains native bridges |
| [Debugger](Runtime/Debugger/README.md) | Advertising ID and SDK testing tool | Dev checks ads on the device |
| [Mediations](Runtime/Mediations/README.md) | Adapter and SDK callback contracts | Dev writes adapter mediation |


### Reserving space for a banner or MRec

Add [BannerInset](Runtime/BannerInset.cs) or [MRecInset](Runtime/MRecInset.cs) to a
stretched content RectTransform under a screen-space Canvas. Keep the background
outside it. If you use a safe-area container, make it the parent. Each component
reserves its own slot height on the top or bottom edge, including corners.
A centered placement has no edge to reserve. MRec uses the placement selected
at session start. Neither component shows, hides or moves an ad.

For a custom layout, subscribe on the Unity thread to `AdsSdk.BannerInsetChanged`
or `AdsSdk.MRecInsetChanged`. The first callback immediately supplies `Position`
and `HeightPx` in Unity screen pixels, excluding safe margins. A missing or
suppressed slot reserves zero. Showing or hiding a creative does not change
the slot size. Unsubscribe when the layout is disabled.

## `AdsSdk`

| Call | Behavior |
|---|---|
| `ShowInterstitialAsync(placement)`, `ShowAppOpenAsync`, `ShowNativeInterstitialAsync`, `ShowNativeAppOpenAsync`, `ShowNativeEndCardAsync` | Show an ad of format; return `true` when ad appears. Ad native closes the **Close** of the format in the Formats section |
| `ShowNativeInterstitialAsync(close, placement)`, `ShowNativeAppOpenAsync(close, …)`, `ShowNativeEndCardAsync(close, …)` | As above, the ad closes with `close` passed in instead of **Close** on the page. |
| `ShowRewardedAsync(placement)`, `ShowRewardedInterstitialAsync` | As above, pay `true` when the player receives the reward |
| `Show(format, placement, onDisplayed)`, `Show(format, close, placement, onDisplayed)` | A full-screen ad's format is only known at runtime; return `AdChainResult` . Ad native closes according to `close` if transmitted, otherwise according to **Close** on the page; non-native format ignores `close`  |
| `CanShow(format)`, `CanShowCollapsible` | A mediation has started in the list of formats with available ads, and the format is not blocked |
| `Chain()`, `CollapsibleChain()` | Full-screen ad chain, collapsible chain (see [Chain ](Runtime/Chain/README.md) ) |
| `ShowCollapsibleAsync(onDisplayed)`, `ShowCollapsibleAsync(close, onDisplayed)` | A collapsible, close according to `close` if transmitted, otherwise according to **Close** of Native Collapsible in the Formats section. `onDisplayed` until ad appears; Return the displayed ad number |
| `ShowCollapsibleAsync(plan, onDisplayed)` | The steps of the plan are connected, each step is closed according to that step; plan `null` (like when `AdCollapsiblePlan.Pick` cannot pick up any plans) is not displayed. `onDisplayed` comes once, when the first ad appears; Return the displayed ad number |
| `HideCollapsible()` | Slide the emerging collapsible and end its chain |
| `ShowBanner()`, `HideBanner()`, `ShowMRec()`, `HideMRec()` | Banner, MRec in the selection in the Formats section; is present, it stays there until `Hide…` is called. Developer calls after AdsSdk.Boot is ready; Calling too early gives clear error |
| `CreateNativeMRec(sizePx, roundCornerPx)`, `CreateNativeInFeed(sizePx, roundCornerPx)` | For native, see `NativeRectHandle` above |
| `SetSuppressed(format, on)`, `IsSuppressed(format)` | Block or drop a format. If the full-screen format is blocked, its step will be removed from all chains, and if the format has a reward, the player will be considered to have received the reward; banner, MRec, and native tiles leave the screen, and display what the game requested upon release; The running collapsible thread is cut off and does not reappear. No save: the game resets each time it is opened from its source (IAP ownership, save), as soon as possible; can be called before pack runs |
| `Serves(format)` | The format's priority list has at least one mediation on this platform (the list on the page, then the list from the Remote Config key after Remote Config is complete); Whether mediation has started does not count. For game options, such as hiding format buttons, no media player supports them |
| `Launches` | The first time I opened this game on my computer was 1; pack counts itself |
| `SecondsSinceDisplay(format)` | Number of seconds since last format, from all strings; with Native Collapsible is the first ad word of the most recent string; `null` when it has not appeared once |
| `IsShowingFullScreen` | A full-screen ad or chain currently owns the screen. Ownership ends immediately when the chain releases it. |

| Event | When |
|---|---|
| `Paid` | Revenue per impression, from all media and formats, including `Placement` . Revenue was automatically sent to analytics when the project installed `com.riseon.analytics` and the **Link RiseOn Ads** box in the Ad Revenue line of the Standard Events table on the Analytics page was ticked (default). |
| `Displayed` | A full-screen ad appears on the screen, from every thread, with placement passed to the show |
| `CollapsibleDisplayed` | A collapsible ad slides in or replaces, from any string |
| `Loaded`, `LoadFailed` | A mediation (by id) finished loading or an ad of the format failed; `LoadFailed` passes a `ResultError` with the mediation id in `VendorDomain` and its code in `VendorCode` |
| `PlayerLeft`, `PlayerReturned` | Android and iOS report a background trip. A paired return after initialization carries elapsed seconds. Full-screen ads and the Ads debugger suppress the trip. In the Editor these events use paired Unity pauses. |
| `UnityResumed` | A paired Unity pause and resume, including interruptions that leave the application visible. Focus changes alone do not qualify. Subscribe to just one return source. |

Placement is a series of games set for the place where the ad appears (like `revive` , `level_end` ); it goes to event `Displayed` , to `AdImpression.Placement` of `Paid` , and to the SDK that receives placement when show (MAX).

## Project settings

Developer clicks **Create Ads settings** when there is no asset; Opening the page does not automatically create the file. Developer click **Open Bootstrap** to adjust Ads steps in Bootstrap. Developer sets **Debugger Order** in the dev range 20000–29999. Developer opens `AdsDebugger.Show()` from the development menu; UIDocument receives interactions before the game has an EventSystem, and keeps the game as the EventSystem owner. Debugger follows Editor or Android/iOS light/dark and has scrolling in small screens.


Dev opens with menu **RiseOn > Ads**, or Edit > Project Settings > RiseOn > Ads. This page is saved to `Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset` : toggle and select save now, save the crossword when finished typing; Ctrl+Z undo like everywhere else in Unity. The asset inspector only has a button that opens this page.

| Item | Meaning |
|---|---|
| Editor Sorting Order | Number box on the bar: general sorting order of fake ad canvases and native previews in Editor, default **30000**, get **30000–32767**. Dev places the game canvas under this number; Open the item to view each canvas. Asset values ​​that are out of range will be reported as errors in the field for developers to proactively correct |
| Manager | Project manager class: script box on the bar (read only). The class's field appears inside; If the class does not have any fields, the bar will not fold or open |
| Mediations | Advertising SDKs. Each mediation class in the project, both the pack adapter and the self-written game class, has its own folding line; The page is automatically added when the new class compiles, there is no step to add to the list. Mediation that does not use any format will not start. Alt+click opens or folds the entire branch. Inside, at the top are the mediation settings (like LevelPlay's App Key) and the SDK, the SDK part reads and writes directly to the SDK's own settings file (see README of each mediation); Below that is the **Networks** sub-section, pre-folded: the networks that the mediation SDK mediates, the adapter version of each network in the project, and installing, updating, and uninstalling the adapter in the correct way for that SDK (LevelPlay only has a button to open its Network Manager; see the Network section in the README of each adapter); At the bottom is the **Formats** sub-section of mediation, each format has a sub-item, Android and iOS unit ids are located right on the sub-item's bar; formats with additional settings (like **Cache Size** of the native AdMob format) can be folded and opened, and formats without them come first. The adapter of the pack (AdMob, MAX, LevelPlay) has a line even though it is not installed, like network in the **Networks** section: the value column records the version in the project (not installed, then **Not installed**), with a button at the end of the line. **Install** adds the adapter's package via Package Manager. Core installed from the local folder is taken from the folder with the same adapter name next to `Core` ; If that directory is missing, the line does not have **Install**, the tooltip records the missing path. When installing Core from the registry, **Install** asks for the version, lists the available registry versions, the newest first; If the list has not been read yet (reading, registry error), then **Install** directly install the latest version. If you have installed from the registry, click on the version to select a different, older version; If there is a newer version, the column says `old → new` with the **Update** button, and **Update All** on the bar updates all old adapters. List of versions read from the registry the first time the page is opened in each Editor session; Refresh button on the readback bar. **Uninstall** (when the manifest has the name adapter) asks again once, includes a list of formats using mediation, removes mediation from the list and all formats, then uninstalls the package. Unit id and set its format in the pack's assets; The SDK settings file in `Assets` remains the same, and the SDK package is only removed if the manifest does not write it directly. Installing, updating, debugging (for example, the manifest lacks the SDK's scoped registry, see the adapter's README), the Console reports `Installing … failed: …` (or `Updating` , `Uninstalling` ). From the moment you click until the Package Manager finishes, the button you just clicked rotates in place (when you hover over it, it says what's running, like **Uninstalling LevelPlay**), and all the install and uninstall buttons on the page fade out, because Package Manager resolves all packages and then Unity compiles them. |
| Formats | Each format has a sub-section, in order Banner, MRec, Interstitial, Rewarded, Rewarded Interstitial, App Open, then native formats. The item's bar is always one line: format name, split button, mediation box, then Remote Config key box. The name column is as wide as the longest format name, so all bars are straight. The mediation box records the mediations that serve the format in the order of testing, such as `AdMob → MAX` ; The narrow box does not have enough space for the name, then each name becomes the mediation icon, the arrow remains the same (mediation without an icon keeps the name, cut with "..."); If you hover over the cell, the tooltip will write correctly. Without any mediation, the box says **Off** and formatting is off. Clicking a cell opens a drop-down selection like any selection box on the page: the mediations in use have check marks, in order, and at the end of the line there is a handle; Below that are the other mediations of formatted service pages (native format refers to AdMob; App Open has AdMob, MAX; Rewarded Interstitial refers to AdMob). Clicking a line removes mediation from the format, or adds it to the end; Drag a line with a check mark up and down to change the order, the other lines move out to make room. Drop-down opens until you press exit or Esc; Each change is a Ctrl+Z step, and the asset file is only written to disk once when the drop-down closes. Split button (before the mediation box) for the format that each platform uses different mediation: click the box into two boxes on the same line, the box after the Android icon and the box after the Apple and iOS icons starting with the existing list; Once separated, the button is a chain icon: click to combine, keeping the Android list. The part behind the button is divided into three equal parts for the Android box, iOS box and key box, excluding icons and spaces; If not separated, the mediation box takes the position of those two boxes along with the icon and the space between them, so the key box stands in the same column in every bar and all three expand according to the window. The key box at the bottom of the bar selects a string key of `com.riseon.remoteconfig` for the mediation list (declare the key on page **RiseOn > Remote Config**), **No Remote Key** means the key is not used; If the project does not have that package, the box will be dimmed and write **No Remote Config**. One key for both platforms; If you want a value for each platform, set the condition according to the platform on the console. Values ​​are comma-separated mediation ids, best first, for example `max,admob` ; `off` format off; If the value is empty, use the list on the bar. Id not in Mediations is dropped, with warning in Console; If any id is left out, format it off, like `off` . If there is at least one key selection format, mediation will start after Remote Config finishes opening the game, according to the value it has at that time. Format has a way to adjust the foldable and pre-folded items with native format; Inside is that way, any mediation that serves the format follows, common to both platforms: Banner has **Position** (four corners, top middle, bottom middle, center of safe area) and **Adaptive** (on, it's full screen width, height according to the network's adaptive banner; off, it's 320×50); MRec has **Position**; Native Interstitial, Native App Open, Native End Card has **Close** (number of seconds to wait, next to the close button, clock position, clicking close will open the ad); Native Collapsible has **Height Ratio** (the height of the panel screen, from the bottom) and **Close**. **Close** is the way to close when the call does not pass its own `close` (see `AdsSdk` ). If there is nothing to adjust the format, the item only has bars. Ad native color depends on the device's light or dark theme. |

The page turns red and the build stops when:

| Case | Developer action |
|---|---|
| Asset is outside the Resources folder | Click **Move it** |
| There is more than one class that implements `IAdsManager`  | Keep a layer |
| The manager class does not have an empty constructor | Add empty constructor |
| The manager class in the assembly only allows Editor: Play mode to run, the build does not | Convert class to assembly runtime |
| Settings do not keep the class manager, usually when the class is created when the script is having compile errors | Click **Take it** |
| The class that the settings holds (mediation, or old manager) has been renamed or deleted | Click **Clear it** |
| Two mediations with the same id, usually by merging the settings file | Click **Remove extras** |
| The Remote Config key of a format is no longer the string key of the Remote Config (deleted or changed); Its box says **Missing** | Select another key or **No Remote Key** |
| The Remote Config key of a field `AdRemoteSetting` in the manager class (First After, Min Interval of `AdPacing` , Weight of plan...) is no longer the same type key in Remote Config (deleted or changed type); Its box says **Missing** | Select another key or **No Remote Key** |

If there is no separate class to install `IAdsManager` , the top of the page has an information box: package runs `DefaultAdsManager` . The Manager bar has a **Create Own** button to the right of the script box (see " `DefaultAdsManager` "). This box is not an error, the build does not stop and does not print a warning because of it.

### Unit test of the network

Any network that announces unit testing (currently AdMob), each of its unit id boxes has a **Test** button on the right, separately for Android and for iOS. When the button is turned on, the platform takes test ads from the network's test unit for the correct format; The entered id remains in the cell and is reused when the button is turned off. MAX and LevelPlay do not publish unit tests: use real units and register the machine as a test device (see [Debugger ](Runtime/Debugger/README.md) ).

For any box with Test turned on, the page shows a yellow message and when the Console builds, a warning is printed, with the name of each box and the platform. That build has no revenue from these cells, so turn off the button before building the store version. Mediation writes the unit test declaration using `[AdUnitTest(android, ios)]` on field `AdUnitId` .

## Manager class

The game's advertising rules (when to show, spacing, remove-ads, end card...) are in the game's manager class, called `AdsSdk` below. The class is `partial` , self-declared `: IAdsManager` (not through another interface), not abstract, not generic, not nested in another class; Each project has a maximum of one such class. If there are no classes, the pack runs `DefaultAdsManager` .

The package's source generator generates additional classes at compile time, but does not output a file:

-  `sealed` , so that no class inherits it as a second manager.
-  `Ins` : instance pack is running. Read before AdsSdk.Boot creates a manager, or when the pack cannot run any manager (Console has a reason), then throw `InvalidOperationException` .
-  `[Serializable]` , if the class has not attached itself.
- The command registers with pack, so that IL2CPP does not cut the layer.

Compile reports an error when:

| Code | Case |
|---|---|
| `RISEONADS001` | The class is not `partial` , generic or nested within another class |
| `RISEONADS003` | There is more than one class that implements `IAdsManager`  |
| `RISEONADS004` | A legacy interface `IAdsManager`  |
| `RISEONADS005` | The abstract class installs `IAdsManager` : the package creates its own manager so it cannot create an abstract class |
| `RISEONADS006` | The game already has its own class but the code still calls `DefaultAdsManager` , which at that time did not run. Indicators in the assembly show the game's layers; see [DefaultAdsManager ](#defaultadsmanager)  |

 `IAdsManager` has a member, `protected internal` , so the class explicitly sets it ( `void IAdsManager.Started()` ) and only pack can call it:

| Member | When |
|---|---|
| `Started()` | Once, when the first scene has loaded: where the manager registers the event of `AdsSdk` and shows what the game shows from the beginning, like the banner |

In the Editor, each full-screen ad chain holds independent `IGameplayPauseHandler.EditorPause()` and `IAudioPauseHandler.EditorPause()` handles from `com.riseon.core.pause`. Handles last through every step and are disposed on Unity's main thread after close, SDK failure, or host disposal. Other owners' pause handles remain effective after the ad ends. Outside the Editor these two calls return inert handles; Android/iOS native covers keep their existing platform pause behavior. Games that previously customized `IEditorPauseHandler` should migrate gameplay/audio behavior to the respective `RiseOn.Core.Pause` handler seams; Ads no longer invokes the legacy handler. Do not implement a second audio handler when `com.riseon.audio` already supplies one.

The class field appears in the Manager section of the page and is stored in the pack's assets. Fields of type `AdRemoteSetting<float>` or `AdRemoteSetting<bool>` , including within `AdPacing` and `AdCollapsiblePlan` , have a Remote Config key check box at the end of the line. If the project does not have `com.riseon.remoteconfig` , the box will be dimmed, it will say **No Remote Config**, and when run, `Value` will be the value on the page. If you have that package, **No Remote Key** means using the value on the page; Select a key of the same type (float for number, bool for on/off), then when running `Value` is the value of the key, the value box on the page is dimmed; before Remote Config is completed is the default value declared on the Remote Config page.

| Tools | Behavior |
|---|---|
| `AdPacing` | The field is spaced in a format, the page draws each `AdPacing` item with its label (field name, or key name when it is the value of a `EnumMap` ): **First After (s)** (number of seconds from opening the game to the first appearance), **Min Interval (s)** (number of seconds since the last appearance), **After Rewarded (s)** (number of seconds from the first appearance of a Rewarded ad), each cell has a key Remote Config. `Allows(format)` is correct when all three are passed; it counts from `AdsSdk.SecondsSinceDisplay` , does not hold its own state. Two formats filled at the same time (interstitial and native interstitial in the same location) share the same `AdPacing` through `Allows(format, sharing)` , counting from the most recent appearance of either one |
| `AdCollapsiblePlan` | A collapsible way to run: name, **Weight** (with Remote Config key) and **Close** of each ad in the chain. Attach `[SectionList]` to the plan array, the page draws each plan with a fold-out line, name box and Weight on the bar. `AdCollapsiblePlan.Pick(plans)` picks a plan with steps, the plan's chance is equal to weight divided by total weight; If no plan has steps and weights greater than 0, return `null`  |
| `AdsSdk.SetSuppressed(format, on)` | Block formats, as all formats removed by the remove-ads package (see `AdsSdk` ) |
| `AdsSdk.Launches`, `AdsSdk.SecondsSinceDisplay(format)` | The last time you opened the game, the number of seconds since the last format appeared |

## `DefaultAdsManager`

Dev has not yet written his own manager using `DefaultAdsManager.Ins` and editing the rules in the Manager section. The developer needs to change the rule, click **Create Own** to the right of the script box on the Manager bar, select where to save the runtime script. Pack creates a copy of `DefaultAdsManager` with the class name according to the file name and root namespace of the project if any. When the new class compiles, the pack transfers the values ​​set in the Manager section to the field of the same name and then runs that class.

Dev automatically updates all callers of `DefaultAdsManager` to the new class, in `Assets` , embedded packages and other assemblies. The console records the newly created manager path and prompts to update the caller; Create Own only writes the selected file manager. The caller also uses `DefaultAdsManager` and receives `RISEONADS006` if the assembly sees the new manager class. Caller does not see a new class that can be compiled but `DefaultAdsManager.Ins` throws `InvalidOperationException` at runtime; The dev must fix both that caller and the reference assembly.

Dev chooses a valid class name and root namespace. Pack reports the reason and does not create the file when the name is invalid, the save location belongs to an assembly that has been removed from the build (like the `Editor` folder), or the save assembly sees the same type as the class to create. Dev fixes the reference error reported by the compiler when:

- The manager's assembly lacks references that the copied code uses: `RiseOn.Ads` , `RiseOn.Core` , `RiseOn.Serialization` , `UniTask` , and Odin ( `Sirenix.OdinInspector.Attributes.dll` , handwritten with Override References enabled).
- The caller's assembly cannot reference the assembly containing the manager. The dev has a caller in the asmdef so the manager should be saved in the asmdef so that the caller can reference it; asmdef cannot reference `Assembly-CSharp` of a script outside of asmdef.

Rules for entering `DefaultAdsManager` according to one criterion: the majority of the studio's games have it, or the SDK developer recommends it. Where games only differ in numbers is a field on the page, not a branch of code. The rules that a game has (level ad counter, separate analytics event, temporary no-ads...) are in the game's code, listening to the events of `AdsSdk` and `DefaultAdsManager` .

Fields on the page and default values, in order on the page: rules apply to multiple formats first, apply to more formats as they go up (Remove Ads, Pacing); then the separate section for each format, named after that format, in the order of `AdFormat` (Banner; Interstitial for Interstitial and Native Interstitial; App Open for App Open and Native App Open, ad when returning to the game; Collapsible Plans; End Card):

| Field | Default | Source |
|---|---|---|
| Remove Ads | Each format is one tick box; tick all formats except Rewarded, Rewarded Interstitial | The remove-ads package usually only removes ads that players do not choose to see; Format with rewards is blocked, players receive rewards without advertising |
| Pacing | One item for each ad time: Interstitial and Native Interstitial are in the same item, Rewarded Interstitial, App Open and Native App Open are in the same item, Native Collapsible, Native End Card. Two formats sharing the same item are counted from the last time one of them appeared | Two formats fill at the same time (interstitial of network or native in the same break in the middle of the screen, open app of network or native when returning), the game shows one or the other, so two separate clocks will show both; Studio preset separates two interstitials from one clock. Rewarded is viewed by the player themselves, so there is no spacing |
| Pacing: Interstitial, Native Interstitial | First After 45, Min Interval 25 | The studio's popular Remote Config preset |
| Pacing: Native Collapsible | 0, 15 | As above |
| Pacing: Rewarded Interstitial; App Open, Native App Open; Native End Card | 0, 0 | None of the studio's games separate these formats; 0 is no spacing |
| Pacing: After Rewarded | 0 | Preset studio does not wait further after reward; The dev sets the waiting period to match the game's rhythm |
| Banner: Auto Show | Turn on | Banners of game studios appear from the beginning of the game; If the game needs to hide the banner on some levels, then turn off this box and call yourself `ShowBanner` , `HideBanner`  |
| Interstitial: From Level | 1 | Studio preset shows interstitial from first level; dev increases the threshold if instructions need to be protected. Only applies to calls that transmit `level`  |
| App Open: Format | Native App Open, else App Open | Preset studio prioritizes native app open ad on Remote Config |
| App Open: From Launch | 1 | Preset studio shows the app opening ad from the first opening; dev increases the threshold if needed |
| App Open: On Launch | Turn on | Most of the studio's games show app open ads on the waiting scene when opening the game; Google [such ](https://developers.google.com/admob/android/app-open#cold_starts_and_loading_screens) instructions for cold start |
| App Open: Include Unity Pauses | Off | Off uses background and return on Android and iOS. On uses Unity pause and resume, including pauses caused by another screen. Neither mode counts focus changes alone. |
| App Open: After Away (s) | 0 | Minimum seconds in the background, or paused when Include Unity Pauses is on. On Launch is independent. |
| Collapsible Plans | **Plain** (weight 0.6: one ad, close button after 3 seconds on random edge), **Chained** (weight 0.3: two ads, close right then left), **Redirect** (weight 0.1: one ad, click close then open ad) | Three plans and scales in the studio's Remote Config preset |
| End Card: After Interstitial, After Rewarded | Turn on | Most of the studio's games currently end card after interstitial and rewarded |
| End Card: After Native Interstitial | Turn off | As above |

If you want to completely turn off a format via Remote Config (like games that are turning native app open or collapsible with a bool key), set the Remote Config key to the mediation list of that format in the Formats section and give the value `off` .

**App Open › Format** select **Native App Open, else App Open** (native app opens ad when it's ready, otherwise app opens ad), **App Open**, **Native App Open** or **None** (not shown). **On Launch** is enabled, the ad will also appear when opening the game, overlaying the first scene, when the ad finishes loading before the game leaves that scene; If the ad loads later, wait until you come back later. The game only has one scene, so it turns off, because there's nothing to end the wait. The first time I open it there is location `launch` , when I return it has `return` .

The end card follows another ad according to its own spacing: before it arrives, the end card step is skipped, the previous ad still appears. If the previous ad doesn't show up (blocked, not spaced yet), the end card won't show up either.

| Call | Behavior |
|---|---|
| `ShowInterstitialAsync(placement, level)`, `ShowNativeInterstitialAsync` | Currently the format is not blocked, spacing is allowed, and `level` (if transmitted) has reached From Level; add end card according to End Card section; return `true` when displayed |
| `CanShowInterstitial(level)`, `CanShowNativeInterstitial(level)` | Spacing and From Level are allowed, and ads are available |
| `ShowRewardedAsync(placement)`, `ShowRewardedInterstitialAsync` | As above, pay `true` when the player receives the reward; If the format is blocked, the reward will be given, the ad will not appear |
| `CanShowRewarded`, `CanShowRewardedInterstitial` | There are ads available (Rewarded Interstitial, spacing must also be allowed), or the format is blocked, then the reward does not need ads. Used to turn on the ad viewing button |
| `ShowAsync(format, placement, level)`, `Allows(format, level)` | The general path of the above functions, the format is only known at runtime; `Allows` is the spacing of the format, and From Level with interstitial |
| `Opportunity` | Event `(format, placement)` when the rule for once appears passes (not blocked, spaced and From Level allowed), even when there is no ad available: when counted by analytics as an opportunity to show an ad, like the "interstitial triggered" event of games |
| `SetAdsRemoved(removed)`, `AdsRemoved` | Block or drop the formats of the Remove Ads section. Call by ownership of the remove-ads package ( `IapSdk.Owns` at the start, then `IapSdk.OwnershipChanged` of `com.riseon.iap` ), and when the game's temporary no-ads expires. `Owns` is `false` until the store responds, so in the meantime the banner automatically appears and the ad when opening the game is still visible to the person who bought it. If you want to avoid the game, turn off **Banner: Auto Show** and **App Open: On Launch** in Manager, wait for `IapSdk.Boot.WhenReady()` , then read remove-ads ownership via `IapSdk.Owns` , then call `ShowBanner` yourself; When opening the game, the admin waits for `AdsSdk.Boot.WhenReady()` and until `ReturnFormat` is different from `null` (admin already loaded), then calls `ShowReturnAdAsync("launch")` , because when there is no ad available, it returns `false` without showing anything. |
| `AdsOff` | Tester's switch: when turned on, no format appears, if a format has a reward, it will be rewarded; If turned off, Remove Ads remains as set. The two decide to block at the same place, so neither one can unblock the other |
| `PlannedLeave` (`RiseOn.Core`) | Payment sheets, sign-in, consent and permission prompts of the RiseOn packs never cause an App Open ad. For a screen your game opens itself, call `PlannedLeave.Next()` right before `Application.OpenURL`, or hold `using var leave = PlannedLeave.Begin();` while a third-party SDK shows its own screen. |
| `ReturnFormat`, `ShowReturnAdAsync(placement)` | Format the ad when you return will appear at this time, and show it, allowing the game to automatically display that ad, for example on your loading screen. `ReturnFormat` is `null` when Format is **None**, not yet From Launch, format is blocked (Remove Ads, `AdsOff` ), App Open spacing is not allowed, or there are no ads available |
| `ShowCollapsibleAsync(onDisplayed)` | Does not appear when collapsible is blocked or Native Collapsible spacing is not allowed; Otherwise, pick a plan according to weight and show its steps one after another. If no plan can be drawn (empty list, or no plan with both steps and weight above 0), a collapsible will appear closed according to **Close** of Native Collapsible in the Formats section. Return the displayed ad number |
| `CanShowCollapsible` | Spacing is allowed and advertising is available |
| `ShowBanner()`, `HideBanner()` | As of `AdsSdk`  |

If IAP initialization fails or is not completed, the developer investigates the cause according to the IAP contract and holds the readiness step; Only enable ads after ownership results have been obtained.

## In the Editor

Play mode does not call the SDK for banners, MRec, and full-screen ads. If the priority list separates the platform, the Editor will use the list of the currently selected build target (iOS, or Android for all other targets); The unit id is used for Android, the empty Android box is for iOS. Mediation is listed in the priority lists as starting without an SDK and has ads available for those formats; If mediation includes native, the fake ad is available after its SDK has finished initializing for native, and is not available if that initialization fails. The pack draws a fake ad with the name of the mediation being served, with the same layout as the native ad of the AdMob.Native pack:

- Interstitial: covers the entire screen on the face of the theme, such as full-screen ads of networks (full-screen image, logo, name, advertiser, description, Install pill-shaped button at the bottom, Ad and AdChoices badges on the corner of the image), round button in the upper right corner.
- Rewarded and rewarded interstitial: app page (icon, name, score, category, video, Install button at the bottom) with the label "Reward in N seconds" in the upper right corner. The video has a stop button and a speaker button (white mark) in a 72×40 point rectangular box covered with 30% black, close to the bottom left corner, like the player of the video ad. Two buttons can be pressed: the stop button stops the reward counter and changes it to a run sign, press it again to continue counting; The speaker button switches between speaker sign and mute sign (fake ad has no sound). Badge Ad and AdChoices are close to the two upper corners. For vertical screens, the video strip is as high as the empty page. The area where the video is not covered is a blurred version of the video, concentric with the video, not darkened; On a horizontal screen, the blurred image runs from the left edge of the screen to the right edge of the video, reaching the full height of the screen. After 5 seconds, the label changes to "Reward granted", the end card appears and the ad can close; If you pay, you will receive a reward. The end card standing on the page is slightly blurred (the page image is still recognizable) and covered with 60% black (the page has about 40% brightness), like Google's end card; Ad badge in the upper left corner of the end card, just far back from the rounded corner.
- App open: top bar has icon and game name, spinner for the first 2 seconds then "Continue to app"; Click the bar to close. Below the bar is a cornered card (same content as interstitial) in the middle of the screen, the game darkens behind.
- Banner 320×50 points (Adaptive is as wide as the safe area, tall according to the anchored adaptive banner height table of the Google Mobile Ads SDK for that width, between 50 and 90 points and no more than 15% of the screen height) and MRec 300×250 points, each in the selection in the Formats section; Two in the same place overlap each other, like on a machine. MRec has Ad and AdChoices badges on the top two corners of the image, the advertiser line is aligned with the headline; The banner does not have an image, so the Ad badge stands in front of the advertiser line.

The blurred copy of the creative in the fake ad is the same as on the computer: the fake creative (gradient, light disk, text) is drawn small to 48px long side then box-blur 3 times with a radius of 2px, so you can see the color and blurred image of the creative, at the same brightness as the creative.

Badge Ad and AdChoices of all fake ads according to the selected build target: Android is square, iOS is rounded, like real ads on each platform.

Editor's theme (light/dark) chooses the color for all fake ads. Dimensions calculated as on the phone are 360 ​​points wide. Horizontal game view is interstitial and the open app card puts images on the left, text on the right, and rewarded puts videos on the left, app page on the right. Interstitial text and buttons are no more than 560 points wide, app open tags are no more than 440 points wide (760 points horizontal), so on the tablet they stand in the middle instead of stretching all the way across. The Install button opens the mediation page serving the ad (AdMob, MAX, LevelPlay), just like a real ad opens the advertiser's page; ad is still on the screen. Native still uses the mediation preview, so mediation serving native still bootstraps the SDK for native formats.

Dev places the game canvas under **Editor Sorting Order**. Screen Space Overlay canvases of fake ads use this number directly, default **30000**, in the OS range **30000–32767**:

| Canvas | Sorting order |
|---|---|
| Banner, MRec, unmarked view | Editor Sorting Order |
| Native in-feed, native MRec | Editor Sorting Order |
| Half-screen cover | Editor Sorting Order |
| Collapsible | Editor Sorting Order |
| Full-screen cover | Editor Sorting Order |
| Ad full-screen | Editor Sorting Order |

Dev uses `AdsEditorLayers` to get the number for each canvas; layers have the same number, `AdsEditorLayers.Step` equals **0**, so do not place the game canvas between ad layers. The AdMob adapter assigns the corresponding number to the native preview; Native private use also defaults to **30000**. Debugger uses **Debugger Order**, default **25000**, below ad canvases. By default, ad preview is under Consent box **31000** and fake store IAP **32000**; The dev considers the order himself when choosing another number. Old assets with out-of-range numbers keep the data intact and report errors; dev edited **Editor Sorting Order** on the Ads page, there is no step to manually move the game canvas.

Dev uses fake ads to check game flow; native AdMob has its own preview of `com.riseon.ads.admob.native` . Players on the Android/iOS build receive the SDK or native interface, so fake images that are not certified by the creative network will be sent. In the preview, creative and information are in the safe area, the background/blur covers the outside; Text, close button, clock and AdChoices hold space according to the current form. Banner adaptive uses safe area width, 50–90pt height and no more than 15% of height; MRec only has one Ad badge.

## Other platforms

Dev builds for desktop or WebGL still retain Ads packages and do not need to enter mobile advertising IDs. Ads Core logs an error when initializing on an unsupported player and then ending initialization without running mediation or the SDK; The game does not accept advertising. Dev checks the ad flow and interface in Play mode of Unity Editor using [preview ](#in-the-editor) . Dev plays real ads, choose Android or iOS.

## Quick start

The game does not have its own manager class running `DefaultAdsManager` , the rules can be adjusted in the Manager section of the page:

```csharp
using RiseOn.Ads;
using RiseOn.Iap;

// When opening the game, and every time the ownership of the remove-ads package changes
DefaultAdsManager.Ins.SetAdsRemoved(IapSdk.Owns(IapProductId.NoAds));
IapSdk.OwnershipChanged += (product, owned) => {
    if (product is IapProductId.NoAds) DefaultAdsManager.Ins.SetAdsRemoved(owned);
};

// End of level: interstitial according to spacing and From Level, end card according to End Card section
await DefaultAdsManager.Ins.ShowInterstitialAsync("level_end", level);

// Ad viewing button revived
reviveButton.interactable = DefaultAdsManager.Ins.CanShowRewarded;
var rewarded = await DefaultAdsManager.Ins.ShowRewardedAsync("revive");
```

The game has its own manager layer, writing its own rules, for example interstitial only from level 3, spacing adjusted on the page:

```csharp
using Cysharp.Threading.Tasks;
using RiseOn.Ads;
using Sirenix.OdinInspector;
using UnityEngine;

public partial class AdsManager : IAdsManager {
    [SerializeField, LabelText("Interstitial Pacing")]
    private AdPacing interstitialPacing = new(45, 25);

    public async UniTask<bool> ShowInterstitialAsync(string placement) {
        if (Save.Level < 3 || !interstitialPacing.Allows(AdFullScreenFormat.Interstitial)) return false;

        return await AdsSdk.ShowInterstitialAsync(placement);
    }

    void IAdsManager.Started() { }
}

// The remove-ads package blocks interstitial and banners, according to the ownership reported by com.riseon.iap
// (using RiseOn.Iap;)
void ApplyAdsRemoved(bool removed) {
    AdsSdk.SetSuppressed(AdFormat.Interstitial, removed);
    AdsSdk.SetSuppressed(AdFormat.Banner, removed);
}

ApplyAdsRemoved(IapSdk.Owns(IapProductId.NoAds));
IapSdk.OwnershipChanged += (product, owned) => {
    if (product is IapProductId.NoAds) ApplyAdsRemoved(owned);
};

// Elsewhere in the game
var shown    = await AdsManager.Ins.ShowInterstitialAsync("level_end");
var rewarded = await AdsSdk.ShowRewardedAsync("revive");
```

## Consent of the SDK

App id AdMob, request for tracking (ATT) and turning off consent flow separately for each SDK managed by package `com.riseon.consent` : **RiseOn > Consent** page lists errors with a fix button, and the build stops when there are still errors. See the README of that pack, section "When building".

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

Dev configures on/off, blocking/background, predecessor, weight, text, error action and slow threshold in **Project Settings > RiseOn > Bootstrap**, per profile. Pack only declares `CreateDefaults()` and required dependencies; Business settings still belong to this pack.

Auto defaults to triggering a one-time boot from the first scene (unassigned scene uses Default). Dev wants to proactively turn off Auto and call `BootstrapSdk.Start(BootProfiles.Gameplay)` after Apply profile keys; The function returns the same `BootRun` when called back with the profile. Dev `await BootstrapSdk.WhenReady()` to wait for the blocking step or call `WhenReady()` on the pack's corresponding BootStep to read the step results. Wait before activation or disabled step gives clear error; Other profiles after activation are rejected. Dev reads Snapshot/Report to see background steps.

## License

MIT; see [LICENSE.md](LICENSE.md).
