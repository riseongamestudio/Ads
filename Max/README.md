# RiseOn.Ads.Max

Mediation AppLovin MAX for `com.riseon.ads`.

Package `com.riseon.ads.max`, namespace `RiseOn.Ads.Max`, mediation id `max`.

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
| `com.unity.modules.unitywebrequest` | 1.0.0 | Runtime and Integration Manager of AppLovin MAX SDK |


| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 | | Version being used for development |
| [Odin Inspector](https://odininspector.com) | Install manually from Asset Store | MAX items on the Ads page |
| `com.riseon.ads` 3.0.6 | Resolved automatically from `package.json`  | The advertising core that the adapter plugs into |
| `com.riseon.consent` 7.0.2 | Resolved automatically from `package.json`  | The editor reads the Child Directed configuration to pre-check the build |
| `com.riseon.core` 8.0.0 | Resolved automatically from `package.json`  | MAX items on the Ads page |
| `com.applovin.mediation.ads` 8.6.5 | Resolved automatically from `package.json` , from the AppLovin registry | AppLovin MAX SDK |

"Auto-install" means Package Manager automatically gets the version from the Unity Registry and the registry declared in the manifest, even when installing the package using git URL. Odin is not available on UPM so it must be installed into the project first. Without Odin, the project reports an error from `RiseOn.Ads.Max.Requirements` .

## Installation

**Registry RiseOn** (recommended): add RiseOn registry with scope `com.riseon` , OpenUPM with scope `com.cysharp` , `com.google` (dependency of `com.riseon.ads` ), and AppLovin registry with scope `com.applovin` , to `Packages/manifest.json` , then add packages:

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
    },
    {
      "name": "AppLovin MAX",
      "url": "https://unity.packages.applovin.com/",
      "scopes": ["com.applovin"]
    }
  ],
  "dependencies": {
    "com.riseon.ads.max": "3.0.25"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: dependencies are still taken by version from the registry, so the manifest needs OpenUPM and the AppLovin registry as in the example above; `com.riseon.core` , `com.riseon.consent` , `com.riseon.serialization` and `com.riseon.ads` are obtained from the RiseOn registry, or installed using git URL first in this order. Then *Package Manager → + → Add package from git URL*:
    "com.riseon.ads.max": "3.0.25"

```
https://github.com/riseongamestudio/Ads.git?path=/Max
```

    "com.riseon.ads.max": "3.0.25"

## Overview

Integrating developers use this adapter via Ads Core: Core waits for consent, selects mediation according to the order of each format and starts the Ads manager. Dev maintains the adapter and fixes configuration transitions and SDK callbacks in Runtime.

## Quick start

Open **RiseOn > Ads** and configure the **SDK Key** in the embedded AppLovin settings, plus Android and iOS ad unit IDs for each required format. The SDK Key is stored in AppLovin's settings; the ad unit IDs are configured per platform.

In **Formats**, choose the mediation order for each required format; an empty list disables that format. Fix the configuration errors shown at the top of the Ads page before building. Use the Ads manager described in the [Ads Core guide](https://github.com/riseongamestudio/Ads/blob/main/Core/README.md) to request ads.

This adapter's ad unit fields do not expose the per-platform **Test** toggle used by fields with vendor test-unit IDs, such as AdMob's. Open MAX's **Mediation Debugger** through `AdsDebugger` to inspect the SDK integration; this is separate from selecting a test ad unit.

## Format

 `Banner` , `MRec` , `Interstitial` , `Rewarded` , `AppOpen` . Each format has its own ad unit id for Android and iOS.

## Things to know

- The SDK's event arrives on the SDK's thread ( `InvokeEventsOnUnityMainThread = false` ), so ad MAX is headed by a `AdChain` . MAX only calls the API on the Unity thread, so it doesn't come after any other step.
- Consent: `SetHasUserConsent` and `SetDoNotSell` according to general status.
- Game for children (Child Directed in RiseOn > Consent): Ads page reports an error with a button to open Consent and block building when the target uses MAX; The runtime also does not start and logs errors, because AppLovin's terms prohibit creating SDKs for children. Remove MAX from that game's priority list.
- MAX revenue is reported in USD.
- The game placement transmitted when displaying a full-screen ad goes into `MaxSdk.Show…` , so the MAX dashboard separates data according to that placement.

## Setting of SDK

Under mediation on the **RiseOn > Ads** page show, read and write directly to the SDK file `AppLovinSettings` :

| Item | Meaning |
|---|---|
| SDK Key | Get it from MAX dashboard: Account > General > Keys |
| Ad Review | "Enable MAX Ad Review" by AppLovin |
| AdMob App ID | App id AdMob that MAX's Google adapter needs. It's the box on page **RiseOn > Consent**: every edit is the same, and the Consent pack records it in `AppLovinSettings`  |

**MAX's Consent flow must be turned off** (Integration Manager > Privacy Settings), because it displays the ATT form and popup again. When it's on, the **RiseOn > Consent** page shows an error with a **Turn it off** button, and the build stops.

**Build iOS pulls libraries through CocoaPods.** Many AppLovin adapters write versions of Swift packages that External Dependency Manager cannot read, such as `8.2.1.0.0` and `{IOS_ADAPTER_VERSION}` . When EDM enabled Swift Package Manager (Assets > External Dependency Manager > iOS Resolver > Settings), its resolve step failed after export, and the Xcode project was missing iOS libraries. At that time, the top of the **RiseOn > Ads** page had an error with the names of those packages and the **Use CocoaPods** button (turn off EDM's Swift Package Manager), and the iOS build stopped.

## Network

The **Networks** subsection of mediation (pre-folded) is the network list in AppLovin's Integration Manager. If the Ads page is open without a list, the pack will be read immediately from AppLovin's server, even if the item is still folded. Unity compile loses the list; pack reads again when the page opens or when the Networks bar appears on the page. ↻ button on the readback bar.

- Each line: network name; The adapter version in the project depends on each platform, for example `Android 25.5.0.0, iOS 13.13.0.6` , or **Not installed**; When AppLovin reports a newer version, add an arrow to that version. The name has a tooltip when AppLovin reports that the adapter is not running with the MAX plugin in the project.
- Button at the end of the line: **Install** when not installed, **Update** when a newer version is available, **Uninstall** when installed. **Update All** on the bar updates all old adapters one by one, like **Upgrade All** of Integration Manager; dimmed when there are no old adapters.
- Select multiple lines: click on an empty line to select that line alone, click again to deselect; Ctrl (macOS: Cmd) adds or removes each line; Shift selects the entire range from the previous line, Ctrl+Shift adds that range to the currently selected lines. When the item is open and has two or more lines selected, the bar replaces **Update All** with buttons for them: **Install n** (line not installed), **Update n** (line with newer version), **Uninstall n** (line uninstalled), each button appears only when there is a matching line; tooltip lists names. Install and update to the latest version. Install and update run one after another as **Update All**; remove all lines in a request when the plugin is a package. After clicking, deselect.
- Installing and updating calls the Integration Manager installation function. The MAX plugin is in `Assets` , then that function loads and imports the adapter into `Assets` . MAX plugin is a package, the function writes the adapter's packages into the manifest, then the package sends a Package Manager request with those packages, to know when it is completed and the reason for the error.
- Uninstalling: plugins in `Assets` calls the Integration Manager's uninstall function; If a plugin is a package, pack sends a request to remove network packages that the manifest records directly (AppLovin's remove function removes their beta version, pack does not). Plugin is a package that if the network does not have any package in the manifest, its line does not have **Uninstall**.
- A plugin is a package, so while AppLovin's installation function resolves, the Editor does not respond (measured on a test project, installing Moloco: about 14 seconds); The button just pressed has been rotated before.
- AppLovin's package does not have a signature, so after installing Unity, the **Missing Signature** box appears. That's Unity's box, not the pack's.
- While waiting, the button just clicked rotates in place (hover the mouse over to record the running job) and all install and uninstall buttons on the page fade out. If a plugin is a package, if the request has an error, the Console reports `<operation> failed: …` , like `Installing Pangle failed: …` .
- Unable to select version: Integration Manager only brings the latest version of each adapter.
- If you can't read the list, it says check your network connection.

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



Git URL: `https://github.com/riseongamestudio/Ads.git?path=/Max`.
Local directory: `file:D:/path/to/Ads/Max`.
