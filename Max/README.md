# RiseOn.Ads.Max

AppLovin MAX mediation for `com.riseon.ads`.

Package `com.riseon.ads.max`, namespace `RiseOn.Ads.Max`, mediation id `max`.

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
| `com.riseon.core` | Automatic, RiseOn registry | MAX sections on the Ads page |
| `com.applovin.mediation.ads` | Automatic, AppLovin MAX registry | AppLovin MAX SDK |
| `com.riseon.consent` | Automatic, RiseOn registry | Child Directed setting, checked before a build |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.unity.modules.imgui` | Automatic, built into Unity | Editor settings pages |
| `com.unity.modules.unitywebrequest` | Automatic, built into Unity | Used by the MAX SDK |

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] },
    { "name": "AppLovin MAX", "url": "https://unity.packages.applovin.com/", "scopes": ["com.applovin"] }
  ],
  "dependencies": {
    "com.riseon.ads.max": "6.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Ads.git?path=/Max`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.ads.max": "file:D:/path/to/Ads/Max"`. Keep the registries above: the dependencies come from them.

## Overview

Every successful banner load or refresh, MRec, interstitial, rewarded and app open load raises `AdsSdk.Loaded` with `AdInfo.NetworkName` and `CreativeIdentifier`. The id is empty when the mediated network does not supply a creative id; support varies by network and format. See [MAX creative identifiers](https://legacy-support.axon.ai/en/max/unity/overview/advanced-settings/#creative-id-and-network-name).

You use this adapter through Ads Core: Core waits for consent, picks a mediation in the order you set for each format, and starts the Ads manager. Maintainers change the settings conversion and SDK callbacks in Runtime.

## Quick start

Open **RiseOn > Ads** and enter the **SDK Key** in the AppLovin settings shown there, plus the Android and iOS ad unit IDs for each format you need. The SDK Key is stored in AppLovin's settings; ad unit IDs are set per platform.

In **Formats**, choose the mediation order for each format you need; an empty list turns that format off. Fix the errors shown at the top of the Ads page before you build. Request ads through the Ads manager described in the [Ads Core guide](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md).

These ad unit fields have no per-platform **Test** toggle like the ones with vendor test units (for example AdMob's). Open MAX's **Mediation Debugger** through `AdsDebugger` to inspect the SDK integration; that does not select a test ad unit.

This adapter needs no code. To check that it works, add it to a format under **Formats**, build to a device and show that format from **AdsDebugger**.

## Format

`Banner`, `MRec`, `Interstitial`, `Rewarded`, `AppOpen`. Each format has its own ad unit ID for Android and iOS.

## Things to know

- SDK events arrive on the SDK thread (`InvokeEventsOnUnityMainThread = false`), so a MAX ad can be the first step of an `AdChain`. MAX must be called from Unity's thread, so it cannot be a later step.
- Consent: the adapter sets `SetHasUserConsent` and `SetDoNotSell` from the consent result.
- Child-directed games (Child Directed in RiseOn > Consent): AppLovin's terms forbid starting its SDK for children. The Ads page shows an error, a build that uses MAX fails, and the adapter does not start and logs the error. Remove MAX from that game's priority lists.
- MAX reports revenue in USD.
- The placement you pass for a full-screen ad goes into `MaxSdk.Show…`, so the MAX dashboard splits data by that placement.

## SDK settings

The mediation section on the **RiseOn > Ads** page reads and writes the SDK file `AppLovinSettings` directly:

| Item | Meaning |
|---|---|
| SDK Key | From the MAX dashboard: Account > General > Keys |
| Ad Review | AppLovin's "Enable MAX Ad Review" |
| AdMob App ID | The AdMob app ID that MAX's Google adapter needs. It is the same box as on the **RiseOn > Consent** page, and Consent writes it into `AppLovinSettings` |

**Turn off MAX's consent flow** (Integration Manager > Privacy Settings), or the ATT form and popup appear twice. While it is on, the **RiseOn > Consent** page shows an error with a **Turn it off** button, and the build stops.

**Build iOS libraries through CocoaPods.** Many AppLovin adapters name Swift package versions that External Dependency Manager cannot read, such as `8.2.1.0.0` and `{IOS_ADAPTER_VERSION}`. If EDM has Swift Package Manager on (Assets > External Dependency Manager > iOS Resolver > Settings), its resolve step fails after export and the Xcode project lacks the iOS libraries. The **RiseOn > Ads** page then shows an error naming those packages, and the iOS build stops until you turn EDM's Swift Package Manager off.

## Network

The **Networks** section of the mediation (folded by default) lists the networks from AppLovin's Integration Manager.

- Opening the Ads page reads the list from AppLovin's server, even with the section folded. A Unity compile drops it; it is read again when the page shows the Networks bar. The ↻ button reads it again too. If it cannot be read, you are told to check your connection.
- Each row: network name and the adapter version per platform, for example `Android 25.5.0.0, iOS 13.13.0.6`, or **Not installed**, with an arrow to a newer version when AppLovin reports one. A tooltip on the name appears when AppLovin reports that the adapter does not work with the MAX plugin in the project.
- **Install**, **Update**, **Uninstall**, **Update All** and the buttons for selected rows do not change packages themselves: each opens AppLovin's Integration Manager, where you install, update or remove adapters.
- Selecting rows: click a row to select only it, click again to deselect; Ctrl (macOS: Cmd) adds or removes one row; Shift selects the range from the last clicked row, Ctrl+Shift adds that range.
- AppLovin packages are unsigned, so after an install Unity shows its **Missing Signature** box. It is Unity's, not the pack's.
- You cannot choose a version here: the Integration Manager offers only the latest of each adapter.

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
