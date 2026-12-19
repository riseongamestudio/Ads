# RiseOn.Ads.AdMob

Mediation Google AdMob for `com.riseon.ads`.

Package `com.riseon.ads.admob`, namespace `RiseOn.Ads.AdMob`, mediation id `admob`.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [Quick start](#quick-start)
- [Format](#format)
- [Things to know](#things-to-know)
- [Setting of SDK](#setting-of-sdk)
- [Network](#network)
- [Components](#components)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

The following dependencies are automatically installed by Package Manager according to `package.json` ; project does not need to enable additional modules manually.

| Dependency | Version | Purpose |
| --- | --- | --- |
| `com.cysharp.unitask` | 2.5.11 | Provider's asynchronous API |
| `com.unity.modules.imgui` | 1.0.0 | Inspector and configuration page in Editor |


| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 | | Version being used for development |
| [Odin Inspector](https://odininspector.com) | Install manually from Asset Store | AdMob sections on the Ads page |
| `com.riseon.ads` 3.0.9 | Resolved automatically from `package.json`  | The advertising core that the adapter plugs into |
| `com.riseon.ads.admob.native` 3.0.9 | Resolved automatically from `package.json`  | Native formats |
| `com.riseon.core` 8.0.0 | Resolved automatically from `package.json`  | AdMob sections on the Ads page |
| `com.google.ads.mobile` 11.5.0 | Resolved automatically from `package.json` , from OpenUPM | Google Mobile Ads SDK |

"Auto-install" means Package Manager automatically gets the version from the Unity Registry and the registry declared in the manifest, even when installing the package using git URL. Odin is not available on UPM so it must be installed into the project first. Without Odin, the project reports an error from `RiseOn.Ads.AdMob.Requirements` .

## Installation

**Registry RiseOn** (recommended): add RiseOn registry with scope `com.riseon` , and OpenUPM with scope `com.google` , `com.cysharp` , to `Packages/manifest.json` , then add package:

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
      "scopes": ["com.google", "com.cysharp"]
    }
  ],
  "dependencies": {
    "com.riseon.ads.admob": "3.0.28"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: dependencies are still taken by version from the registry, so the manifest needs OpenUPM as in the example above; `com.riseon.core` , `com.riseon.consent` , `com.riseon.serialization` , `com.riseon.ads` and `com.riseon.ads.admob.native` from the RiseOn registry, or install using git URL first in this order. Then *Package Manager → + → Add package from git URL*:
    "com.riseon.ads.admob": "3.0.28"

```
https://github.com/riseongamestudio/Ads.git?path=/AdMob
```

    "com.riseon.ads.admob": "3.0.28"

## Overview

Integrating developers use this adapter via Ads Core: Core waits for consent, selects mediation according to the order of each format and starts the Ads manager. Dev maintains the adapter and fixes configuration transitions and SDK callbacks in Runtime.

## Quick start

Open **RiseOn > Ads** and configure AdMob's Android and iOS **App ID** fields, backed by the project's Consent settings, plus the ad unit IDs for the formats you use. AdMob does not use an SDK key in this adapter.

In **Formats**, choose the mediation order for each required format; an empty list disables that format. Fix the configuration errors shown at the top of the Ads page before building. Use the Ads manager described in the [Ads Core guide](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) to request ads.

For test ads, enable **Test** beside each platform's ad unit ID where the field provides it. This selects Google's test ad unit for that platform instead of the entered production unit ID; it does not run SDK unit tests or replace the App ID.

## Format

| `AdFormat` | How to show |
|---|---|
| `Banner` |  `BannerView` anchored adaptive or 320x50 |
| `MRec` | `BannerView` 300x250 |
| `Interstitial`, `Rewarded`, `RewardedInterstitial`, `AppOpen` | Google full-screen format |
| `NativeInterstitial`, `NativeAppOpen`, `NativeEndCard` |  `FullScreenAd` of `com.riseon.ads.admob.native`  |
| `NativeCollapsible` |  `HalfScreenAd` of `com.riseon.ads.admob.native`  |
| `NativeInFeed`, `NativeMRec` |  `RectAd` of `com.riseon.ads.admob.native`  |

Each format has its own ad unit id for Android and iOS. If the box is empty on any platform, that format will not load on that platform (there is an error log). The location, banner style and native close button are located in the **Formats** section of the page (README `com.riseon.ads` ); AdMob's **Formats** section holds the unit id of each format, the native format has an additional **Cache Size**.

## Things to know

- SDK events arrive on the SDK thread ( `RaiseAdEventsOnUnityMainThread` off), so that the AdMob interstitial connects to the native end card in `AdChain` .
- iOS: mediation calls `MobileAds.SetiOSAppPauseOnBackground(true)` , so that Unity stops under a full-screen ad like on Android (where the ad's Activity gets focus and Unity stops).
- Rewarded and rewarded interstitial on iOS: plugin brings the reward event to the Unity thread, sometimes after the closing event. Mediation waits for a frame after closing before reporting completion, and on iOS these formats do not have the following step in `AdChain` .
- Google's full-screen ad is overdue (1 hour, app open 4 hours), then `IsReady` returns `false` and downloads a new ad.
- Native MRec and in-feed: each game box created is a separate `RectAd` , on that format's repository. The disabled cell does not keep the ad that has not appeared: that ad is stored in another cell; The ad has just appeared for less than 4 seconds, then stays until the next pop-up of that same cell. Each format adds a `RectAd` that is never displayed, created at startup, so that the inventory has ads available before the game creates the first box.
- Each native format has a **Cache Size** box in its section: the number of ad formats kept by the repository. Default 1; collapsible 2, because the collapsible chain needs an ad for each step; in-feed increases when a screen displays many cells at the same time.
- All native formats with the same ad unit id and the same mute mode share the same loaded ad store, keeping the largest number in their **Cache Size**: ads that do not fit in one box are still available for another box or format (see [Native AdMob Cache and errors ](https://github.com/riseongamestudio/Ads/blob/main/AdMob.Native/Runtime/README.md#cache-and-errors) ).
- Consent: children → `AgeRestrictedTreatment.Child` ; Do not allow data to be sold → extra `rdp=1` . The SDK personalization section reads itself from the saved TCF UMP string.
- The **Test** button of each unit id box uses the demo unit Google announced ([Android ](https://developers.google.com/admob/android/test-ads) , [iOS ](https://developers.google.com/admob/ios/test-ads) ): banner uses anchored adaptive units, MRec uses fixed unit banners, all native formats use native unit images. Do not use Google's native video unit: on a real iPhone, if the in-feed box cannot contain MediaView 120, the unit stops filling (see [Cache and errors of Native AdMob ](https://github.com/riseongamestudio/Ads/blob/main/AdMob.Native/Runtime/README.md#cache-and-errors) ). Demo unit can run with the app's real App ID.

## Setting of SDK

Under mediation on the **RiseOn > Ads** page shows:

| Item | Meaning |
|---|---|
| App ID | App id AdMob of the project, Android and iOS. It's the box on the **RiseOn > Consent** page (pack `com.riseon.consent` ): every edit is the same, and the Consent pack records it in the settings file of Google Mobile Ads |
| Next-Gen SDK | Google's "Upgrade to the GMA Next-Gen SDK", Android only |
| Background Init, Background Loading | Contrast with Google's "Disable initialization optimization" and "Disable ad loading optimization". |
| Gradle Fixes, Coroutines Fix | "Enable Gradle build pre-processor" and "Enable kotlinx.coroutines packaging option" from Google |

These boxes read and write directly to the Google Mobile Ads settings file (Assets > Google Mobile Ads > Settings), there is no separate version. The file's request for tracking box does not appear: that sentence is written by the Consent pack, and that box must be empty; The Consent page has a **Clear it** button, and the iOS build stops without clearing it.

## Network

The **Networks** subsection of mediation (pre-folded) lists Google's mediation adapters. Each network is a package `com.google.ads.mobile.mediation.*` on OpenUPM.

- If the Ads page opens without a list, pack will immediately find those packages in every manifest registry, even if the item is still folded. Unity compile loses the list; pack is found again when the page opens or when the Networks bar appears on the page. ↻ button on the search bar again. Manifest must have OpenUPM with scope `com.google` (the Requirements section already needs it); If not, the registry entry is missing.
- Each line: network name; version in project, or **Not installed**; When a newer version is available, add an arrow to that version, for example `7.2.2 → 7.3.0` .
- Button at the end of the line: **Install** when not installed, **Update** when there is a newer version, **Uninstall** when the manifest records that package directly. **Update All** on the bar updates all old adapters in one request; dimmed when there are no old adapters.
- Select multiple lines: click on an empty line to select that line alone, click again to deselect; Ctrl (macOS: Cmd) adds or removes each line; Shift selects the entire range from the previous line, Ctrl+Shift adds that range to the currently selected lines. When an item is open and has two or more lines selected, the bar replaces **Update All** with buttons for them: **Install n** (line not installed), **Update n** (line with newer version), **Uninstall n** (line uninstalled), each button appears only when there is a matching line; tooltip lists names. Install and update to the latest version. Each node sends a request for every row. After clicking, deselect.
- Select version: **Install** opens a list (with search box) of all Unity-compatible versions of the project that the registry has, newest on top and pre-selected; If you choose a version, install the correct version. If the adapter has been installed, click on the word version (with a ▾ mark) to open the same list and change to another, older version; While changing, the version text rotates in place (hover over the running text, like **Changing Pangle to 7.2.1**), and the current version in the project appears in the list. If the adapter is installed but cannot be found (for example offline), the word version does not have ▾.
- Install, update and uninstall via Package Manager. While waiting, the button just clicked rotates in place (hover the mouse over to record a running action, like **Installing Pangle**), and all the install and uninstall buttons on the page fade; Once done, Unity compiles again. Error, Console reports `<operation> failed: …` , like `Updating Pangle failed: …` .
- OpenUPM's package does not have a signature, so after installing Unity, the **Missing Signature** box appears. That's Unity's box, not the pack's.
- If the registry cannot be found (e.g. offline), the entry shows an error and only the installed adapters remain, not the new version.

## Components

| Component | Audience |
|---|---|
| [Runtime](Runtime) | Dev maintains adapter and callback SDK |
| [Editor](Editor) | Dev configures SDK, network and errors before build |
| [Core](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) | Dev integrates manager, format and ad chain |

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

Dev configures Ads initialization schedule in Bootstrap 3.0.9 profile. This adapter keeps its own mediation and SDK configuration; Core's Ads step initializes the selected mediations. Dev waits for `AdsSdk.Boot.WhenReady()` after activating boot to read the general results.

## License

MIT; see [LICENSE.md](LICENSE.md).



Git URL: `https://github.com/riseongamestudio/Ads.git?path=/AdMob`.
Local directory: `file:D:/path/to/Ads/AdMob`.
