# RiseOn.Ads.AdMob

Google AdMob mediation for `com.riseon.ads`.

Package `com.riseon.ads.admob`, namespace `RiseOn.Ads.AdMob`, mediation id `admob`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Format](#format)
- [Things to know](#things-to-know)
- [SDK settings](#sdk-settings)
- [Network](#network)
- [Components](#components)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.riseon.ads` | Automatic, RiseOn registry | Ads core that this adapter plugs into |
| `com.riseon.ads.admob.native` | Automatic, RiseOn registry | Native formats |
| `com.riseon.core` | Automatic, RiseOn registry | AdMob sections on the Ads page |
| `com.google.ads.mobile` | Automatic, OpenUPM registry | Google Mobile Ads SDK |
| `com.riseon.consent` | Automatic, RiseOn registry | Consent before the SDK starts |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.unity.modules.imgui` | Automatic, built into Unity | Editor settings pages |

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
    "com.riseon.ads.admob": "6.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Ads.git?path=/AdMob`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.ads.admob": "file:D:/path/to/Ads/AdMob"`. Keep the registries above: the dependencies come from them.

## Overview

Every successful load raises `AdsSdk.Loaded` with the loaded adapter's `AdSourceName` and the response's `GetResponseId()`, including banner refreshes, MRec, interstitial, rewarded, rewarded interstitial and app open. Native formats forward the snapshot from the native pool. A missing SDK value is an empty string. See [Google response info](https://developers.google.com/admob/unity/response-info).

You use this adapter through Ads Core: Core waits for consent, picks a mediation in the order you set for each format, and starts the Ads manager. Maintainers change the settings conversion and SDK callbacks in Runtime.

## Quick start

Open **RiseOn > Ads** and enter the Android and iOS **App ID** (stored in the project's Consent settings) and the ad unit IDs for the formats you use. This adapter does not use an SDK key.

In **Formats**, choose the mediation order for each format you need; an empty list turns that format off. Fix the errors shown at the top of the Ads page before you build. Request ads through the Ads manager described in the [Ads Core guide](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md).

For test ads, turn on **Test** beside each platform's ad unit ID. That platform then uses Google's test unit instead of your production unit; it does not run SDK unit tests or replace the App ID.

This adapter needs no code. To check that it works, turn on **Test** for one ad unit, add the adapter to that format under **Formats**, then enter Play mode on a device and show the format from **AdsDebugger**.

## Format

| `AdFormat` | How it is shown |
|---|---|
| `Banner` | `BannerView`, anchored adaptive or 320x50 |
| `MRec` | `BannerView` 300x250 |
| `Interstitial`, `Rewarded`, `RewardedInterstitial`, `AppOpen` | Google full-screen format |
| `NativeInterstitial`, `NativeAppOpen`, `NativeEndCard` | `FullScreenAd` of `com.riseon.ads.admob.native` |
| `NativeCollapsible` | `HalfScreenAd` of `com.riseon.ads.admob.native` |
| `NativeInFeed`, `NativeMRec` | `RectAd` of `com.riseon.ads.admob.native` |

Each format has its own ad unit ID for Android and iOS. If the box is empty for a platform, the format does not load there (an error is logged). Position, banner style and the native close button are set in the **Formats** section of the page (see the `com.riseon.ads` README). AdMob's **Formats** section holds each format's unit ID, plus a **Cache Size** for native formats.

## Things to know

- SDK events arrive on the SDK thread (`RaiseAdEventsOnUnityMainThread` off), so an AdMob interstitial can be followed by a native end card in an `AdChain`.
- On iOS the adapter calls `MobileAds.SetiOSAppPauseOnBackground(true)`, so Unity stops under a full-screen ad as on Android (where the ad Activity takes focus).
- On iOS, the plugin delivers the rewarded and rewarded interstitial reward on Unity's thread, sometimes after the close. The adapter waits one frame after the close before it reports the end, and these formats cannot have a later step in an `AdChain` there.
- A Google full-screen ad that is too old (1 hour; app open 4 hours) makes `IsReady` return `false` and load a new one.
- Native MRec and in-feed: each slot your game creates is its own `RectAd` on that format's pool. A hidden slot keeps no ad that was not displayed: the ad goes to another slot; an ad shown for less than 4 seconds stays for the next show of the same slot. Each of these formats also creates one `RectAd` at startup that is never shown, so ads are ready before the first slot.
- Each native format has a **Cache Size**: the number of ads its pool keeps. Default 1; collapsible 2, because a collapsible chain needs one ad per step. Raise it for in-feed when a screen shows many slots at once.
- Native formats with the same ad unit ID and mute mode share one pool of loaded ads, which keeps the largest **Cache Size** among them: an ad that does not fit one slot stays available to another slot or format (see [Cache and errors](https://github.com/riseongamestudio/Ads/blob/main/AdMob.Native/Runtime/README.md#cache-and-errors)).
- Consent: child-directed sets `AgeRestrictedTreatment.Child`; do-not-sell adds the extra `rdp=1`. The SDK reads the saved TCF string from UMP for personalization by itself.
- The **Test** toggle uses Google's published demo units ([Android](https://developers.google.com/admob/android/test-ads), [iOS](https://developers.google.com/admob/ios/test-ads)): the anchored adaptive unit for banner, the fixed-size banner unit for MRec, the native image unit for every native format. Do not use Google's native video unit: on a real iPhone, if an in-feed slot cannot hold a 120 media view, the unit stops filling (see [Cache and errors](https://github.com/riseongamestudio/Ads/blob/main/AdMob.Native/Runtime/README.md#cache-and-errors)). A demo unit works with your real App ID.

## SDK settings

The mediation section on the **RiseOn > Ads** page shows:

| Item | Meaning |
|---|---|
| App ID | The project's AdMob app ID for Android and iOS. It is the same box as on the **RiseOn > Consent** page (pack `com.riseon.consent`), and Consent writes it into the Google Mobile Ads settings file |
| Next-Gen SDK | Google's "Upgrade to the GMA Next-Gen SDK", Android only |
| Background Init, Background Loading | The opposite of Google's "Disable initialization optimization" and "Disable ad loading optimization" |
| Gradle Fixes, Coroutines Fix | Google's "Enable Gradle build pre-processor" and "Enable kotlinx.coroutines packaging option" |

These boxes read and write the Google Mobile Ads settings file (Assets > Google Mobile Ads > Settings) directly; there is no second copy. The file's tracking-message box is not shown: Consent writes that message, so the box must stay empty. The Consent page has a **Clear it** button, and the iOS build stops until it is cleared.

## Network

The **Networks** section of the mediation (folded by default) lists Google's mediation adapters, one `com.google.ads.mobile.mediation.*` package on OpenUPM each.

- Opening the Ads page reads the list from all manifest registries, even with the section folded. A Unity compile drops it; it is read again when the page shows the Networks bar. The ↻ button reads it again too. The manifest needs OpenUPM with the scope `com.google` (the Requirements already need it).
- Each row: network name, version in the project or **Not installed**, and an arrow to the newer version when there is one, for example `7.2.2 → 7.3.0`.
- Row buttons: **Install** when not installed, **Update** when a newer version exists, **Uninstall** when the manifest lists the package directly. **Update All** on the bar updates all outdated adapters in one request and is grayed out when there are none.
- Selecting rows: click a row to select only it, click again to deselect; Ctrl (macOS: Cmd) adds or removes one row; Shift selects the range from the last clicked row, Ctrl+Shift adds that range. With two or more rows selected and the section open, **Update All** is replaced by **Install n** (not installed), **Update n** (outdated) and **Uninstall n** (installed); each appears only when it applies, and its tooltip lists the names. Install and update use the newest version. Each button sends one request for all its rows, then deselects.
- Choosing a version: **Install** opens a searchable list of every version the registry offers this Unity project, newest first and preselected. For an installed adapter, click its version (marked ▾) to switch to another, older or newer. An adapter that cannot be found (for example when offline) has no ▾.
- Install, update and uninstall go through Package Manager. While one runs, the pressed button spins (hover to see what runs) and the other install and uninstall buttons are disabled; then Unity compiles. On failure the Console logs `Change AdMob mediation network packages failed: …`.
- OpenUPM packages are unsigned, so after an install Unity shows its **Missing Signature** box. It is Unity's, not the pack's.
- Without a registry (for example offline), the section shows an error and lists only the installed adapters, without newer versions.

## Components

| Component | For |
|---|---|
| [Runtime](Runtime) | Maintainers: the adapter and SDK callbacks |
| [Editor](Editor) | SDK settings, networks and pre-build errors |
| [Core](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) | You, to use the manager, formats and ad chain |

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

You set when Ads initializes in the Bootstrap profile. This adapter keeps its own mediation and SDK configuration; Core's Ads step initializes the selected mediations. After you start boot, await `AdsSdk.Boot.WhenReady()` to read the overall result.

## License

MIT; see [LICENSE.md](LICENSE.md).
