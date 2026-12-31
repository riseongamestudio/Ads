# Change log

## [6.0.0] - 2026-12-31

### Changed

- **Breaking:** requires the Ads Core loaded-ad contract. `AdsSdk.Loaded` now carries format, mediation, network and the SDK's per-ad identifier.

## [5.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Ads 13, and with it RiseOn.Bootstrap 9.

## [4.0.0] - 2026-12-23

- **Breaking:** reports failures as `ResultError`, so it needs the RiseOn.Ads that does.
- The Android library compiles with the game's own SDK version, so a fresh Unity install needs no extra Android platform.

## [3.0.29] - 2026-12-19

- Align provider dependencies with served Ads 10.0.15 and Core 8.0.19.

## [3.0.6] - 2026-12-18

- Release with the Odin Inspector 4 gate and Unity 6000.7 source baseline.

Any significant changes to `com.riseon.ads.levelplay` are noted here. Formatted according to [Keep a Changelog ](https://keepachangelog.com/en/1.1.0/) , numbered according to [Semantic Versioning ](https://semver.org/) .

## [3.0.4] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.ads.levelplay@3.0.0`: the package ID remains `com.riseon.ads.levelplay`. Use namespace `RiseOn.Ads.LevelPlay`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


## [1.2.7] - 2026-12-08

### Bug fix

- Developer installs into a clean project and receives Ads Core 8.0.1 with full Unity module; Declare Runtime/Editor dependencies for direct use.


## [1.2.6] - 2026-12-08


### Change

- Upgrade Ads Core dependency to 8.0.0 and compile RiseOn dependencies to the correct version; dev configures Ads schedule in Bootstrapper 4.0.0 profile. The adapter does not add BootStep or change the public API.

## [1.2.5] - 2026-12-07

### Change

- Developer installs Utils 5.1.3 according to README table; The Ads page of Project Settings removes the long ellipsis label from the narrow window and keeps the full name in the tooltip.

## [1.2.4] - 2026-12-06

### Change

- Developer uses adapter with Ads 7.0.0 and Utils 5.1.1; Missing app key or error init callback returns exception keeping code/message for Ads Boot, instead of silent completion.

## [1.2.3] - 2026-12-05

### Change

- Dev uses LevelPlay to install Ads Core from 6.0.0 and Utils from 5.0.0 to receive new RemoteConfig integration and support for desktop/WebGL builds without running the SDK.
- The maintainer checks the unit ID and creates a banner right at the end of the format startup helper; context is passed explicitly, holding callback/load/retry/paid.


## [1.2.2] - 2026-12-05

### Fix

- The maintainer uses RetryAsync in FullScreenEvents.OnLoadFailed and PlacementOf in ReportPaid as static local; Keeps lifetime, locks reading placement and SDK callbacks.

## [1.2.1] - 2026-12-04

### Implementation update

- Devs read the Core instructions via the GitHub link when opening a separate package from the tarball.

- Dev opens the game when offline and keeps init waiting for the SDK error to retry automatically; late success initializes format. Destroy the token or Dispose cancels the task and removes the listener; terminal error keeps original code/message and init finishes fails.
- Android dev builds enable Minify Release to receive consumer rules for FullScreenAd and FullScreenAdListener from androidlib.
- Maintainers use static local at owner, rootNamespace, correct platform assembly name, and C# canonical source in Git/archive.
- Maintainers use tooling and workflow to pin and approve revisions, checking the package year before release; manifest has the repository in the correct directory and README has the installation block marked.

### Change

- Dev must turn off auto-init SDK for RiseOn to initialize after consent; The Ads page has a shortcut button with Undo. Build checks app key and ID according to target/format enabled. The Android/iOS bridge is in a separate assembly and compiled in the Editor; init error keeps both code and message.
- Dev upgraded Ads Core dependency to major version 5.0.0 and Utils to 3.0.0; See the upgrade instructions for those two packages.
- Dev uses a separate format section to change the attribute to `AdFormatSection(title, nameof(unitMember), order)` ; Do not change the serialized data key.

## [1.2.0] - 2026-11-27

Need `com.riseon.ads` 4.0.0: this version adapter does not run with Core 3.0.0.

### Change

- According to new `com.riseon.ads` : mediation's `Show` receives `close` .
- Depends on `com.riseon.ads` 4.0.0.

## [1.1.0] - 2026-11-26

Need `com.riseon.ads` 3.0.0: this version adapter does not run with Core 2.0.0.

### Change

- According to the new `com.riseon.ads` : `Show` of mediation receives placement.
- Placement of the most recent show of each format goes with `AdImpression.Placement` ; pack does not pass it to the LevelPlay SDK.
-  `Editor/MediationIcon.png` : LevelPlay logo, Core draws it on the fake ad in Editor.
- Depends on the same release: `com.riseon.ads` 3.0.0, `com.riseon.utils` 2.0.0.

## [1.0.1] - 2026-11-20

### Change

- Need Unity 6000.3, the version being used for development, instead of 6000.0, which has never been tried: `package.json` records `unity` , so Package Manager does not install the package into the older Unity project.
- RiseOn depends on the same release: `com.riseon.ads` 2.0.0, `com.riseon.utils` 1.0.18.

## [1.0.0] - 2026-11-20

First version.
