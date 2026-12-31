# Change log

## [6.0.0] - 2026-12-31

### Changed

- **Breaking:** requires the Ads Core loaded-ad contract. `AdsSdk.Loaded` now carries format, mediation, network and the SDK's per-ad identifier.

## [5.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Ads 13, and with it RiseOn.Bootstrap 9.

## [4.0.0] - 2026-12-23

- **Breaking:** reports failures as `ResultError`, so it needs the RiseOn.Ads that does.
- Keep native placements' callbacks on the native thread, which the chain needs while Unity is paused.

## [3.0.33] - 2026-12-19

- Align AdMob with served Ads Core 10.0.15 and native 6.0.27.

## [3.0.9] - 2026-12-18

- Release with the Odin Inspector 4 gate and Unity 6000.7 source baseline.

## [3.0.7] - 2026-12-18

- Release against served Ads 10.0.3 and Native 6.0.4.

Any significant changes to `com.riseon.ads.admob` are noted here. Formatted according to [Keep a Changelog ](https://keepachangelog.com/en/1.1.0/) , numbered according to [Semantic Versioning ](https://semver.org/) .

## [3.0.4] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.ads.admob@3.0.0`: the package ID remains `com.riseon.ads.admob`. Use namespace `RiseOn.Ads.AdMob`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


## [1.2.8] - 2026-12-08

### Bug fix

- Developer installs into a clean project and receives Ads Core 8.0.1 with full Unity module; Declare Runtime/Editor dependencies for direct use.


## [1.2.7] - 2026-12-08


### Change

- Upgrade Ads Core dependency to 8.0.0 and compile RiseOn dependencies to the correct version; dev configures Ads schedule in Bootstrapper 4.0.0 profile. The adapter does not add BootStep or change the public API.

## [1.2.6] - 2026-12-07

### Change

- Developer installs Utils 5.1.3 according to README table; The Ads page of Project Settings removes the long ellipsis label from the narrow window and keeps the full name in the tooltip.

## [1.2.5] - 2026-12-06

### Change

- Developer uses adapter with Ads 7.0.0, AdMob.Native 5.1.1 and Utils 5.1.1; Developer initiates mediation via AdsSdk.Boot, canceling the attempt will stop the waiter SDK.

## [1.2.4] - 2026-12-05

### Change

- Devs using AdMob install Ads Core from 6.0.0, Native AdMob from 5.0.0 and Utils from 5.0.0 to receive new RemoteConfig integration and support for desktop/WebGL builds without running the SDK.
- The developer configures the cache or checks the video's missing fill error by opening a link to the Cache and errors section in Native AdMob's Runtime README, even when only reading the native AdMob package.


## [1.2.3] - 2026-12-05

### Fix

- The native preview comment reader adapter maintainer shares the same sorting order with the Core placeholder and screen, matching the current three-field mapping.

## [1.2.2] - 2026-12-04

### Implementation update

- Devs read the Core instructions via the GitHub link when opening a separate package from the tarball.

- Adapter maintainers use static local for the helper an owner and const PascalCase, keeping callback and retry order.
- Maintainers receive source C# canonical in Git and archives, regardless of core.autocrlf.
- Maintainers use tooling and workflow to pin and approve revisions, checking the package year before release; manifest has the repository in the correct directory and README has the installation block marked.

### Change

- Dev installs AdMob.Native at least 4.0.0; The Ads page and native build checker share the same Standard/Next-Gen checker on Android. Dev uses the Use Standard button to edit the configuration.

- The maintenance developer reads the network row creation helper right in the Package Manager poll operation; The static helper receives the explicit catalog and holds the correct unsubscribe delegate.

- Dev sees the Android option group clearly. Android build blocked when native bridge installed with GMA Next-Gen; Use Standard button edits SDK selection with Undo. Poll network holds the correct delegate to unsubscribe.
- Dev upgraded Ads Core dependency to major version 5.0.0 and Utils to 3.0.0; See the upgrade instructions for those two packages.
- Dev uses a separate format section to change the attribute to `AdFormatSection(title, nameof(unitMember), order)` ; Do not change the serialized data key.

## [1.2.1] - 2026-11-29

### Change

- Depends on `com.riseon.ads.admob.native` 3.1.0: the text of the rectangular box is fully visible, the icon stands in place of the image when the ad does not have an image that fits. See the CHANGELOG of that package.

## [1.2.0] - 2026-11-27

Need `com.riseon.ads` 4.0.0: this version adapter does not run with Core 3.0.0.

### Change

- According to new `com.riseon.ads` : mediation's `Show` receives `close` .
- Fullscreen native sets the close button according to the `close` of the current instance, no longer reads **Close** from the Formats section; color according to device theme, adapter no longer transmits color.
- Depends on the same release: `com.riseon.ads` 4.0.0, `com.riseon.ads.admob.native` 3.0.0.

## [1.1.0] - 2026-11-26

Need `com.riseon.ads` 3.0.0: this version adapter does not run with Core 2.0.0.

### Change

- According to the new `com.riseon.ads` : `Show` of mediation receives placement.
- Placement of the most recent show of each format goes with `AdImpression.Placement` , even for native.
- Native app open and native end card use `com.riseon.ads.admob.native` 's own layout ( `FullScreenLayout.AppOpen` , `EndCard` ); native interstitial holds `Interstitial` .
- In the Networks section, the button you just clicked (or the version text you just selected) rotates in place while Package Manager runs, replacing the spinning line at the beginning of the section.
-  `Editor/MediationIcon.png` : AdMob logo, Core draws it on the fake ad in Editor.
- Depends on the same release: `com.riseon.ads` 3.0.0, `com.riseon.ads.admob.native` 2.1.0 (requires `FullScreenLayout` ), `com.riseon.utils` 2.0.0.

## [1.0.1] - 2026-11-20

### Change

- Need Unity 6000.3, the version being used for development, instead of 6000.0, which has never been tried: `package.json` records `unity` , so Package Manager does not install the package into the older Unity project.
- RiseOn depends on the same release: `com.riseon.ads` 2.0.0, `com.riseon.ads.admob.native` 2.0.1, `com.riseon.utils` 1.0.18.

## [1.0.0] - 2026-11-20

First version.
