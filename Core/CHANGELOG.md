# Change log

## [14.0.0] - 2026-12-31

### Breaking

- `AdsSdk.Loaded` passes one `LoadedAd` containing format, mediation, network and the SDK's per-ad id. Update handlers to accept that value.
- Custom mediations must call `ReportLoaded(in LoadedAd ad)` for each load and refresh; the format-only signature is removed. Null network names and ids become empty strings in the constructor.

### Changed

- Android ad break cards use Platform semantic colors, Material typography and pill actions, with a Material circular countdown track. Ad eligibility, rewards and timing are unchanged.

## [13.2.2] - 2026-12-28

- In the Editor, the fake App Open ad's spinner turns in place. Before, it circled its own corner and could leave the top of the screen.
- In the Editor, the App Open bar always shows **Continue to app** in full, and shortens the game's name when the screen is narrow. Before, it could cut **Continue to app** even with room to spare.

## [13.2.1] - 2026-12-25

- In the Editor, pressing a fake ad opens its page inside the Game view, as on a phone, not in the computer's browser. The ad's countdown and video wait until the page is closed.
- **Editor Previews**, the fake ads' sorting order, now goes from 30000 to 30999, so Consent's dialogs and the device's own screens always draw over the ads.
- iOS: a build with Unity 6000.7 no longer stops at `conflicting types for 'UnityIsPaused'`.

## [13.2.0] - 2026-12-25

- Ad break: pass `AdBreakOptions` to `ShowInterstitialAsync` or `ShowNativeInterstitialAsync` and a popup announces the ad, in the look of iOS or Android and in the device's light or dark mode. The settings page has its texts and takes the game's own popup; `DefaultAdsManager` has its own on/off and pacing for it.
- The same popup before a rewarded interstitial, with a button to skip the ad, as Google requires for that format: `ShowRewardedInterstitialAsync(new AdBreakOptions { … })`.
- Without internet the Ads step now fails at startup, and the popup offers only Retry. Before, the SDKs started offline and the player played without ads. A game with its own **On failure** choice keeps it.

## [13.1.0] - 2026-12-24

- The detector of a real leave, which App Open ads use, moved to `com.riseon.platform`. When App Open ads show has not changed.

## [13.0.0] - 2026-12-23

- **Breaking:** `AdsSdk.CreateNativeMRec` and `CreateNativeInFeed` take only the size. The `roundCornerPx` parameter changed nothing: native slots always have a 12 dp/pt corner. `IAdMediationNativeMRec.CreateNativeMRec` and `IAdMediationNativeInFeed.CreateInFeed` lose it too.
- The error about the Editor ad layers names the field as the page does, **Editor Previews**.
- The README is rewritten and matches the code: the issue boxes' button is **Fix**, and a call made before ads are ready is remembered.

## [12.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Bootstrap 9. What happens when the step fails is now chosen in the step's own settings on the Bootstrap page. By default the player is asked to try again, and may go on without ads from the third failure.
- **Breaking:** a new boot step does not run in the background: the game waits until ads have started. A step already saved in the project keeps its choice, so turn off **Background** in it to get the new behavior.

## [11.0.1] - 2026-12-23

- Ads start when Remote Config does not load: each format uses the settings page's priorities and the manager the page's values. Before, the ad step failed and there were no ads.
- Needs RiseOn.Bootstrap 8.
- Declare the dependencies on `com.unity.ugui` and `com.unity.nuget.newtonsoft-json`.

## [11.0.0] - 2026-12-23

- `ads.settings.priority.set` rejects a mediation id that Ads settings does not have. Before, a typing mistake was saved and the format showed no ads. The previews of the settings actions list the asset they change.
- `AdChainResult` prints what was displayed, whether it rewarded and why nothing showed.
- **Breaking:** `IsInitialized` is now `IsReady`, `IsReady(format)` is `CanShow(format)`, `IsCollapsibleReady` is `CanShowCollapsible`, `Show` is `ShowAsync`, and `WaitUntilInitializedAsync` is removed (use `Boot.WhenReady`).
- **Breaking:** `AdError` is replaced by `ResultError` from RiseOn.Core in `LoadFailed`, `IAdShowListener.OnFailed` and `IAdMediationContext.ReportLoadFailed`.
- **Breaking:** needs the RiseOn.Consent with `ConsentSdk`.
- Calls made before ads are ready no longer throw: a show or chain shows nothing at once, as with no ad loaded, `Serves` is `false` and `SecondsSinceDisplay` is `null`; `ShowBanner` and `ShowMRec` are kept and applied at the start.
- **Breaking:** needs RiseOn.Bootstrap 7, whose boot steps return `UniTask`.
- **Breaking:** remove `DefaultAdsManager.ReturnAdBlocked`. Payment sheets, sign-in, consent and permission prompts of the RiseOn packs no longer cause an App Open ad; for your own screens use `PlannedLeave` from `RiseOn.Core`.
- Undefined ad formats and NaN pacing or plan weights throw `ArgumentException`.
- The link to Bootstrap is the shared one, in the same place on every settings page.
- The Android library compiles with the game's own SDK version, so a fresh Unity install needs no extra Android platform.

## [10.0.16] - 2026-12-21

- App Open now uses native Android and iOS background trips by default. Enable **Include Unity Pauses** in the App Open section to count Unity pause and resume pairs instead.
- Keep full-screen exclusivity while removing the one-second delay after an ad closes. Ignore duplicate resumes, focus-only interruptions and unpaired events.
- External apps such as system Settings can genuinely background the game. Keep automatic return ads blocked during intentional trips that should never show one.

## [10.0.15] - 2026-12-19

- Remove literal mojibake from editor and test sources while retaining valid UTF-8 BOMs.

## [10.0.5] - 2026-12-18

- Release with the Odin Inspector 4 gate and Unity 6000.7 source baseline.

## [10.0.3] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.ads@10.0.0`: the package ID remains `com.riseon.ads`. Use namespace `RiseOn.Ads` and `AdsSdk`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


### AI CLI P1 root rewrite

- Route every AdMob single/batch network operation through the Ads-owned Google mediation policy and one terminal asynchronous package action.

- Route priority and Remote Config edits through typed actions, strictly parse managed authoring references, redact MAX SDK input, and roll back failed mediation removal.

- Route Ads authoring and vendor controls through shared typed actions; preserve atomic SDK pairs and Consent synchronization.

### Added

- Reserve top or bottom UI space with BannerInset and MRecInset independently of creative visibility.

## [8.0.3] - 2026-12-14

### Fixed

- Cancel pending Android full-screen covers when an ad fails or closes before Activity creation. Late Activities and old destruction callbacks cannot retain or replace a newer cover owner.
- Preserve cover ownership through configuration recreation and reject a failed Activity launch without leaving a pending show.

Any significant changes to `com.riseon.ads` are noted here. Formatted according to [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), numbered according to [Semantic Versioning](https://semver.org/).

## [8.0.2] - 2026-12-09

- The developer uses the Utils general control theme for all child controls in the simulated view, including the scroll bar when the content overflows.

## [8.0.1] - 2026-12-08

### Bug fix

- Declare the Unity modules used by the Runtime/Editor code (Screen Capture, Audio, Android JNI, JSON Serialize and IMGUI) so that the developer can install the package into a clean, compilable project.


## [8.0.0] - 2026-12-08


### Change

- Dev configures boot schedule according to Bootstrapper 4.0.0 profile; pack declares by default via `CreateDefaults()` and keeps its own business configuration.
- The consumer receives a clear error when waiting before activating or when the profile turns off the step; RiseOn dependency matches the versions checked in the local sandbox.

## [7.0.1] - 2026-12-07

### Change

- Developer installs Bootstrapper 3.0.1, Utils 5.1.3 and Serializables 3.0.0 according to README table. The developer opens the Ads page in the narrow Project Settings window and sees long labels like Rewarded Interstitial and Editor Sorting Order drawn with three dots, the full name is in the tooltip.

## [7.0.0] - 2026-12-06

### Change

- Developer reads the original README to configure `AdsSdk.Boot` via Bootstrapper, install all Core dependencies and use optional RemoteConfig from 2.0.0 or higher.
- Developers read debugger documents according to UIDocument, EventSystem owned by the game and Debugger Order on the Ads page.
- Developer configures and runs `AdsSdk.Boot` via Bootstrapper instead of automatic startup; default step Background, Requires Consent and Requires RemoteConfig when installing optional integration.
- Developer waits for Boot results then checks `IsInitialized` before calling ad API; The pre-ready operation API reports a clear error. SDK is initialized in step, not waiting for ad loading; error each SDK has source, error all keep original exception and Retry support.
- Developer opens UIDocument debugger without EventSystem; The game holds ownership EventSystem. Developer adjusts Debugger Order on Ads page; debugger according to light/dark of Editor or mobile platform.
- Developer click Create Ads settings to create `Assets/RiseOn/Ads/Resources/RiseOnAdsSettings.asset` ; The developer manually moved the old asset from `Assets/RiseOn/Resources/` to this location, the pack did not move automatically.
- The developer keeps the pack in the desktop/WebGL build; The validator unchecks mobile credentials, Boot returns NotApplicable for a reason and logs an unsupported error every session.
- The maintainer checks that the catalog uses the correct AdsSdk.Boot object so that WhenReady completes according to the attempt; Newly created settings take precedence over temporary defaults.
- Maintainers use const PascalCase in creative preview and run SourcePolicy for worktree and Git snapshot before release.
- Developer installs Bootstrapper 3.0.0, Consent 5.0.0, Utils 5.1.1 and Serializables 2.3.1 according to README table; Developers wait for dependencies in the same batch to be served before releasing.

## [6.1.0] - 2026-12-06

### Changed

- Maintainers compare solver results with 642 golden cases and fixed text metrics in tests; populate internal control placement through `NativeLayoutInput.Control` and `ControlLeft`.

- Maintainers check fallback in order: media at recipe text sizes → media at the final tier → icon stand-in only for `MediaAspect <= 0` with an icon → Plain at recipe sizes and the final tier. Stand-ins use Side/Stack at recipe sizes, a 120 dp/pt floor on both axes and no Background layout. Images that cannot fit yield to Plain; listing icons stay in place. Video requires a fitting media layout.
- Maintainers check Plain and Background Collapsible/InFeed panels with Ad/AdChoices at the safe top corners and X/timer under its own mark. Both corners use equal exclusions and reserve both control positions when a control is present. At each content-shedding limit, test full-width content centered on the whole panel against both corner exclusions. If it clears them, center that same content below the corner band. Otherwise try a full-height centered band between the corners, then full width centered below them, before raising the shedding limit. Background listings occupy at most half the safe height; sharp images avoid both control positions.
- Maintainers check compact Plain rows below 120 dp/pt between the corner groups, with marks vertically centered when there is no control or the control is beside its mark. Below 32 dp/pt safe height, check side-by-side controls and row-height CTA/icon sizing; otherwise check controls below their marks. Check scaled marks, control glyphs and countdown digits.
- When both Side and Stack fit, maintainers check Stack for portrait frames and Side for landscape or square frames, unless the other yields more than 1.2 times the creative area. With creative and copy fixed, check each frame size; increasing both dimensions can change the arrangement more than once. Check Stack preserving the 120 dp/pt creative floor before retaining extra copy, and Column listing icons fitting their region width.
- Maintainers check Side blur over the full media column, including insets, and sharp creatives centered in its safe portion. For full-screen Plain layouts of at least 120 dp/pt safe height, check marks above the listing and controls at the safe-area corner; app open uses its return pill.
- Maintainers retain identity icons through listing attempts and check smaller Row icons before content shedding. At the final tier, check 11 sp/pt text and text CTA labels, with `HeadlineScroll`/`ActionScroll` for constrained rows. Check each renderer's scrolling over time as well as its geometry.
- Developers check Editor app open with a black 50% backdrop and a one-line “Continue to app” exit pill, spinner while waiting and chevron when ready, without a separate X. Check app-icon corners for the selected build target and spinner ink against the theme.
- Developers checking rewarded and rewarded-interstitial Editor stubs receive `OnRewarded` once the countdown completes. Check the centered Google-style end card over a blurred, darkened store page and the “Reward granted ✕” close pill; the card has no Ad badge.
- Developers checking rewarded Editor playback pause the countdown, moving bubbles and code-generated music together, and mute music with the sound button. Maintainers check creative blur against Android/iOS settings: 48-pixel long-side sample, radius 2 and three box-blur passes. Developers open the mediation URL through Install; the rewarded video has no URL click handler. Validate SDK video taps opening the store/link on device.
- Maintainers check Editor placeholder drawing at Game view pixel density and close/timer controls with countdown values retained through relayouts.

## [6.0.0] - 2026-12-05

### Change

- The placeholder maintainer sees video creation helpers, banner labels, and reward buttons right at the end of the usage function; Shared helpers remain at the class level, retaining the same behavior and callbacks.
- Dev integrates Remote Config and installs `com.riseon.remoteconfig` from 1.0.1; picker and runtime use assembly `RiseOn.RemoteConfig` , preserving the numeric ID of the key and asset data.
- The dev upgraded from the old integration, removed `com.riseon.firebase.remoteconfig` , installed `com.riseon.remoteconfig` , then changed `using RiseOn.Firebase.RemoteConfig` in the game code to `using RiseOn.RemoteConfig` . Dev does not install two IDs at the same time because their assets have the same GUID. Core does not keep bridges for old packages; Proposed release of major 6.0.0.
- Dev build desktop/WebGL keeps Ads packages and does not need mobile ID; Core ends initialization after a platform error, not running mediation/SDK. Minimum Consent dependency is 4.0.1.
- Dev uses Utils installed from 5.0.0 according to the current API; helper generator, advertising ID and placeholder are at the end of the function used as static local; The six odd-standing methods use block bodies, keeping the behavior the same.


### Added

- One native layout reference engine and 612 shared golden cases, with fixed text metrics restricted to tests.

### Changed

- Editor interstitial, rewarded end card, app open and MRec placeholders apply the shared engine's rectangles, real font metrics, whole text lines and fitted creative. Native previews share this renderer.
- Maintainers release Core major 6.0.0 for new RemoteConfig integration; The version package remains the same until the release step.

## [5.0.1] - 2026-12-05

### Fix

- The developer integrates the Editor's guide reading screen using the Editor Sorting Order in the range 30000–32767 and places the game canvas under the selected number; Native Android/iOS tables keep their own order.
- Dev uses Create Own to receive file manager and data with the same name; The dev automatically updates the caller in all necessary assemblies and references according to the README instructions.
- Devs viewing Ads in the Editor receive a default of 30000 for all canvas stubs and native previews via adapter; debugger uses 25000. Field Editor Sorting Order only accepts 30000–32767, error pointing to the correct field and keeping the old asset intact.
- Dev upgrading assets with out-of-range numbers proactively edits Editor Sorting Order; Place the game UI under the selected number. For layers with the same number, Step is 0; Do not use around +100 to intersperse game UI between ad classes.
- Maintainers use Build, ReadIdAsync, EnsureEventSystem and ShowLaunchAdAsync as local static at the owner; enum Repaint uses pattern comparison, keeps callback and lifetime.

## [5.0.0] - 2026-12-04

### Implementation update

- Dev uses Serializables at least 2.0.1 for Editor to check EnumMap member name with `nameof` ; keep serialized keys and existing data.
- Dev build game choose Android or iOS according to dependency Consent 3.0.0; WebGL and desktop are blocked before build. Dev still uses preview in Unity Editor.
- Android dev builds enable Minify Release to receive cover's consumer rules via androidlib.
- The maintainer uses a generator rebuilt from source, a static local helper in owner and const PascalCase; C# in Git and archive keeps BOM + CRLF, not last newline.
- Dev reads README with Composition table and minimum manifest matching; Create Own requires developers to manually change the caller and download catalog when opening the Ads page.
- Maintainers use tooling and workflow to pin and approve revisions, checking the package year before release; manifest has the repository in the correct directory and README has the installation block marked.

### Change

- The preview maintainer uses the static local helper at the owner function and the internal member in the correct scope; Forms, button operations, and preview content remain the same.

- Fake ad in Editor: the blurred version of the creative is the blurred fake creative itself (gradient, light disc, text), the same brightness as the creative, instead of the gradient strip that gradually darkens to the edge.
- Fake rewarded ad: stop button and speaker button are white marks in a 72×40 point rectangular box covered with 30% black, close to the bottom left corner of the video, like the player of the video ad; Ad and AdChoices badges are close to the two corners of the video. Two pressable buttons: stop button stops the reward counter, press again to continue counting; speaker button changes mute sign. The end card dims the page lighter, still recognizing the page image, and the dark layer is darker, 60% black (the page has about 40% brightness), like Google's end card; The Ad badge is located in the upper left corner of the end card instead of the corner of the screen.
- Fake rewarded ads: app page and end card leave out the store name line.
- Fake Ad: Ad badge and AdChoices are perpendicular when the build target is Android, rounded when it is iOS.

- Dev upgraded minimum Utils to 3.0.0, Serializables to 2.0.1 and Consent to 3.0.0 when using new Ads Core.
- Dev receives `AdChainSkip.Busy` when another chain is holding a full-screen turn; Rejected calls do not change the listener or cover of the running turn.
- After using Create Own, the developer automatically fixes the caller from the error list RISEONADS006; Button only creates the selected file, without changing other scripts or strings.
- Dev writes manager using regular class, partial, not generic/nested and has public constructor without parameters; record is blocked by diagnostic Error. Generator supports C# escaped names.
- The dev maintaining the adapter registers the error source with `AdsSetupIssues` so that the Ads page and the build check step use the same contract.

### Fix

- Fake ads rewarded with horizontal screens: videos no longer stand on a white background; The blurred version of the video runs from the left edge of the screen to the right edge of the video, covering the entire screen.
- Fake MRec no longer has the second Ad badge next to the advertiser's name.
- The fake Adaptive banner is tall according to Google's anchored adaptive banner height for a safe area width (50 to 90 points, no more than 15% of screen height) instead of a fixed 50 points.

- Host holds sole ownership before cover/listener; close, SDK failure, exception and dispose return ownership, completion and pause exactly once.
- The old session collapsible callback does not remove the cover of the new session.
- The generator uses a secure hint name independent of the identifier, escapes the emit name, and the DLL is rebuilt from the source.
- Dev sees enough bulk action via drop-down on narrow page; The priority icon is kept in the field.
- Both Android/iOS cover assemblies are compiled in Editor, only bootstrap on the correct platform.
- Preview releases the snapshot texture created by the holder before replacing the image and when closing or destroying the holder; The borrowed texture holds the caller's ownership. Temporary snapshots are released even if blur fails.
- The developer maintains the static helper reader drawer right in the owner with an explicit context; `steps` uses internal and nameof, keeping the serialize key/initializer intact. Internal const uses PascalCase.

### Upgrade to 5.0.0

-  `AdPacing.FirstSeconds` , `MinIntervalSeconds` , `AfterRewardedSeconds` changed to private; Developers use `Allows(...)` for pacing decisions and adjusting data via settings.
-  `DefaultAdsManager.PacedAd` and `ReturnAd` changed to private; Dev removes calls to these two enums from tools outside the class. The serialize key name and value remain the same.
-  `AdFormatUtils.ToFullScreen` is dropped; Dev checks `IsFullScreen()` before selecting `AdFullScreenFormat` to use.
- Dev replaces the constructor attribute format section with `AdFormatSection(title, nameof(unitMember), order)` to specify the member unit ID of the format.
- Dev upgrades the project according to migration of Utils 3.0.0, Serializables 2.0.0 and Consent 3.0.0.

## [4.1.0] - 2026-11-29

### Added

- WebGL and desktop builds: the game can be built without uninstalling the package. On platforms other than Android and iOS, `AdsSdk` logs an error at startup and then boots without starting any mediation, so no ads appear. See the Other Platforms section of the README.

### Change

- Depends on `com.riseon.consent` 2.1.0, build for WebGL. Consent 2.0.0 is a major version: games using Consent 1.x need to see the CHANGELOG of that package.
- Fake Ad in Editor: "Ad" badge and AdChoices cover all 4 corners equally, on all build targets and all formats.
- Fake full-screen ad: the image stands on its own matte copy on any screen size, like on a computer; The matte copy is not darkened and is concentric with the image.
- Fake rewarded ad: end card appears on the translucent version of the app page under a dark layer.
- Ad fake app open: top bar runs to the edge of the screen.

## [4.0.0] - 2026-11-27

Large version: ad color is no longer a setting, native ad closing is based on each display, and `IAdMediationFullScreen.Show` changes signature. See "Upgrading from 3.0.0" at the end of this release.

### Added

-  `AdsSdk` receives its own closure once: `Show(format, close, ...)` , `ShowNativeInterstitialAsync(close, ...)` , `ShowNativeAppOpenAsync(close, ...)` , `ShowNativeEndCardAsync(close, ...)` , `ShowCollapsibleAsync(close, ...)` , and in the string `AdChain.Then(format, close, ...)` , `ThenIf(condition, format, close, ...)` , `AdCollapsibleChain.Then(close, ...)` . If not transmitted, the ad will close according to the **Close** of the format in the **Formats** section.
-  `AdsSdk.ShowCollapsibleAsync(onDisplayed)` : a collapsible, no plan needed. `DefaultAdsManager` has no plan that can be drawn, then displays exactly such a collapsible, instead of displaying nothing.
- The **Native Collapsible** section of Formats has **Close**, as well as three full-screen native formats.

### Change

-  `IAdMediationFullScreen.Show(format, placement, listener)` to `Show(format, placement, in AdCloseSettings close, listener)` : `close` is the expression closure (of the call, without the page tense), for native format; Other formats are ignored.
- The color follows the light and dark theme of the device, there are no more settings: the **Cover** box of the page, the background color box of native formats ( `AdNativeFullScreenSettings.BackgroundColor` , `AdCollapsibleSettings.BackgroundColor` ) and the layer `AdNativeRectSettings` (Native MRec, Native In-Feed) are no longer available. The shade under the full-screen ad string is black, as follows the full-screen ad of the networks; The shade under the collapsible string is the theme's face color, the correct collapsible panel color. Native MRec, Native In-Feed boxes are transparent by default, but now always have the theme's opaque surface color: the game image drawn under the box is no longer visible.
- The ad layers in the Editor are separated by 100 sorting order (previously 1), so that the game canvas can fit between the two layers. `AdsEditorLayers.Step` (100) for mediation to draw a separate layer.
- Settings page: **Display** section no longer exists; **Editor Sorting Order** is a separate item, the number box is on the bar, when opened, you will see each ad class with its sorting order.
- **Formats** section: the bar of each format is a line including a split button, a mediation box, and a Remote Config key box; The name column is as wide as the longest format name. Click the mediation box to open the drop-down selection like any page selection box: click a line to add or remove mediation, drag the line with the check mark to change the order. The asset file is written to disk once when the drop-down closes. The Android and iOS boxes of the platform separation list have platform icons instead of text.
- Fake interstitial ads in the Editor cover the entire screen on the theme's face, like full-screen ads on networks; app open keep the card in the middle of the screen, the game darkens behind.
- Fake ad in Editor: close button of all formats has the same ✕ (size and stroke as Google's); Advertiser and rating are on one line, separated by `·` .
- Depends on `com.riseon.utils` 2.1.0.

### Fix

- Page animations (folding open, switching between one and two lines) no longer freeze on hover.

### Upgrade from 3.0.0

1. Self-written game mediation: add parameter `in AdCloseSettings close` to `IAdMediationFullScreen.Show` ; native format uses it to set the close button.
2. Code reading `AdNativeFullScreenSettings.BackgroundColor` , `AdCollapsibleSettings.BackgroundColor` , `AdFormatSettings.NativeMRec` , `AdFormatSettings.NativeInFeed` or `AdNativeRectSettings` is discarded; color according to device theme, cannot be set. `new AdNativeFullScreenSettings(color, close)` to `new AdNativeFullScreenSettings(close)` .
3.  `AdsSdk.ShowCollapsibleAsync(null)` reports CS0121 (both `(Action)` and `(AdCollapsiblePlan)` receive `null` ): omit the argument, or specify the type, for example `ShowCollapsibleAsync((Action)null)` .
4. Native MRec and Native In-Feed boxes are now opaque: any game that leaves the game image exposed through the transparent background of the box will no longer show that image. Placeholder for when there is no ad but still needed.
5. The game's canvas sets the sorting order according to step 1 between ad classes in the Editor, then resets it to step 100 (see class table in README).
6. The **Cover** value and background color set on the page are lost when the asset is saved; no need to do anything.

## [3.0.0] - 2026-11-26

Large version: game rules moved from pack to manager class, base class `AdsManagerBase` no longer exists. See "Upgrading from 2.0.0" at the end of this release.

### Change

- Pack no longer has game rules: `AdsSdk` shows exactly what it is called. Remove-ads, spacing (First After, Min Interval, After Rewarded), end card after ad, ad when returning to the game and when opening the game (**On Return To Game** section of the page, now Manager > App Open of `DefaultAdsManager` ), Auto Show of banners and collapsible plans leaving the settings page and background layer; they are in `DefaultAdsManager` , the manager pack class that runs when the game doesn't have its own class. The **Included In Remove Ads**, **Use Native End Card** and spacing boxes of the Formats section no longer exist; The value set on the page does not transfer, the game resets in the Manager section.
-  `AdsManagerBase` is replaced by interface `IAdsManager` . The manager class sets it ( `public partial class AdsManager : IAdsManager` ) and explicitly sets `Started` ( `void IAdsManager.Started()` ), only the pack can be called, once when the first scene has loaded. Stop the game in Editor under full-screen ad as `IEditorPauseHandler` of `com.riseon.utils` . Source generator appended `sealed` ; new error: abstract class ( `RISEONADS005` ), inherited interface `IAdsManager` ( `RISEONADS004` ); `RISEONADS006` see `DefaultAdsManager` below. The `virtual` members of the base class ( `AdsRemoved` , `PacingAllows` , `OnDisplayed` ...) are no longer available: the game writes its rules in the class, and listens to events straight from `AdsSdk` .
-  `AdsSdk` has a separate show function for each full-screen format, receiving placement: `ShowInterstitialAsync` , `ShowRewardedAsync` , `ShowRewardedInterstitialAsync` , `ShowAppOpenAsync` , `ShowNativeInterstitialAsync` , `ShowNativeAppOpenAsync` , `ShowNativeEndCardAsync` ; `ShowCollapsibleAsync(plan, onDisplayed)` shows the steps of a plan.
-  `CreateNativeMRec` , `CreateNativeInFeed` call before `IsInitialized` no longer throws: box receives block when format serving mediation finishes booting, holds place and enabled game state set. So `HasCell` is also `false` until then, not just when formatting is off; If the game wants to know if the format is served by mediation, use `AdsSdk.Serves(format)` .
- The platform-separated mediation list no longer has **Editor uses**: Editor uses the list of the currently selected build target (iOS, or Android for all other targets).
- Fake ad in Editor redrawn: interstitial is a tag (image, logo, name, description, pill-shaped Install button) with the same layout as native ad of AdMob.Native, round button; rewarded is the app page with the label "Reward in N seconds" and the end card, the vertical screen has the video strip reaching the top of the empty part of the page; open app has a "Continue to app" bar on the same tab, dark game goes behind; banners and MRecs with logos, text, buttons and AdChoices marks; Color according to Editor's light/dark theme. If the game view is horizontal, the fake ad will be placed horizontally (picture or video on the left); The card should not be wider than 440 points so it should stand in the middle on the tablet. The Install button opens the mediation page serving ads.
-  `IAdMediationFullScreen.Show(format, listener)` to `Show(format, placement, listener)` ; constructor `AdImpression` receives additional `placement` (optional). The mediation game itself writes this parameter and passes the placement to the SDK if the SDK receives it.
-  `AdChainSkip` : `Removed` and `Pacing` removed, added `Suppressed` (format blocked by `AdsSdk.SetSuppressed` ). String taken from `AdsSdk.Chain()` ; Spacing is the job of the manager class ( `DefaultAdsManager.Allows` ), no longer in the chain.
- The sequence has only one App Open ad with no cover: the game is exposed around the ad, the banner, MRec, and the native box leave the screen while it appears.
- On the page, when installing, updating, removing an adapter or network, the button you just clicked rotates in place instead of the rotating line at the top of the list ( `PackageJobs` of `com.riseon.utils` 2.0.0).
- Depends on the same release: `com.riseon.utils` 2.0.0, `com.riseon.serializables` 1.0.6.

### Added

-  `AdsSdk.SetSuppressed(format, on)` , `IsSuppressed(format)` : block a format, like when a player buys remove-ads. If a full-screen format is blocked, it will be removed from all chains, if a format has a reward, it will be rewarded; banner, MRec, and native tiles leave the screen and return on release; The running collapsible thread is cut off.
-  `AdPacing` : field spaced in a format for the manager class, each cell has a Remote Config key, the page draws each field as a folded item; `Allows(format, sharing)` allows two formats to be filled at the same time using the same spacing. `AdCollapsiblePlan.Pick(plans)` pick a plan according to weight.
- Make `AdsSdk.Launches` and `AdsSdk.SecondsSinceDisplay(format)` public.
-  `AdsSdk.Serves(format)` : priority list of formats that have mediation on this platform, for game options such as hiding buttons of formats that are not served by mediation.
-  `DefaultAdsManager` : manager pack class runs when the game doesn't have its own class, the rules of most studio games run, the game calls through `DefaultAdsManager.Ins` . In addition to the rules for leaving the base layer above: interstitial from any level (**From Level**), interstitial and native interstitial share the same spacing (app open and native app open too), `AdsOff` for testers, event `Opportunity` each time the rule for one current passes. The **Create Own** button, to the right of the script box on the Manager bar, copies it to the game's class with the set values, and changes the `DefaultAdsManager` calls in `Assets` to that class; Calls left in the assembly show the game's class reporting error `RISEONADS006` . The page no longer has a yellow box with a **New script** button when the project does not have a manager: instead there is an information box, which does not stop the build and does not print a warning.
-  `AdImpression.Placement` : placement of shows associated with revenue.
- Every field `AdRemoteSetting` of the manager class has a Remote Config key check box, and the build stops when its key is no longer in Remote Config. If the project does not have `com.riseon.firebase.remoteconfig` , the box will be dim and write **No Remote Config**.
- The Remote Config key check box for a format's mediation list is at the end of the **Mediations** line (name line when separated by platform), like the key box for all other fields; The separate **Mediations Remote Key** line is no longer available, and is no longer hidden when a Remote Config pack is missing.

### Cancel

-  `AdsManagerBase` and all its members (see Upgrade).
-  `AdPacingSettings` (replaced with `AdPacing` ), `AdReturnSettings` , `AdReturnFormat` (replaced with `DefaultAdsManager.ReturnAd` ), `AdPlatform` .
-  `AdFormatSettings.RemoveAdsTakes` , `PacingOf` , `EndCardFollows` , and spacing properties `Interstitial` , `RewardedInterstitial` , `AppOpen` ; `AdBannerSettings.AutoShow` ; `AdCollapsibleSettings.Pacing` , `Plans` ; `AdNativeFullScreenSettings.Pacing` and constructor parameter `pacing` ; `AdsSettings.ReturnToGame` . `AdsSettings.Manager` has model `IAdsManager` .

### Upgrade from 2.0.0

1. Store the separate code in the game's `AdsManager : AdsManagerBase` class somewhere else and then delete that class. Pack run `DefaultAdsManager` ; reset spacing, end card, remove-ads, ad when returning to the game in the Manager section of the page (old values ​​on the page do not carry over).
2. Change the call to `AdsManager.Ins.…` to recompile the project:
   - to `DefaultAdsManager.Ins` : `ShowInterstitialAsync` , `ShowRewardedAsync` , `ShowRewardedInterstitialAsync` , `ShowNativeInterstitialAsync` , `CanShowRewarded` , `CanShowRewardedInterstitial` , `ShowCollapsibleAsync` , `CanShowCollapsible` , `ShowBanner` , `HideBanner` , `ReturnAdBlocked` ; `ShowAppOpenAsync` , `ShowNativeAppOpenAsync` , `ShowNativeEndCardAsync` to `ShowAsync(AdFullScreenFormat.AppOpen, placement)` ( `NativeAppOpen` , `NativeEndCard` ), still following spacing; `CanShowInterstitial` , `CanShowNativeInterstitial` are now functions that receive `level` ;
   - to `AdsSdk` : `IsInitialized` , `WaitUntilInitializedAsync` , `IsShowingFullScreen` , `ShowMRec` , `HideMRec` , `CreateNativeMRec` , `CreateNativeInFeed` , `Chain()` , `CollapsibleChain()` , `HideCollapsible()` , and events ( `Paid` , `Displayed` , `PlayerReturned` ...), same name;
   - `CanShowAppOpen`, `CanShowNativeAppOpen`, `CanShowNativeEndCard`: use `DefaultAdsManager.Ins.ReturnFormat`, or `AdsSdk.IsReady(format) && DefaultAdsManager.Ins.Allows(format)`;
   -  `override AdsRemoved` and `RefreshAdsRemoved()` : call `SetAdsRemoved(owned)` every time the game is opened and when ownership changes;
   -  `OnShowRequested` : listen to `DefaultAdsManager.Ins.Opportunity` , comes after the law passes (no longer before the law);
   - `Launches`, `SecondsSinceDisplay`, `SecondsSinceCollapsible`: `AdsSdk.Launches`, `AdsSdk.SecondsSinceDisplay(format)` (`AdFormat.NativeCollapsible` for collapsible); `DrawCollapsiblePlan`: `AdCollapsiblePlan.Pick`.
3. If the game needs its own rules, click **Create Own** on the Manager bar (the button only appears when the project does not have a manager class, and is rejected when there is a type with the same name). The button copies `DefaultAdsManager` to the game's class and changes the `DefaultAdsManager` calls in step 2 to that class; Put the code saved in step 1 into this class.
4.  `OnAttached` replaced by `void IAdsManager.Started()` , runs after the first scene loads (no longer before the first scene).
5.  `override PauseInEditor` is replaced by a class that implements `IEditorPauseHandler` ( `OnPause` , `OnResume` ) of `com.riseon.utils` .
6. If the code reads `AdChainResult.Skip` , change `Removed` , `Pacing` to `Suppressed` .

## [2.0.0] - 2026-11-20

### Change

-  `AdFormatExt` was renamed `AdFormatUtils` , following the extension class naming rules of RiseOn packs. Calling the extension type ( `format.IsFullScreen()` ) is not required; code called `AdFormatExt.X(...)` then change the class name.
-  `AdUnitTestAttribute.Ios` was renamed `IOS` , following the two-letter acronym capitalization rule. The adapter writes itself, reads this field and changes accordingly.
- Need Unity 6000.3, the version being used for development, instead of 6000.0, which has never been tried: `package.json` records `unity` , so Package Manager does not install the package into the older Unity project.
- RiseOn depends on the same release: `com.riseon.consent` 1.0.2, `com.riseon.utils` 1.0.18, `com.riseon.serializables` 1.0.5.

## [1.0.1] - 2026-11-20

### Fix

- The project does not yet have an Odin Inspector: all assemblies of packs that use Odin are ignored, and there is only one error that says the pack needs Odin; Previously, the project reported a series of confusing compile errors.

## [1.0.0] - 2026-11-20

First version.
