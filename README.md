# RiseOn Ads

RiseOn's advertising packages for Unity. Each folder is a separate UPM package, installed and versioned on its own.

| Directory | Package | Content |
|---|---|---|
| [Core](Core/README.md) | `com.riseon.ads` | The base pack: `AdsSdk.Boot` started by Bootstrap after the consent flow of `com.riseon.consent`, settings in Project Settings, your game's manager class (`IAdsManager`, or `DefaultAdsManager` if you have none), the mediation interfaces, priority lists (local or from Remote Config), full-screen and collapsible chains, the native full-screen cover and fake ads in the Editor |
| [AdMob](AdMob/README.md) | `com.riseon.ads.admob` | AdMob mediation: banner, MRec, interstitial, rewarded, rewarded interstitial, app open, and the native ads of `com.riseon.ads.admob.native` |
| [AdMob.Native](AdMob.Native/README.md) | `com.riseon.ads.admob.native` | AdMob native ads: full-screen, half-screen (collapsible) and slots your game places (in-feed, MRec). Also has a placement API you can use directly; the Editor preview uses the renderer from Core |
| [Max](Max/README.md) | `com.riseon.ads.max` | AppLovin MAX mediation: banner, MRec, interstitial, rewarded, app open |
| [LevelPlay](LevelPlay/README.md) | `com.riseon.ads.levelplay` | Unity LevelPlay mediation: banner, MRec, interstitial, rewarded |

Install `com.riseon.ads` and the adapters of the networks you use. Installing an adapter also installs that network's SDK, as its `package.json` lists.

## Dependency

Install [Odin Inspector](https://odininspector.com) in your project before any package in the table.

| Package | Main dependencies, resolved automatically from `package.json` | Install manually |
|---|---|---|
| `com.riseon.ads` | `com.riseon.bootstrap`, `com.riseon.consent`, `com.riseon.core`, `com.riseon.serialization`, `com.cysharp.unitask`, `com.unity.ugui`, `com.unity.modules.uielements` | [Odin Inspector](https://odininspector.com) |
| `com.riseon.ads.admob` | `com.riseon.ads`, `com.riseon.ads.admob.native`, `com.riseon.core`, `com.google.ads.mobile` | |
| `com.riseon.ads.admob.native` | `com.riseon.ads`, `com.google.ads.mobile`, `com.unity.ugui` | |
| `com.riseon.ads.max` | `com.riseon.ads`, `com.riseon.core`, `com.applovin.mediation.ads`, `com.riseon.consent` | |
| `com.riseon.ads.levelplay` | `com.riseon.ads`, `com.riseon.core`, `com.unity.services.levelplay` | |

For minimum versions and what each dependency does, see the [Core README](Core/README.md#requirements) or the adapter's README.

Scoped registries you need:

| Registry | URL | Scope |
|---|---|---|
| RiseOn | `https://upm.riseongamestudio.com` | `com.riseon` |
| OpenUPM | `https://package.openupm.com` | `com.google`, `com.cysharp` |
| AppLovin MAX (only when using MAX) | `https://unity.packages.applovin.com/` | `com.applovin` |

To use Remote Config keys, install `com.riseon.remoteconfig`; Core detects it, both in the settings page and at runtime. Desktop and WebGL builds can keep the Ads packages without any mobile ID: on an unsupported platform, Core and the native AdMob pack each log an error when they initialize, and no ad SDK runs.

## Release

Tags are prefixed with the package name: `com.riseon.ads/12.0.0`, `com.riseon.ads.admob/5.0.0` ...

## License

MIT; see [LICENSE.md](LICENSE.md).
