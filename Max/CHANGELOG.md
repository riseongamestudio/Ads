# Change log

## [3.0.27] - 2026-12-19

- Align provider dependencies with served Ads 10.0.13, Core 8.0.19, and Odin Inspector 4.1.


## [3.0.13] - 2026-12-19

- Publish the corrected Unity 6.7 dependency closure with Odin Inspector 4.1.

Any significant changes to the package follow [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/).


## [3.0.11] - 2026-12-19

- Correct package metadata, source formatting, and the Odin Inspector 4.1 gate for Unity 6.7.

## [3.0.6] - 2026-12-18

- Release with the Odin Inspector 4 gate and Unity 6000.7 source baseline.

Any significant changes to `com.riseon.ads.max` are noted here. Formatted according to [Keep a Changelog ](https://keepachangelog.com/en/1.1.0/) , numbered according to [Semantic Versioning ](https://semver.org/) .

## [3.0.4] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.ads.max@3.0.0`: the package ID remains `com.riseon.ads.max`. Use namespace `RiseOn.Ads.Max`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


## [1.3.7] - 2026-12-08

### Bug fix

- Developer installs into a clean project and receives Ads Core 8.0.1 with full Unity module; Declare Runtime/Editor dependencies for direct use.
- Declare the Unity Web Request that AppLovin MAX SDK 8.6.5 uses but have not declared in the SDK manifest, so that the project can be compiled cleanly.


## [1.3.6] - 2026-12-08


### Change

- Upgrade Ads Core dependency to 8.0.0 and compile RiseOn dependencies to the correct version; dev configures Ads schedule in Bootstrapper 4.0.0 profile. The adapter does not add BootStep or change the public API.

## [1.3.5] - 2026-12-07

### Change

- Developer installs Utils 5.1.3 according to README table; The Ads page of Project Settings removes the long ellipsis label from the narrow window and keeps the full name in the tooltip.

## [1.3.4] - 2026-12-06

### Change

- Developer uses adapter with Ads 7.0.0, Consent 5.0.0 and Utils 5.1.1; Developer cancels attempt via Bootstrapper to stop waiter SDK.
- Developer builds desktop/WebGL are not blocked by Swift/iOS validators.

## [1.3.3] - 2026-12-05

### Change

- Devs using MAX install Ads Core from 6.0.0, Consent from 4.0.1 and Utils from 5.0.0 to receive new RemoteConfig integration and support for desktop/WebGL builds without running the SDK.
- The maintainer found a way to change the banner position right at the end of the format startup helper; The static local helper preserves the callbacks, retry and paid events SDK.


## [1.3.2] - 2026-12-05

### Fix

- The maintainer uses StartFullScreen in InitializeAsync.StartFormat and RetryAsync in HandleLoadFailed as local static, passing context; keep the order of SDK callback, retry and cancellation.

## [1.3.1] - 2026-12-04

### Implementation update

- Devs read the Core instructions via the GitHub link when opening a separate package from the tarball.

- Adapter maintainers use static local for single-owner helpers, hold registration/cancel callbacks, and initialize formats.
- Dev found the Swift Package Manager error with the Use CocoaPods button at the top of the Ads page.
- Maintainers receive source C# canonical in Git and archives, regardless of core.autocrlf.
- Maintainers use tooling and workflow to pin and approve revisions, checking the package year before release; manifest has the repository in the correct directory and README has the installation block marked.

### Fix

- Dev using MAX with Child Directed shows an error at the top of the Ads page, there is a button to open Consent; prebuild correctly blocks targets that are using MAX. Target or mediation that is off are not blocked by this check.

### Upgrade

- Dev raises the minimum Consent to **3.1.0** so that Editor MAX reads `ConsentBuildSettings.ChildDirected` before building. Core still requires at least Consent 3.0.0.

### Change

- Maintenance developers read Networks' helper right during use; The local helper is static and receives context explicitly.

- Report Loaded/LoadFailed to Banner and MRec, keeping the original error code. Dev sees SPM error, SDK key and format ID are enabled at the top of the Ads page; build only suppresses errors of the target being built.
- Dev upgraded Ads Core dependency to major version 5.0.0 and Utils to 3.0.0; See the upgrade instructions for those two packages.
- Dev uses a separate format section to change the attribute to `AdFormatSection(title, nameof(unitMember), order)` ; Do not change the serialized data key.

## [1.3.0] - 2026-11-29

### Added

- iOS build stops when External Dependency Manager enables Swift Package Manager but AppLovin adapter writes unreadable version of Swift package EDM (like `8.2.1.0.0` , `{IOS_ADAPTER_VERSION}` ): EDM fails after export and Xcode project lacks iOS libraries. The **RiseOn > Ads** page reports an error under mediation MAX with the **Use CocoaPods** button.

## [1.2.0] - 2026-11-27

Need `com.riseon.ads` 4.0.0: this version adapter does not run with Core 3.0.0.

### Change

- According to new `com.riseon.ads` : mediation's `Show` receives `close` .
- Depends on `com.riseon.ads` 4.0.0.

## [1.1.0] - 2026-11-26

Need `com.riseon.ads` 3.0.0: this version adapter does not run with Core 2.0.0.

### Change

- According to the new `com.riseon.ads` : `Show` of mediation receives placement.
- Placement of the show goes to `MaxSdk` ( `ShowInterstitial` , `ShowRewardedAd` , `ShowAppOpenAd` ) and returns to `AdImpression.Placement` from `AdInfo.Placement` .
- In the Networks section, the button just pressed rotates in place during installation and uninstallation, replacing the rotating line at the beginning of the section ( `PackageJobs` of `com.riseon.utils` 2.0.0).
-  `Editor/MediationIcon.png` : MAX logo, Core draws it on the fake ad in Editor.
- Depends on the same release: `com.riseon.ads` 3.0.0, `com.riseon.utils` 2.0.0.

## [1.0.1] - 2026-11-20

### Change

- Need Unity 6000.3, the version being used for development, instead of 6000.0, which has never been tried: `package.json` records `unity` , so Package Manager does not install the package into the older Unity project.
- RiseOn depends on the same release: `com.riseon.ads` 2.0.0, `com.riseon.utils` 1.0.18.

## [1.0.0] - 2026-11-20

First version.
