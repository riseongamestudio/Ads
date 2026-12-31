# RiseOn.Ads.LevelPlay

Unity LevelPlay mediation for `com.riseon.ads`.

Package `com.riseon.ads.levelplay`, namespace `RiseOn.Ads.LevelPlay`, mediation id `levelplay`.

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
| `com.riseon.core` | Automatic, RiseOn registry | LevelPlay sections on the Ads page |
| `com.unity.services.levelplay` | Automatic, Unity registry | LevelPlay SDK (shown as "Ads Mediation") |
| `com.riseon.consent` | Automatic, RiseOn registry | Consent before the SDK starts |
| `com.cysharp.unitask` | Automatic, OpenUPM registry | Async API |
| `com.unity.modules.androidjni` | Automatic, built into Unity | Android bridge |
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
    "com.riseon.ads.levelplay": "6.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Ads.git?path=/LevelPlay`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.ads.levelplay": "file:D:/path/to/Ads/LevelPlay"`. Keep the registries above: the dependencies come from them.

## Overview

Every successful banner load or refresh, MRec, interstitial and rewarded load raises `AdsSdk.Loaded` with the ad network and creative id. The Unity SDK's banner bridge omits `creativeId` from its serialized `LevelPlayAdInfo`, so banner and MRec ids are empty with that bridge. Full-screen ads use the native callback's creative id, which is empty when the network supplies none. See [LevelPlay AdInfo](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/levelplay-listener-adinfo-integration).

You use this adapter through Ads Core: Core waits for consent, picks a mediation in the order you set for each format, and starts the Ads manager. Maintainers change the settings conversion and SDK callbacks in Runtime.

## Quick start

Open **RiseOn > Ads** and enter LevelPlay's Android and iOS **App Key** and the ad unit IDs for each format. The adapter passes the current platform's App Key to `LevelPlay.Init`; there is no MAX-style SDK key.

In **Formats**, choose the mediation order for each format you need; an empty list turns that format off. Fix the errors shown at the top of the Ads page before you build. Request ads through the Ads manager described in the [Ads Core guide](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md).

The App Key and ad unit fields have no per-platform **Test** toggle like the ones with vendor test units (for example AdMob's). To test LevelPlay, open **Test Suite** through `AdsDebugger`. The first request only enables it for the next launch: close the app fully, reopen it, then open the suite again.

This adapter needs no code. To check that it works, add it to a format under **Formats**, build to a device and show that format from **AdsDebugger**.

## Format

`Banner` (adaptive or 320x50), `MRec` (300x250 banner), `Interstitial`, `Rewarded`. The app key and ad unit IDs are set separately for Android and iOS.

## Things to know

- LevelPlay's Unity API delivers events through the player loop, which the cover under a full-screen ad stops. So on Android and iOS, interstitial and rewarded go through the pack's bridge to LevelPlay's native API (`Plugins/Android/RiseOnAdsLevelPlay.androidlib`, `Plugins/iOS/ROLevelPlayFullScreenAd.m`): events arrive in order on the bridge's own thread (a serial queue on iOS), so these ads can use the cover and join an `AdChain`. Banner and MRec use Unity's API.
- Your placement name only goes into `AdImpression.Placement`; the pack shows ads with LevelPlay's default placement. Other placements on the LevelPlay dashboard, and their capping, do not apply. Capping on the default placement still applies, so leave it empty if only your manager should control spacing.
- LevelPlay does not guarantee the reward arrives before the close. The bridge holds a rewarded close for up to 1 second to wait for the reward.
- Unity stops under interstitial and rewarded ads because of the pack's cover. The adapter does not call `LevelPlay.SetPauseGame`: LevelPlay reads it only in its Unity API delegate, which the bridge replaces.
- Consent, all set before `LevelPlay.Init`: `SetGDPRConsent` when GDPR applies, `SetCCPA` from do-not-sell, `SetCOPPA` from the child setting. LevelPlay also reads the saved TCF string from UMP itself.
- LevelPlay reports revenue in USD.
- Test Suite: LevelPlay opens it only if `SetMetaData("is_test_suite", "enable")` ran before `LevelPlay.Init`. The first time on a device, the Test Suite entry in [`AdsDebugger`](https://github.com/riseongamestudio/Ads/blob/main/Core/Runtime/Debugger/README.md) only stores the `RiseOn.Ads.LevelPlay.TestSuite` flag in `PlayerPrefs`; on the next launch the pack sets the metadata before `Init` and the button opens the Test Suite.

A LevelPlay initialization error, with its code and message, reaches you through `AdsSdk.Boot`; **On failure** in the Ads boot step decides what happens next. The adapter does not count as initialized when the SDK reports an error.

## SDK settings

The mediation section on the **RiseOn > Ads** page reads and writes LevelPlay's two settings files directly:

| Item | Meaning |
|---|---|
| AD_ID Permission | Adds the AD_ID permission to the Android manifest; without it, Android 13 and later give no advertising ID |
| Adapter Debug, Integration Helper | LevelPlay's "Enable Adapter Debug" and "Enable Integration Helper" |
| AdMob Network | LevelPlay mediates AdMob ("AdMob Integration"). When on, **AdMob App ID** appears: the same box as on the **RiseOn > Consent** page, and Consent writes it into LevelPlay's file |

LevelPlay's own initialization setting and app key are not shown, because the adapter initializes LevelPlay with its own app key.

## Network

The **Networks** section of the mediation (folded by default) has a ↗ button that opens LevelPlay's Network Manager (**Ads Mediation > Network Manager**). Install and update LevelPlay adapters there; the pack cannot do it for you.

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
