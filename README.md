# RiseOn Ads

RiseOn's advertising package for Unity. Each folder is a separate UPM package, installed and versioned independently.

| Directory | Package | Content |
|---|---|---|
| [Core](Core/README.md) | `com.riseon.ads` | Developer configures `AdsSdk.Boot` in Bootstrapper to initialize according to Project Settings, game manager class ( `IAdsManager` ), if not then `DefaultAdsManager` , interface mediation, priority list (local or from Remote Config), launch after consent stream of `com.riseon.consent` , full-screen sequence, collapsible sequence, native screen, fake ad in Editor |
| [AdMob](AdMob/README.md) | `com.riseon.ads.admob` | Mediation AdMob: banner, MRec, interstitial, rewarded, rewarded interstitial, app open and native ads of `com.riseon.ads.admob.native`  |
| [AdMob.Native](AdMob.Native/README.md) | `com.riseon.ads.admob.native` | AdMob's native ads: full-screen, half-screen (collapsible), game reservation rectangular box (in-feed, MRec). Private placement API; preview uses renderer from Core |
| [Max](Max/README.md) | `com.riseon.ads.max` | Mediation AppLovin MAX: banner, MRec, interstitial, rewarded, app open |
| [LevelPlay](LevelPlay/README.md) | `com.riseon.ads.levelplay` | Mediation Unity LevelPlay: banner, MRec, interstitial, rewarded |

The game installs `com.riseon.ads` and the adapters of the networks it uses. Installing the adapter means pulling that network's SDK according to `package.json` .

## Dependency

Developers who install any package in the table must install [Odin Inspector ](https://odininspector.com) into the project first.

| Package | Resolved automatically from `package.json`  | Install manually |
|---|---|---|
| `com.riseon.ads` | `com.riseon.bootstrapper`, `com.riseon.consent`, `com.riseon.utils`, `com.riseon.serializables`, `com.cysharp.unitask`, `com.unity.ugui`, `com.unity.modules.uielements` | [Odin Inspector](https://odininspector.com) |
| `com.riseon.ads.admob` | `com.riseon.ads`, `com.riseon.ads.admob.native`, `com.riseon.utils`, `com.google.ads.mobile` | |
| `com.riseon.ads.admob.native` | `com.riseon.ads`, `com.google.ads.mobile`, `com.unity.ugui` | |
| `com.riseon.ads.max` | `com.riseon.ads`, `com.riseon.utils`, `com.applovin.mediation.ads`, `com.riseon.consent` | |
| `com.riseon.ads.levelplay` | `com.riseon.ads`, `com.riseon.utils`, `com.unity.services.levelplay` | |

Developers see the minimum version table and the purpose of each dependency in the README of [Core ](Core/README.md#requirements) or the corresponding adapter in the table above.

Scoped registry needs:

| Registry | URL | Scope |
|---|---|---|
| RiseOn | `https://upm.riseongamestudio.com` | `com.riseon` |
| OpenUPM | `https://package.openupm.com` | `com.google`, `com.cysharp` |
| AppLovin MAX (only when using MAX) | `https://unity.packages.applovin.com/` | `com.applovin` |

Dev uses remote key to install `com.riseon.remoteconfig` from 2.0.0 or higher; Core itself recognizes this package for both picker and runtime. Dev build desktop or WebGL retains Ads packages without configuring mobile ID; Core and Native AdMob packs each log an error when initializing and not running the ad SDK on unsupported players.

## Release

Tag has package name prefix: `com.riseon.ads/1.0.0` , `com.riseon.ads.admob/1.0.0` ...

## License

MIT; see [LICENSE.md](LICENSE.md).
