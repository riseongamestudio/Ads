# RiseOn.Ads

You set up ads in Project Settings > RiseOn > Ads, and Bootstrap runs `AdsSdk.Boot` after `ConsentSdk.Boot`; by default this step runs in the background. Your game's rules (remove-ads, spacing, showing an ad when the player returns) go in an `IAdsManager` class. A project without its own manager uses `DefaultAdsManager`.

Package `com.riseon.ads`, namespace `RiseOn.Ads`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Components](#components)
- [AdsSdk](#adssdk)
- [Project settings](#project-settings)
  - [Test ad units](#test-ad-units)
- [Manager class](#manager-class)
- [DefaultAdsManager](#defaultadsmanager)
- [In the Editor](#in-the-editor)
- [Other platforms](#other-platforms)
- [Quick start](#quick-start)
- [SDK consent](#sdk-consent)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.riseon.consent` | Automatic, RiseOn registry | UMP and ATT that mediation waits for |
| `com.riseon.core` | Automatic, RiseOn registry | Settings pages and shared utilities |
| `com.riseon.platform` | Automatic, RiseOn registry | Tells when the player really left the game |
| `com.riseon.serialization` | Automatic, RiseOn registry | Format and mediation settings |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.riseon.bootstrap` | Automatic, RiseOn registry | Initializes ads through `AdsSdk.Boot` |
| `com.unity.ugui` | Automatic, built into Unity | Layout previews and safe-area helpers |
| `com.unity.nuget.newtonsoft-json` | Automatic, Unity registry | CLI action input |
| `com.unity.modules.uielements` | Automatic, built into Unity | Ad debugger |
| `com.unity.modules.screencapture` | Automatic, built into Unity | Mock ad background in the Editor |
| `com.unity.modules.audio` | Automatic, built into Unity | Sound of the mock ad |
| `com.unity.modules.androidjni` | Automatic, built into Unity | Android bridge |
| `com.unity.modules.jsonserialize` | Automatic, built into Unity | Copies settings |
| `com.unity.modules.imgui` | Automatic, built into Unity | Editor settings pages |
| `com.riseon.core.pause` | Automatic, RiseOn registry | Pauses the game while an ad shows |
| At least one adapter: `com.riseon.ads.admob`, `com.riseon.ads.max` or `com.riseon.ads.levelplay` | Add it yourself, RiseOn registry | Shows real ads |
| `com.riseon.remoteconfig` | Optional, add it yourself | Remote Config key boxes in the Formats section and in the manager class. Without it they are dim and say **No Remote Config** |

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.ads": "14.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Ads.git?path=/Core`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.ads": "file:D:/path/to/Ads/Core"`. Keep the registries above: the dependencies come from them.

Each adapter needs the registry of its SDK. Copy the block from the adapter's README.

## Overview

- `AdsSdk.Boot` initializes the mediation SDKs. It requires Consent, and waits for Remote Config when that pack is installed. It completes once the SDKs are initialized, without waiting for ads to load; mediations initialize in parallel.
- `AdsSdk.IsReady` is true once Boot has started ads; `await AdsSdk.Boot.WhenReady(token)` waits for Boot to finish. Until then, `Show...Async` calls and chains show nothing, as when no ad is loaded; `CanShow`, `CanShowCollapsible` and `Serves` are `false` and `SecondsSinceDisplay` is `null`; `ShowBanner` and `ShowMRec` are remembered and applied at the start; creating a native slot throws `InvalidOperationException`.
- Boot results: `Succeeded` when the SDKs are initialized, `Degraded` when some of them fail (it names them), `Failed` with the original exception when all fail, `Skipped` with a reason when consent does not allow ads or no format has a mediation, and `NotApplicable` on platforms other than Android and iOS. **On failure** in the Ads step in **Project Settings > RiseOn > Bootstrap** decides what happens next: by default the player is asked to try again and, from the third failure, may continue without ads. Without internet the step fails and the popup offers only **Retry**, so nobody plays without ads by going offline. When privacy choices change, the pack only updates the consent of the running SDKs; it does not initialize them.
- **Manager class**: a project has at most one `partial` class implementing `IAdsManager`, where your game's ad rules live. Its fields appear in the Manager section of the page. The pack creates the instance in `AdsSdk.Boot` and calls `Started` once mediation is ready. Without your own class the pack runs `DefaultAdsManager`, with the rules most of the studio's games use (see [DefaultAdsManager](#defaultadsmanager)); if your game needs another rule, copy it into your own class.
- **Tools for your rules**: `AdPacing` (spacing of a format, a field of the manager), `AdCollapsiblePlan` and `AdCollapsiblePlan.Pick` (ways to run the collapsible, picked by weight), `AdsSdk.SetSuppressed` (blocks a format, for example when the player buys remove-ads), `AdsSdk.Launches` (number of launches on this device), `AdsSdk.SecondsSinceDisplay` (seconds since a format last showed), `AdRemoteSetting<T>` (a value set on the page that a Remote Config key can replace).
- **Mediation**: one advertising SDK, a plain C# class implementing the format interfaces it serves (`IAdMediationBanner`, `IAdMediationFullScreen`, `IAdMediationNativeCollapsible` ...). Every mediation class in the project has an entry in the page's Mediations list.
- **`AdFullScreenFormat`**: the full-screen formats, with the same values as `AdFormat`. The methods that only take full-screen ads (`AdChain.Then`, `AdsSdk.ShowAsync`, `AdsSdk.CanShow`, the `Displayed` event) use this type, so you cannot pass a banner by mistake; the collapsible has its own methods (`AdsSdk.CanShowCollapsible` ...). `ToFormat()` converts to `AdFormat`; for an `AdFormat`, `IsFullScreen()` tells you whether it is full-screen before you pick the matching `AdFullScreenFormat`.
- **Priority list**: each format has a list of mediation ids, best first, shared by Android and iOS, or one per platform when the platforms use different mediations. An empty list turns the format off. The lists are fixed before mediation starts and stay for the whole app session. Each mediation loads only the formats whose list names it, and a mediation on no list does not start. Full-screen ads go to the first mediation that has an ad ready; banner, MRec and native slots go to the first mediation that has started, so do not list a mediation on a platform where it has no unit id.
- **Format settings**: how a format looks (banner position and style, MRec position, native close button ...) is set once on the page, for both platforms, and every mediation serving it follows. The color of native ads follows the device's light or dark theme; there is no setting.
- **Remote Config key**: a format with a Remote Config key selected on its bar (see below) reads its list from that key, not from the page, before mediation starts. If Remote Config does not load, ads start with the page's list.
- **Consent**: the [Consent](https://github.com/riseongamestudio/Consent) pack runs UMP and ATT through `ConsentSdk.Boot`. The Ads pack gives `ConsentState` to each mediation before it starts, and again when the player changes their choice in the privacy form.
- **`AdChain`**: one or more full-screen ads in a row (an interstitial, then an end card ...). A black native cover lies under the chain's ads: where an ad does not cover the screen (for example a notch) and between two ads you see black, never the game, and the game is stopped until the last ad closes. Ads whose SDK reports the close through Unity's player loop (rewarded by AdMob on iOS) have no cover and no following steps. A chain with a single App Open ad also has no cover, so the game shows around the ad; banner, MRec and native slots leave the screen while it shows (see [Chain](Runtime/Chain/README.md)).
- **`AdCollapsibleChain`**: native collapsibles in a row. The first ad slides in, the last slides out, with no sliding between them. A half-screen cover, colored by the device theme, shows below an ad only while another ad will replace it. `AdsSdk.ShowCollapsibleAsync(plan)` builds a chain from the steps of a plan.
- **`NativeRectHandle`**: for each place in your game that shows a native ad, call `AdsSdk.CreateNativeMRec(sizePx)` (a native MRec block, such as an MRec spot on a level screen) or `AdsSdk.CreateNativeInFeed(sizePx)` (a row in a list or a tile in a grid) once, to get a slot of that size. Each format has its own unit id and **Cache Size**. Place the slot with `SetPosition(positionPx)` (pixels from the top left corner of the screen), turn it on with `Show(onDisplayed)`, off with `Hide()`, and delete it with `Dispose()`. You only turn it on and off: a slot that is on without an ad shows one as soon as there is one, and a shown ad is replaced automatically. `onDisplayed` is called once the first ad appears. A hidden slot holds no ad that has not appeared: that ad goes back to the pool for another slot. The pool holds as many ads as the format's **Cache Size** on the page (shared or per format depending on the mediation, see its README), so raise it for screens that show several slots at once. Create slots after `AdsSdk.Boot` is ready.
- **`AdsDebugger`**: a debug window for test builds; open it with `AdsDebugger.Show()` from your cheat menu. It shows the device's advertising ID with a copy button, to register the device as a test device on AdMob and LevelPlay (for MAX, turn on test ads in Mediation Debugger), and a button for the debug tool of each running mediation (Ad Inspector, Mediation Debugger, Test Suite).
- **In the Editor**: Play mode does not call the SDKs for banner, MRec and full-screen ads; the pack draws a fake ad with the name of the mediation that would serve it (see below). Native formats still use the mediation's preview.

## Components

| Component | Purpose | Audience |
|---|---|---|
| [Chain](Runtime/Chain/README.md) | Chains full-screen and collapsible ads | Developers writing the code that shows ads |
| [Cover](Runtime/Cover/README.md) | Cover, pause and native layer order | Developers who integrate or maintain the native bridges |
| [Debugger](Runtime/Debugger/README.md) | Advertising ID and SDK test tools | Developers checking ads on a device |
| [Mediations](Runtime/Mediations/README.md) | Adapter and SDK callback contracts | Developers writing a mediation adapter |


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
| `ShowInterstitialAsync(placement)`, `ShowAppOpenAsync`, `ShowNativeInterstitialAsync`, `ShowNativeAppOpenAsync`, `ShowNativeEndCardAsync` | Shows an ad of the format; returns `true` when it appears. A native ad closes as the format's **Close** in the Formats section says |
| `ShowNativeInterstitialAsync(close, placement)`, `ShowNativeAppOpenAsync(close, …)`, `ShowNativeEndCardAsync(close, …)` | Same, but the ad closes as the `close` you pass says, not the page's **Close** |
| `ShowInterstitialAsync(notice, placement)`, `ShowNativeInterstitialAsync(notice, …)`, `ShowRewardedInterstitialAsync(notice, …)` | Same as without `notice`, after a popup that announces the ad (see [Ad break](#ad-break)) |
| `ShowRewardedAsync(placement)`, `ShowRewardedInterstitialAsync` | Same, but returns `true` when the player earns the reward |
| `ShowAsync(format, placement, onDisplayed)`, `ShowAsync(format, close, placement, onDisplayed)` | For a full-screen format only known at runtime; returns `AdChainResult`. A native ad closes as `close` says if you pass it, else as **Close** on the page; non-native formats ignore `close` |
| `CanShow(format)`, `CanShowCollapsible` | A started mediation in the format's list has an ad ready, and the format is not blocked |
| `Chain()`, `CollapsibleChain()` | A chain of full-screen ads, or of collapsibles (see [Chain](Runtime/Chain/README.md)) |
| `ShowCollapsibleAsync(onDisplayed)`, `ShowCollapsibleAsync(close, onDisplayed)` | One collapsible, closing as `close` says if you pass it, else as **Close** of Native Collapsible in the Formats section. `onDisplayed` is called when the ad appears. Returns the number of ads shown |
| `ShowCollapsibleAsync(plan, onDisplayed)` | The plan's steps in a row, each closing as its step says; shows nothing for a `null` plan (for example when `AdCollapsiblePlan.Pick` finds none). `onDisplayed` is called once, when the first ad appears. Returns the number of ads shown |
| `HideCollapsible()` | Slides out the collapsible on screen and ends its chain |
| `ShowBanner()`, `HideBanner()`, `ShowMRec()`, `HideMRec()` | The banner or MRec as set in the Formats section; once shown, it stays until you call `Hide…`. A call before ads are ready is remembered and applied at the start |
| `CreateNativeMRec(sizePx)`, `CreateNativeInFeed(sizePx)` | Native slots, see `NativeRectHandle` above |
| `SetSuppressed(format, on)`, `IsSuppressed(format)` | Blocks a format or lets it through again. A blocked full-screen format is left out of all chains, and for a rewarding format the player is treated as rewarded; banner, MRec and native slots leave the screen and come back as your game asked once unblocked; a running collapsible chain is cut and does not come back. Not saved: set it at every launch from your own source (IAP ownership, save data), as early as possible; you can call it before the pack starts |
| `Serves(format)` | The format's list names at least one mediation on this platform (the page's list, or the Remote Config key's once Remote Config has loaded), whether or not it has started. For your own choices, such as hiding the button of a format no mediation serves |
| `Launches` | Which launch of the game on this device this is, 1 for the first; counted by the pack |
| `SecondsSinceDisplay(format)` | Seconds since the format last showed, from any chain; for Native Collapsible, since the first ad of its last chain; `null` before its first |
| `IsShowingFullScreen` | A full-screen ad or chain currently owns the screen. Ownership ends immediately when the chain releases it. |

| Event | When |
|---|---|
| `Paid` | Revenue of each impression, from all mediations and formats, with `Placement`. It is logged to analytics automatically when `com.riseon.analytics` is installed and the **Link RiseOn Ads** box on the Ad Revenue row of the Standard Events table on the Analytics page is ticked (default). |
| `Displayed` | A full-screen ad appears on screen, from any chain, with the placement passed to the show |
| `CollapsibleDisplayed` | A collapsible ad slides in or replaces another, from any chain |
| `Loaded` | A `LoadedAd` with `Format`, `Mediation`, `Network` and `AdId` for each loaded ad, including refreshes. The id is empty when the SDK supplies none |
| `LoadFailed` | A format and mediation id, with a `ResultError` carrying the mediation id in `VendorDomain` and the SDK's code in `VendorCode` |
| `PlayerLeft`, `PlayerReturned` | Android and iOS report a trip to the background. A matched return after initialization carries the seconds away. Full-screen ads and the Ads debugger do not count. In the Editor these events use paired Unity pauses. |
| `UnityResumed` | A paired Unity pause and resume, including interruptions that leave the application visible. Focus changes alone do not qualify. Subscribe to just one return source. |

A placement is a name your game gives to the spot where an ad shows (like `revive`, `level_end`). It reaches the `Displayed` event, `AdImpression.Placement` of `Paid`, and SDKs that accept a placement at show time (MAX).

### Ad break

Pass `AdBreakOptions` to an interstitial or a rewarded interstitial and a popup announces the ad first. What an option leaves null comes from **Ad Break** on the settings page.

```csharp
// "Ad break", 3 seconds, then the interstitial
await DefaultAdsManager.Ins.ShowInterstitialAsync(new AdBreakOptions(), "mid_level", level);

// Says what the player gets; "No, thanks" leaves the ad and the reward
if (await DefaultAdsManager.Ins.ShowRewardedInterstitialAsync(new AdBreakOptions { Message = "Watch a short ad to get 50 coins.", Icon = coins }, "bonus")) AddCoins(50);
```

| Option | Meaning |
|---|---|
| `Start` | `Countdown` (default): the ad opens by itself after `Seconds`. `Button`: it opens when the player presses the button with `StartText` |
| `Title` | An empty title is left out |
| `Icon` | The picture of the reward, above the title. The countdown runs around it. It keeps its shape and is sized by its real outline when the sprite's **Mesh Type** is Tight, Unity's default |
| `Message` | Before a rewarded interstitial, what the player gets: every call must pass it |
| `SkipText` | The button that leaves the ad. It shows only before a rewarded interstitial, where [Google requires it](https://developers.google.com/admob/unity/rewarded-interstitial) |

- The popup looks like the dialogs of iOS on iOS and of Android on Android, in the device's light or dark mode. In the Editor it follows the active build target and the Editor's theme. It is UI Toolkit and needs no EventSystem.
- The popup opens only when the ad is ready, so it never announces one that does not come. If the ad then fails to show, the game goes on.
- The game is paused, and the banner hidden, from the popup until the last ad is gone. No other full-screen ad opens meanwhile.
- To tell a skipped ad from one that did not show, use `ShowAsync(format, notice, …)`: its result's `Skip` is `AdChainSkip.Declined`. `AdChain.Run(notice)` does the same for a chain of your own.

**Your own popup**: click **Create Own** in **Ad Break** on the settings page. It copies the pack's prefab, UXML and USS into your game and uses them; restyle them freely. The pack fills the elements by name: `title`, `message`, `countdown` with `seconds`, `icon`, `start`, `skip`. Keep every one, since any call may ask for it: the page turns red and the build stops when one is missing. The root has the classes `riseon-ios` or `riseon-android`, and `riseon-light` or `riseon-dark`, plus `riseon-icon` with a picture and `riseon-countdown` with a countdown, for your own styles. On `icon`, the style `--fit-circle: true` sizes the picture to a round place by its real outline instead of its rectangle. Derive from `AdBreakView` to change the way in and out or animate the parts.

## Project settings

Open the page with the menu **RiseOn > Ads**, or Edit > Project Settings > RiseOn > Ads. It does not create the settings file by opening: click **Create Ads settings** when there is none. Click **Open Bootstrap** to edit the Ads step in Bootstrap. **Debugger Order** (20000–29999) orders the window of `AdsDebugger.Show()`, which you open from your development menu; it receives touches even before your game has an EventSystem, which stays yours. The debugger follows the Editor's or the device's light or dark theme and scrolls on small screens.

The settings are saved in `Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset`: toggles and drop-downs save at once, text fields when you finish typing, and Ctrl+Z undoes as elsewhere in Unity. The asset's Inspector only has a button that opens this page.

| Item | Meaning |
|---|---|
| **Sorting Order** | **Editor Previews**: the sorting order of the fake ads and native previews in the Editor, default **30000**, range **30000–30999**. Keep your game canvases below it; open the item to see each canvas. An out-of-range value in the asset is reported as an error for you to fix. **Debugger Order** is also here |
| Manager | Your manager class: its script on the bar (read only), its fields inside. If the class has no fields, the row does not fold |
| Mediations | The advertising SDKs (details below) |
| Formats | One section per format (details below) |
| Ad Break | The popup that announces an ad (see [Ad break](#ad-break)): **Custom View** with **Create Own**, and for each format **Start**, **Seconds** or **Start Text**, and the texts. `ads.ad_break.create_view` with a prefab `path` does the same as **Create Own** from the CLI |

**Mediations**

- Each mediation class in the project, from a pack adapter or your own code, has a foldout row; new classes are added automatically when they compile. A mediation no format uses does not start. Alt+click opens or folds the whole branch.
- Inside, first come the mediation's settings (like LevelPlay's App Key) and the SDK's settings, which read and write the SDK's own settings file (see each mediation's README). Then **Networks** (folded): the networks the SDK mediates, each with its adapter version in the project, and buttons to install, update and uninstall it the SDK's own way (LevelPlay only has a button that opens its Network Manager; see the Network section of each adapter's README). Then the mediation's **Formats**: one item per format, with the Android and iOS unit ids on its bar. Formats with extra settings (like **Cache Size** of native AdMob) can be opened and folded; those without them come first.
- The pack's adapters (AdMob, MAX, LevelPlay) have a row even when not installed, as in **Networks**: the value column shows the version in the project (or **Not installed**), with a button at the end of the row. **Install** adds the adapter's package through Package Manager.
  - If Core is installed from a local folder, the adapter comes from the folder of the same name next to `Core`; if it is missing, there is no **Install** button and the tooltip gives the missing path.
  - If Core comes from the registry, **Install** asks for a version (newest first); if the list is not loaded yet (still reading, or a registry error), it installs the latest.
  - For an installed registry adapter, click the version to choose another, older one. If a newer version exists, the column shows `old → new` with an **Update** button, and **Update All** on the bar updates every old adapter. The version list is read the first time the page opens in each Editor session; the refresh button on the bar reads it again.
  - **Uninstall** (only for an adapter listed in the manifest) asks once, listing the formats that use the mediation, removes it from the list and all formats, then removes the package. Its unit ids and format settings on this page go with it; the SDK's settings file under `Assets` stays, and the SDK package is removed only if the manifest does not list it directly.
  - A failed install, update or uninstall (for example when the manifest lacks the SDK's scoped registry, see the adapter's README) shows `Installing … failed: …` (or `Updating`, `Uninstalling`) in the Console. Until Package Manager finishes, the clicked button spins (its tooltip says what is running, like **Uninstalling LevelPlay**) and all install and uninstall buttons are dimmed, while Unity resolves and compiles.

**Formats**

- One section per format, in this order: Banner, MRec, Interstitial, Rewarded, Rewarded Interstitial, App Open, then the native formats. Each bar is one line: format name, split button, mediation box, Remote Config key box.
- The mediation box lists the mediations serving the format in the order they are tried, such as `AdMob → MAX`, or says **Off** (the format is off). If the names do not fit, each becomes its mediation's icon (a mediation with no icon keeps the names, cut with "..."); hover to see the full text. Clicking the box opens a list: the mediations in use are ticked, in order, with a drag handle; below them are the other mediations that serve the format (native formats: AdMob; App Open: AdMob, MAX; Rewarded Interstitial: AdMob). Click a line to remove it from the format or add it to the end; drag a ticked line to change the order. The list stays open until you click outside it or press Esc. Each change is one Ctrl+Z step, and the asset is written when the list closes.
- The split button, for platforms that use different mediations, turns the box into an Android box and an iOS box on the same row, both starting with the current list. The button then becomes a chain icon: click it to merge them again, keeping the Android list.
- The key box selects a string key of `com.riseon.remoteconfig` (declare it on **RiseOn > Remote Config**) for the mediation list; **No Remote Key** means none. Without that package the box is dimmed and says **No Remote Config**. There is one key for both platforms; use platform conditions in the console for different values. The value is mediation ids separated by commas, best first, for example `max,admob`; `off` turns the format off, and an empty value keeps the page's list. An id not in Mediations is dropped with a Console warning; if every id is dropped, the format is off. If any format has a key, mediation starts after Remote Config finishes loading at launch and uses the value it has then.
- A format with settings folds (native formats start folded), and every mediation serving it follows them on both platforms:
  - Banner: **Position** (four corners, top middle, bottom middle, center of the safe area) and **Adaptive** (on: full screen width, height from the network's adaptive banner; off: 320×50, or 728×90 on tablets with MAX).
  - MRec: **Position**.
  - Native Interstitial, Native App Open, Native End Card: **Close** (seconds to wait, side of the close button, side of the timer, whether clicking close opens the ad).
  - Native Collapsible: **Height Ratio** (share of the screen height, from the bottom) and **Close**.
  - **Close** applies when a call does not pass its own `close` (see [`AdsSdk`](#adssdk)). A format with nothing to set is just its bar.

The page turns red and the build stops when:

| Case | What to do |
|---|---|
| The asset is outside a Resources folder | Click **Fix** |
| More than one class implements `IAdsManager` | Keep only one |
| The manager class has no empty constructor | Add one |
| The manager class is in an Editor-only assembly: Play mode runs it, builds do not have it | Move it to a runtime assembly |
| The settings do not hold the manager class, usually because it was created while scripts failed to compile | Click **Fix** |
| A class the settings hold (a mediation, or an old manager) was renamed or deleted | Click **Fix** |
| Two mediations have the same id, usually after merging the settings file | Click **Fix** |
| The ad break's **Custom View** has no object for one of its parts | Assign it on the prefab's `AdBreakView` |
| A format's Remote Config key is no longer a string key of Remote Config (deleted or changed); its box says **Missing** | Select another key or **No Remote Key** |
| The key of an `AdRemoteSetting` field in the manager class (**First After**, **Min Interval** of `AdPacing`, the **Weight** of a plan ...) is no longer a key of the same type (deleted or retyped); its box says **Missing** | Select another key or **No Remote Key** |

If no class of yours implements `IAdsManager`, an info box at the top says the pack runs `DefaultAdsManager`, and the Manager bar has a **Create Own** button right of the script box (see [DefaultAdsManager](#defaultadsmanager)). It is not an error: the build does not stop and prints no warning.

### Test ad units

For a network that publishes test units (currently AdMob), each unit id box has a **Test** toggle, separate for Android and iOS. When it is on, that platform gets test ads from the network's test unit for the format; your id stays in the box and is used again when you turn it off. MAX and LevelPlay publish no test units: use real units and register the device as a test device (see [Debugger](Runtime/Debugger/README.md)).

While any Test is on, the page shows an info box saying test units earn no revenue, with the box names and platforms under **Test unit details**. The build does not stop or warn, so turn Test off before a store build. A mediation declares its test units with `[AdUnitTest(android, ios)]` on an `AdUnitId` field.

## Manager class

Your game's ad rules (when to show, spacing, remove-ads, end card ...) go in your manager class, which calls `AdsSdk` below. The class is `partial`, implements `IAdsManager` directly (not through another interface), and is not abstract, generic or nested. A project has at most one. If there is none, the pack runs `DefaultAdsManager`.

The package's source generator adds code at compile time without writing a file:

- `sealed`, so no class can inherit it as a second manager.
- `Ins`: the running instance. Reading it before `AdsSdk.Boot` creates the manager, or when the pack cannot run any manager (the Console says why), throws `InvalidOperationException`.
- `[Serializable]`, if the class does not have it.
- A registration call, so that IL2CPP does not strip the class.

Compilation fails with:

| Code | Case |
|---|---|
| `RISEONADS001` | The class is not `partial`, or is generic or nested |
| `RISEONADS003` | More than one class implements `IAdsManager` |
| `RISEONADS004` | An interface extends `IAdsManager` |
| `RISEONADS005` | The class implementing `IAdsManager` is abstract: the pack creates the manager itself |
| `RISEONADS006` | Your game has its own manager but code still uses `DefaultAdsManager`, which does not run. It is reported in the assemblies that see your class; see [DefaultAdsManager](#defaultadsmanager) |
| `RISEONADS007` | Unsupported declaration: it must be an ordinary partial class with a public parameterless constructor |
| `RISEONADS008` | The class or one of its members conflicts with the generated `Ins` or `RegisterWithRiseOnAds` |

`IAdsManager` has one member, `protected internal`, so implement it explicitly (`void IAdsManager.Started()`); only the pack can call it:

| Member | When |
|---|---|
| `Started()` | Once, after `AdsSdk.Boot` has started at least one mediation: subscribe to `AdsSdk` events and show what your game shows from the start, like the banner |

In the Editor, each full-screen ad chain holds independent `IGameplayPauseHandler.EditorPause()` and `IAudioPauseHandler.EditorPause()` handles from `com.riseon.core.pause`. They last through every step and are disposed on Unity's main thread after close, SDK failure or host disposal. Pause handles held by others stay in effect after the ad ends. Outside the Editor these two calls return inert handles; the Android and iOS native covers pause the game their own way. If your game customized `IEditorPauseHandler`, move that behavior to the gameplay and audio handlers of `RiseOn.Core.Pause`; Ads does not call the legacy handler. Do not write a second audio handler if `com.riseon.audio` already supplies one.

The class's fields appear in the Manager section of the page and are stored in the pack's asset. Fields of type `AdRemoteSetting<float>` or `AdRemoteSetting<bool>`, including inside `AdPacing` and `AdCollapsiblePlan`, have a Remote Config key box at the end of the row. Without `com.riseon.remoteconfig` the box is dimmed, says **No Remote Config**, and `Value` is the page's value. With it, **No Remote Key** also uses the page's value; if you pick a key of the same type (float for numbers, bool for toggles), `Value` is the key's value and the page's box is dimmed. Until Remote Config has loaded, `Value` is still the page's value.

| Tools | Behavior |
|---|---|
| `AdPacing` | A field that spaces a format. The page draws each one with its label (the field name, or the key name when it is a value of an `EnumMap`): **First After (s)** (seconds from launch before the first show), **Min Interval (s)** (seconds since its last show), **After Rewarded (s)** (seconds since a rewarded ad showed), each with a Remote Config key. `Allows(format)` is true when all three have passed; it counts from `AdsSdk.SecondsSinceDisplay` and keeps no state. Two formats that fill the same moment (interstitial and native interstitial at the same break) share one `AdPacing` with `Allows(format, sharing)`, which counts from whichever showed last |
| `AdCollapsiblePlan` | One way to run the collapsible: a name, a **Weight** (with a Remote Config key) and the **Close** of each ad in the chain. Put `[SectionList]` on an array of plans to draw each as a foldout with its name and Weight on the bar. `AdCollapsiblePlan.Pick(plans)` picks a plan that has steps, with a chance of its weight over the total; it returns `null` if no plan has steps and a weight above 0 |
| `AdsSdk.SetSuppressed(format, on)` | Blocks a format, such as every format a remove-ads purchase removes (see `AdsSdk`) |
| `AdsSdk.Launches`, `AdsSdk.SecondsSinceDisplay(format)` | Which launch this is, and seconds since the format last showed |

## `DefaultAdsManager`

Without your own manager, use `DefaultAdsManager.Ins` and set its rules in the Manager section. To change a rule, click **Create Own** right of the script box on the Manager bar and choose where to save the runtime script. The pack writes a copy of `DefaultAdsManager`, named after the file, in the project's root namespace if it has one. Once the new class compiles, the pack copies the values you set in the Manager section into fields of the same name and runs that class.

Create Own changes no callers: update every use of `DefaultAdsManager` in `Assets`, embedded packages and other assemblies yourself. The Console shows the new file's path. An assembly that sees your new class gets `RISEONADS006` for a remaining use; one that does not see it still compiles, but `DefaultAdsManager.Ins` throws `InvalidOperationException` at runtime. Fix both the caller and its assembly reference.

Choose a valid class name and root namespace. The pack gives the reason and writes nothing when the name is invalid, the location belongs to an assembly left out of the build (like an `Editor` folder), or that assembly already sees a type with the same name. Fix the compiler's reference errors when:

- The manager's assembly lacks a reference that the copied code uses: `RiseOn.Ads`, `RiseOn.Core`, `RiseOn.Serialization`, `UniTask` and Odin (`Sirenix.OdinInspector.Attributes.dll`, added by hand if Override References is on).
- The caller's assembly cannot reference the manager's assembly. If the caller is in an asmdef, save the manager in an asmdef it can reference: an asmdef cannot reference `Assembly-CSharp`, where scripts outside any asmdef compile.

A rule goes into `DefaultAdsManager` only if most of the studio's games use it, or an SDK vendor recommends it. Where games differ only in numbers, the number is a field on the page, not a code branch. Rules specific to one game (a level ad counter, its own analytics event, temporary no-ads ...) belong in the game's code, listening to the events of `AdsSdk` and `DefaultAdsManager`.

The page's fields and defaults, in page order. Rules that apply to several formats come first, those covering more formats higher (**Remove Ads**, **Pacing**); then one section per format, named after it, in `AdFormat` order (Banner; Interstitial for Interstitial and Native Interstitial; App Open for App Open and Native App Open, the ad on return; Collapsible Plans; End Card):

| Field | Default | Source |
|---|---|---|
| Remove Ads | One tick per format; all ticked except Rewarded and Rewarded Interstitial | A remove-ads purchase usually removes only ads the player does not choose to watch; a blocked rewarding format still gives the reward, without an ad |
| Pacing | One entry per ad moment: Interstitial and Native Interstitial; Rewarded Interstitial; App Open and Native App Open; Native Collapsible; Native End Card. Formats sharing an entry count from whichever showed last | Two formats fill the same moment (network or native interstitial at a break, network or native app open on return) and the game shows one or the other, so two separate clocks would show both; the studio preset spaces the two interstitials from one clock. Rewarded is chosen by the player, so it has no spacing |
| Pacing: Interstitial, Native Interstitial | First After 45, Min Interval 25 | The studio's common Remote Config preset |
| Pacing: Native Collapsible | 0, 15 | Same |
| Pacing: Rewarded Interstitial; App Open, Native App Open; Native End Card | 0, 0 | No studio game spaces these; 0 means no spacing |
| Pacing: After Rewarded | 0 | The studio preset adds no wait after a reward; set one that fits your game's rhythm |
| Banner: Auto Show | On | The studio's games show the banner from the start; if yours hides it on some levels, turn this off and call `ShowBanner` and `HideBanner` yourself |
| Interstitial: From Level | 1 | The studio preset shows interstitials from level 1; raise it to protect a tutorial. Applies only to calls that pass `level` |
| Ad Break Rules: Enabled | On | Off: interstitials that pass `AdBreakOptions` do not show. Can follow a Remote Config key |
| Ad Break Rules: Pacing | First After 45, Min Interval 120 | It interrupts play, so it is further apart than an interstitial at a break. The interval counts from the last full-screen ad of any format, the rewarded included |
| App Open: Format | Native App Open, else App Open | The studio preset prefers the native app open ad on Remote Config |
| App Open: From Launch | 1 | The studio preset shows the app open ad from the first launch; raise it if needed |
| App Open: On Launch | On | Most studio games show it on the loading screen at launch; Google [documents this](https://developers.google.com/admob/android/app-open#cold_starts_and_loading_screens) for cold starts |
| App Open: Include Unity Pauses | Off | Off: background and return on Android and iOS. On: Unity pause and resume, including pauses caused by another screen. Neither counts focus changes alone. |
| App Open: After Away (s) | 0 | Minimum seconds in the background (or paused, with Include Unity Pauses on). Does not affect On Launch |
| Collapsible Plans | **Plain** (weight 0.6: one ad, close button after 3 seconds on a random side), **Chained** (weight 0.3: two ads, close on the right, then on the left), **Redirect** (weight 0.1: one ad whose close opens the ad) | The three plans and weights of the studio's Remote Config preset |
| End Card: After Interstitial, After Rewarded | On | Most studio games show an end card after interstitial and rewarded |
| End Card: After Native Interstitial | Off | Same |

To turn a format off entirely from Remote Config (for games that switch native app open or collapsible off with a bool key), give the format a Remote Config key for its mediation list and set the value `off`.

**App Open › Format** is **Native App Open, else App Open** (the native ad when ready, else the app open ad), **App Open**, **Native App Open** or **None**. With **On Launch** on, the ad also shows at launch, over the game's first scene, if it loads before the game leaves that scene; if it loads later, it waits for the next return. Turn it off if your game has only one scene, since nothing would end the wait. The launch show uses the placement `launch`, a return uses `return`.

The end card follows the previous ad with its own spacing: until that has passed, the end card step is skipped and the previous ad still shows. If the previous ad does not show (blocked or not yet spaced), no end card shows either.

| Call | Behavior |
|---|---|
| `ShowInterstitialAsync(placement, level)`, `ShowNativeInterstitialAsync` | Shows if the format is not blocked, spacing allows it and `level` (if passed) has reached **From Level**; adds an end card as the End Card section says; returns `true` when the ad appears |
| `ShowInterstitialAsync(notice, placement, level)`, `ShowNativeInterstitialAsync(notice, …)`, `ShowRewardedInterstitialAsync(notice, …)`, `ShowAsync(format, notice, …)` | The same after an [ad break](#ad-break) popup. An interstitial then follows **Ad Break Rules** in place of its pacing |
| `CanShowAdBreak(level, format)` | **Ad Break Rules** and **From Level** allow it and an interstitial is ready |
| `CanShowInterstitial(level)`, `CanShowNativeInterstitial(level)` | Spacing and From Level allow it and an ad is ready |
| `ShowRewardedAsync(placement)`, `ShowRewardedInterstitialAsync` | Same, returns `true` when the player earns the reward; a blocked format gives the reward without showing an ad |
| `CanShowRewarded`, `CanShowRewardedInterstitial` | An ad is ready (Rewarded Interstitial also needs spacing to allow it), or the format is blocked, so the reward needs no ad. Use it to enable your watch-ad button |
| `ShowAsync(format, placement, level)`, `Allows(format, level)` | The general form of the calls above, for a format only known at runtime; `Allows` checks spacing, plus From Level for interstitials |
| `Opportunity` | Event `(format, placement)` when a show passes the rules (not blocked, spacing and From Level allow it), even if no ad is ready: what analytics counts as an ad opportunity, like a game's "interstitial triggered" event |
| `SetAdsRemoved(removed)`, `AdsRemoved` | Blocks or unblocks the formats ticked in **Remove Ads**. Call it as ownership of the remove-ads product changes (`IapSdk.Owns` at the start, then `IapSdk.OwnershipChanged` of `com.riseon.iap`), and when a temporary no-ads expires. `Owns` is `false` until the store answers, so until then a buyer still sees the banner and the launch ad. To avoid that, turn off **Banner: Auto Show** and **App Open: On Launch**, wait for `IapSdk.Boot.WhenReady()`, read ownership with `IapSdk.Owns`, then call `ShowBanner` yourself. For the launch ad, wait for `AdsSdk.Boot.WhenReady()` and until `ReturnFormat` is not `null` (the ad has loaded), then call `ShowReturnAdAsync("launch")`, which returns `false` without showing anything when no ad is ready |
| `AdsOff` | A tester's switch: when on, no ad of any format shows and rewarding formats still give the reward; when off, Remove Ads stays as set. Both block in the same place, so neither unblocks the other |
| `PlannedLeave` (`RiseOn.Core`) | Payment sheets, sign-in, consent and permission prompts of the RiseOn packs never cause an App Open ad. For a screen your game opens itself, use `PlatformSdk.OpenWebPageAsync` or `PlatformSdk.LeaveAsync(() => Application.OpenURL(…))` of `com.riseon.platform`, or hold `using var leave = PlannedLeave.Begin();` while a third-party SDK shows its own screen. |
| `ReturnFormat`, `ShowReturnAdAsync(placement)` | The format the ad on return would show now, and a call that shows it, for example over your loading screen. `ReturnFormat` is `null` when Format is **None**, From Launch is not reached, the format is blocked (Remove Ads, `AdsOff`), App Open spacing does not allow it, or no ad is ready |
| `ShowCollapsibleAsync(onDisplayed)` | Shows nothing when the collapsible is blocked or its spacing does not allow it; otherwise picks a plan by weight and shows its steps in a row. If no plan can be picked (empty list, or none with steps and a weight above 0), shows one collapsible closing as **Close** of Native Collapsible in the Formats section. Returns the number of ads shown |
| `CanShowCollapsible` | Spacing allows it and an ad is ready |
| `ShowBanner()`, `HideBanner()` | Same as in `AdsSdk` |

If IAP initialization fails or has not finished, find the cause using the IAP pack's contract and hold the readiness step; enable ads only once you have the ownership result.

## In the Editor

Play mode does not call the SDKs for banner, MRec and full-screen ads. With lists split by platform, the Editor uses the current build target's (iOS, or Android for every other target); it uses the Android unit id, or the iOS one when Android's is empty. A mediation in the lists starts without its SDK and has ads ready for those formats; if it also serves native formats, its fake ads are available after its SDK has finished initializing for native, and not at all if that fails. The pack draws a fake ad with the mediation's name, laid out like the native ads of the AdMob.Native pack:

- Interstitial: covers the whole screen in the theme's color, like a network's full-screen ad (picture, icon, name, advertiser, description, pill-shaped Install button at the bottom, Ad and AdChoices badges on the picture's corners), with a round close button top right.
- Rewarded and rewarded interstitial: a store page (icon, name, rating, category, video, Install button at the bottom) with a "Reward in N seconds" label top right. The video has a pause button and a speaker button (white icons) in a 72×40 point rectangle shaded 30% black, flush with its bottom left corner, like a video ad player. Pause stops the reward countdown and turns into a play icon; press it again to resume. The speaker mutes and unmutes the video's sound. Ad and AdChoices badges sit in the video's top corners. On a tall screen the video band takes the height the page leaves, and the rest of the band is a blurred copy of the video, centered on it, not darkened; on a wide screen the blurred copy runs from the left edge of the screen to the video's right edge, at full screen height. After 5 seconds the label says "Reward granted", the reward is paid, the end card appears and you can close the ad. The end card lies over the slightly blurred store page (still recognizable), covered 60% black (about 40% brightness left), like Google's.
- App open: a top bar with the game's icon, its name (shortened on a narrow screen) and "Continue to app", ending in a spinner for 2 seconds, then an arrow; click the bar to close. Below it, a rounded card (same content as the interstitial) over a darkened game.
- Banner 320×50 points (**Adaptive**: as wide as the safe area, as high as the Google Mobile Ads SDK's anchored adaptive banner for that width, 50–90 points and at most 15% of the screen height) and MRec 300×250 points, each at its position from the Formats section; if both are in the same place they overlap, as on a device. The MRec has Ad and AdChoices badges on the picture's top corners, and its advertiser line aligns with the headline; the banner has no picture, so its Ad badge comes before the advertiser line.

Pressing an ad opens its mediation's site inside the Game view, as on a phone; the ad's countdown and video wait until you close the page.

The blurred copy is made as on a device: the fake picture (gradient, light disc, text) is drawn at 48px on its long side, then box-blurred 3 times with a 2px radius, at its original brightness.

The Ad and AdChoices badges follow the build target: square for Android, rounded for iOS. The Editor's theme (light or dark) colors all fake ads. Sizes are as on a phone 360 points wide. In a landscape Game view, the interstitial and the app open card put the picture left and the text right, and rewarded puts the video left and the store page right. The Install button opens the page of the mediation serving the ad (AdMob, MAX, LevelPlay), as a real ad opens the advertiser's page; the ad stays on screen. Native formats use the mediation's own preview, so a mediation serving native still starts its SDK for them.

Keep your game canvases below **Editor Previews**. The fake ads' Screen Space Overlay canvases use this number directly, default **30000**, range **30000–30999**:

| Canvas | Sorting order |
|---|---|
| Banner, MRec, unmarked view | Editor Previews |
| Native in-feed, native MRec | Editor Previews |
| Half-screen cover | Editor Previews |
| Collapsible | Editor Previews |
| Full-screen cover | Editor Previews |
| Full-screen ad | Editor Previews |

`AdsEditorLayers` gives the number of each canvas. They are all equal (`AdsEditorLayers.Step` is **0**), so you cannot put game canvases between ad layers. The AdMob adapter passes the same number to the native preview; used on its own, the native pack also defaults to **30000**. The debugger uses **Debugger Order** (default **25000**), below the ad canvases. By default the previews are under the Consent dialog (**31000**) and the fake store of IAP (**32000**); check that order if you pick another number. An old asset with an out-of-range number keeps its value and reports an error; edit **Editor Previews** on the Ads page. You never have to move your game canvas.

Use the fake ads to check your game flow; native AdMob has its own preview in `com.riseon.ads.admob.native`. Android and iOS builds show the SDK's or native interface, so a fake picture does not certify what the network's creatives will look like. In the preview, the creative and information stay in the safe area and the background or blur covers the rest; text, close button, timer and AdChoices keep the space the current layout gives them. An adaptive banner uses the safe area width, 50–90pt high and at most 15% of the height; the MRec has a single Ad badge.

For a custom mediation, call `IAdMediationContext.ReportLoaded(in LoadedAd ad)` for every successful load, including banner refreshes and each preloaded ad. Pass your mediation `Id`, the SDK's network name and its identifier for that specific ad, rather than the configured ad unit id. `LoadedAd` converts null network names and ids to empty strings. The Editor stand-in reports `Editor Stand-in` as its network.

## Other platforms

Desktop and WebGL builds can keep the Ads packages and need no mobile ad IDs. On such a platform the Ads Core logs an error when it initializes and finishes without running any mediation or SDK; the game gets no ads. Check the ad flow and UI in Unity Editor Play mode with the [fake ads](#in-the-editor). To see real ads, build for Android or iOS.

## Quick start

Without your own manager class, the pack runs `DefaultAdsManager`; adjust its rules in the Manager section of the page:

```csharp
using RiseOn.Ads;
using RiseOn.Iap;
using UnityEngine;
using UnityEngine.UI;

public sealed class AdsExample : MonoBehaviour {
    [SerializeField] private Button reviveButton;

    private void Start() {
        // When the game opens, and each time ownership of the remove-ads product changes
        DefaultAdsManager.Ins.SetAdsRemoved(IapSdk.Owns(IapProductId.NoAds));   // product "NoAds" of your IAP catalog
        IapSdk.OwnershipChanged += (product, owned) => {
            if (product is IapProductId.NoAds) DefaultAdsManager.Ins.SetAdsRemoved(owned);
        };
    }

    public async void LevelEnd(int level) {
        // Interstitial by spacing and From Level, end card by the End Card section
        await DefaultAdsManager.Ins.ShowInterstitialAsync("level_end", level);
        reviveButton.interactable = DefaultAdsManager.Ins.CanShowRewarded;
    }

    public async void Revive() {
        var rewarded = await DefaultAdsManager.Ins.ShowRewardedAsync("revive");
    }
}
```

With your own manager class you write the rules. For example, interstitials from level 3, with spacing adjusted on the page:

```csharp
using Cysharp.Threading.Tasks;
using RiseOn.Ads;
using RiseOn.Iap;
using Sirenix.OdinInspector;
using UnityEngine;

public partial class AdsManager : IAdsManager {
    [SerializeField, LabelText("Interstitial Pacing")]
    private AdPacing interstitialPacing = new(45, 25);
    private int level;   // your game's level

    public async UniTask<bool> ShowInterstitialAsync(string placement) {
        if (level < 3 || !interstitialPacing.Allows(AdFullScreenFormat.Interstitial)) return false;
        return await AdsSdk.ShowInterstitialAsync(placement);
    }

    // The remove-ads product blocks interstitial and banner
    void IAdsManager.Started() {
        ApplyAdsRemoved(IapSdk.Owns(IapProductId.NoAds));   // product "NoAds" of your IAP catalog
        IapSdk.OwnershipChanged += (product, owned) => {
            if (product is IapProductId.NoAds) ApplyAdsRemoved(owned);
        };
    }

    private static void ApplyAdsRemoved(bool removed) {
        AdsSdk.SetSuppressed(AdFormat.Interstitial, removed);
        AdsSdk.SetSuppressed(AdFormat.Banner, removed);
    }
}
```

## SDK consent

The `com.riseon.consent` package manages the AdMob app ID, the tracking (ATT) request and turning off each SDK's own consent flow. Its **RiseOn > Consent** page lists errors with a fix button, and the build stops while errors remain. See the section "When building" of that pack's README.

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

In **Project Settings > RiseOn > Bootstrap** you set, per profile, on/off, blocking or background, predecessors, weight, text, the action on error and the slow threshold. The pack only declares `CreateDefaults()` and its required dependencies; the business settings stay in this pack.

By default, Auto starts Boot once from the first scene (a scene with no profile uses Default). To start it yourself, turn Auto off and call `BootstrapSdk.Start(BootProfiles.Gameplay)` after applying the profile keys; calling it again with the same profile returns the same `BootRun`. `await BootstrapSdk.WhenReady()` waits for the blocking steps, and `WhenReady()` on a pack's BootStep reads that step's result. Waiting before activation, or on a disabled step, gives a clear error; other profiles are rejected after activation. Read Snapshot/Report to see background steps.

## License

MIT; see [LICENSE.md](LICENSE.md).
