# RiseOn.Ads.LevelPlay

Mediation Unity LevelPlay for `com.riseon.ads`.

Package `com.riseon.ads.levelplay`, namespace `RiseOn.Ads.LevelPlay`, mediation id `levelplay`.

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
| `com.unity.modules.androidjni` | 1.0.0 | Runtime Android Java Bridge |
| `com.unity.modules.imgui` | 1.0.0 | Inspector and configuration page in Editor |


| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 | | Version being used for development |
| [Odin Inspector](https://odininspector.com) | Install manually from Asset Store | LevelPlay sections on the Ads page |
| `com.riseon.ads` 3.0.6 | Resolved automatically from `package.json`  | The advertising core that the adapter plugs into |
| `com.riseon.core` 8.0.0 | Resolved automatically from `package.json`  | LevelPlay sections on the Ads page |
| `com.unity.services.levelplay` 9.5.1 | Resolved automatically from `package.json` , from the Unity Registry (display name "Ads Mediation") | LevelPlay SDK |

"Auto-install" means Package Manager automatically gets the version from the Unity Registry and the registry declared in the manifest, even when installing the package using git URL. Odin is not available on UPM so it must be installed into the project first. Without Odin, the project reports an error from `RiseOn.Ads.LevelPlay.Requirements` .

## Installation

**Registry RiseOn** (recommended): add RiseOn registry with scope `com.riseon` , and OpenUPM with scopes `com.cysharp` , `com.google` (dependency of `com.riseon.ads` ), to `Packages/manifest.json` , then add package:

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
    "com.riseon.ads.levelplay": "3.0.26"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: dependencies are still taken by version from the registry, so the manifest needs OpenUPM as in the example above; `com.riseon.core` , `com.riseon.consent` , `com.riseon.serialization` and `com.riseon.ads` are obtained from the RiseOn registry, or installed using git URL first in this order. Then *Package Manager → + → Add package from git URL*:
    "com.riseon.ads.levelplay": "3.0.26"

```
https://github.com/riseongamestudio/Ads.git?path=/LevelPlay
```

    "com.riseon.ads.levelplay": "3.0.26"

## Overview

Integrating developers use this adapter via Ads Core: Core waits for consent, selects mediation according to the order of each format and starts the Ads manager. Dev maintains the adapter and fixes configuration transitions and SDK callbacks in Runtime.

## Quick start

Open **RiseOn > Ads** and configure LevelPlay's Android and iOS **App Key** and per-format ad unit IDs. The adapter passes the selected platform's App Key to `LevelPlay.Init`; it does not use a MAX-style SDK key.

In **Formats**, choose the mediation order for each required format; an empty list disables that format. Fix the configuration errors shown at the top of the Ads page before building. Use the Ads manager described in the [Ads Core guide](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) to request ads.

This adapter's App Key and ad unit fields do not expose the per-platform **Test** toggle used by fields with vendor test-unit IDs, such as AdMob's. For LevelPlay testing, open **Test Suite** through `AdsDebugger`. The first request enables the suite for the next app launch; fully close and reopen the app, then open the suite again.

## Format

 `Banner` (adaptive or 320x50), `MRec` (banner size 300x250), `Interstitial` , `Rewarded` . Separate app key and ad unit id for Android and iOS.

## Things to know

- Unity's LevelPlay API routes all events through the player loop, but the screen below the full-screen ad stops the player loop. Interstitial and rewarded on Android and iOS therefore go through the pack's bridge to LevelPlay's native API ( `Plugins/Android/RiseOnAdsLevelPlay.androidlib` , `Plugins/iOS/ROLevelPlayFullScreenAd.m` ): events arrive in order on the bridge's own thread (iOS: sequential queue), so the ad has a cover and is connected to the other steps in `AdChain` . Banner and MRec still use Unity's API.
- Placement game transfer when currently ad only comes with `AdImpression.Placement` ; pack shows ads with LevelPlay's default placement. Other placements on the LevelPlay dashboard (and their capping) do not apply; The capping set for the default placement still applies, so leave it blank so that the spacing is only decided by the manager class.
- LevelPlay does not guarantee rewards to arrive before the closing event. The bridge holds the rewarded close event for up to 1 second waiting for the reward.
- Unity stops under interstitial and is rewarded thanks to the pack's cover. The `LevelPlay.SetPauseGame` flag is deprecated: LevelPlay only reads it in the Unity API delegate, which the bridge replaces that delegate.
- Consent: `SetGDPRConsent` when GDPR applies, `SetCCPA` according to do-not-sell, `SetCOPPA` according to child settings, all before `LevelPlay.Init` . LevelPlay also reads the saved TCF UMP string itself.
- LevelPlay revenue is reported in USD.
- Test Suite: LevelPlay opens it only when `SetMetaData("is_test_suite", "enable")` runs before `LevelPlay.Init` . The Test Suite node in [ `AdsDebugger` ](https://github.com/riseongamestudio/Ads/blob/main/Core/Runtime/Debugger/README.md) for the first time on a machine only stores the `RiseOn.Ads.LevelPlay.TestSuite` flag in `PlayerPrefs` ; Next time you open the app, pack puts that metadata before `Init` and the Test Suite open button.

Developer received LevelPlay initialization error via `AdsSdk.Boot` , including original code and message. Developers use Bootstrap's Retry after editing the app key or connecting; The adapter did not complete successfully when the SDK reported an initialization error.

## Setting of SDK

Under mediation on the **RiseOn > Ads** page appear, read and write directly to two LevelPlay settings files:

| Item | Meaning |
|---|---|
| AD_ID Permission | Add AD_ID permission to Android manifest; Without it, Android 13 and above will not allow advertising id |
| Adapter Debug, Integration Helper | "Enable Adapter Debug" and "Enable Integration Helper" of LevelPlay |
| AdMob Network | LevelPlay mediates AdMob ("AdMob Integration"). When turned on, the **AdMob App ID** is displayed: it is the box on the **RiseOn > Consent** page, every edit is the same, and the Consent pack records it in LevelPlay's file |

LevelPlay's initialization and its app key are not shown, because the mediation initializes LevelPlay with the mediation's app key.

## Network

The **Networks** subsection of mediation (pre-folded) has a ↗ button on the bar, which opens LevelPlay's Network Manager (**Ads Mediation > Network Manager**). Installing and updating LevelPlay's adapter is done in that window: LevelPlay does not allow other packages to call its adapter installation.

## Components

| Component | Audience |
|---|---|
| [Runtime](Runtime) | Dev maintains adapter and callback SDK |
| [Editor](Editor) | Dev configures SDK, network and errors before build |
| [Core](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) | Dev integrates manager, format and ad chain |

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

Dev configures Ads initialization schedule in Bootstrap 3.0.6 profile. This adapter keeps its own mediation and SDK configuration; Core's Ads step initializes the selected mediations. Dev waits for `AdsSdk.Boot.WhenReady()` after activating boot to read the general results.

## License

MIT; see [LICENSE.md](LICENSE.md).



Git URL: `https://github.com/riseongamestudio/Ads.git?path=/LevelPlay`.
Local directory: `file:D:/path/to/Ads/LevelPlay`.
