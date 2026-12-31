# Change log

## [9.0.0] - 2026-12-31

### Changed

- **Breaking:** requires the Ads Core loaded-ad contract. `AdsSdk.Loaded` now carries format, mediation, network and the SDK's per-ad identifier.
- `LoadedAdInfo` carries `Network` and `AdId` snapshots for every native pool completion, including preloads. Android and iOS forward the loaded response's ad source name and response id; the Editor uses `Editor Stand-in`.

## [8.0.2] - 2026-12-28

- Android and iOS: the App Open bar always shows **Continue to app** in full, and shortens the game's name when the screen is narrow. Before, a long name pushed it out.

## [8.0.1] - 2026-12-25

- In the Editor, pressing the ad preview or its AdChoices opens the page inside the Game view, as on a phone, not in the computer's browser.
- The preview's sorting order now goes from 30000 to 30999, below the device's own screens. A higher saved value counts as 30999.
- iOS: the pause around a full-screen ad uses Unity's current function in place of the deprecated one.
- iOS: a build no longer stops at `cannot use '@throw' with Objective-C exceptions disabled` in a project where no other SDK turns exceptions on.

## [8.0.0] - 2026-12-23

- **Breaking:** needs RiseOn.Ads 13, and with it RiseOn.Bootstrap 9.
- **Breaking:** the events drop their `On` prefix like every other pack: `Loaded`, `LoadFailed`, `Paid`, `Displayed`, `DisplayFailed` (also on `RectAd`) and `Hidden`.
- **Breaking:** `RectAd.SetSize` takes only the size. `roundCornerPx` changed nothing: the corner is always 12 dp/pt.

## [7.0.1] - 2026-12-23

- Declare the dependency on `com.unity.ugui`.

## [7.0.0] - 2026-12-23

- **Breaking:** ad events and callbacks now arrive on Unity's main thread; `RaisesEventsOnNativeThread` keeps a placement on the native thread.
- The Android library compiles with the game's own SDK version, so a fresh Unity install needs no extra Android platform.

## [6.0.30] - 2026-12-20

- Reference the native runtime assembly so the Editor can resolve preview settings during CLI setup.

## [6.0.29] - 2026-12-20

- Add typed offline Native AdMob settings creation, validation and Standard SDK selection with ownership and stale-plan guards.


- Add typed, offline Core actions for Native AdMob preview settings creation and validation. The actions are revision-bound, refuse duplicate or foreign owners, return file readback after creation, and keep Google Mobile Ads vendor setup as an explicit external step.

## [6.0.28] - 2026-12-19

- Align provider dependencies with served Ads 10.0.15 and Core 8.0.19.

## [6.0.6] - 2026-12-18

- Release with the Odin Inspector 4 gate and Unity 6000.7 source baseline.

Any significant changes to `com.riseon.ads.admob.native` are noted here. Formatted according to [Keep a Changelog ](https://keepachangelog.com/en/1.1.0/) , numbered according to [Semantic Versioning ](https://semver.org/) .

## [6.0.4] - 2026-12-18

- **Breaking:** Unity 6000.7.0f1 is now the minimum supported Editor version.

### Changed

- Migration for `com.riseon.ads.admob.native@6.0.0`: the package ID remains `com.riseon.ads.admob.native`. Use namespace `RiseOn.Ads.AdMob.Native`. Update assembly references and singular RiseOn settings/resource paths together. No compatibility aliases are provided.


## [5.1.3] - 2026-12-08

### Bug fix

- Developer installs into a clean project and receives Ads Core 8.0.1 with full Unity module; Declare Runtime/Editor dependencies for direct use.


## [5.1.2] - 2026-12-08


### Change

- Upgrade Ads Core dependency to 8.0.0 and compile RiseOn dependencies to the correct version; dev configures Ads schedule in Bootstrapper 4.0.0 profile. The adapter does not add BootStep or change the public API.

## [5.1.1] - 2026-12-06

### Change

- Developer reads Ads Core 7.0.0 dependency in the introduction; Use your own renderer API or coordinate through the AdMob adapter.
- Developer uses native renderer with Ads 7.0.0; Minimum dependency matches the version tested in the same batch.

## [5.1.0] - 2026-12-06

### Changed

- Maintainers check fallback in order: media at recipe text sizes → media at the final tier → icon stand-in only for `MediaAspect <= 0` with an icon → Plain at recipe sizes and the final tier. Stand-ins use Side/Stack at recipe sizes, a 120 dp/pt floor on both axes and no Background layout. Images that cannot fit yield to Plain; listing icons stay in place. Video requires a fitting media layout.
- Maintainers check Plain and Background Collapsible/InFeed panels with Ad/AdChoices at the panel's safe top corners, X/timer below its own mark, and equal corner exclusions reserving both control positions when a control is present. At each content-shedding limit, test full-width content centered on the whole panel against both corner exclusions. If it clears them, center that same content below the corner band. Otherwise try a full-height centered band between the corners, then full width centered below them, before raising the shedding limit. Background listings occupy at most half the safe height; the sharp image clears both control positions.
- Maintainers check compact Plain rows below 120 dp/pt between the corner groups. Marks center vertically on the row when there is no control or the control sits beside its mark. At safe heights below 32 dp/pt, check side-by-side control placement and row-height CTA/icon sizing; otherwise check the control below its mark. Check scaled marks, glyphs and countdown digits.
- When both Side and Stack fit, maintainers check Stack for portrait frames and Side for landscape or square frames, unless the other yields more than 1.2 times the creative area. With creative and copy fixed, check each frame size; increasing both dimensions can change the arrangement more than once. Check Stack preserving the 120 dp/pt creative floor before retaining extra copy, and Column listing icons fitting their region width.
- Maintainers check Side blur across the entire media column, including device insets, with the sharp creative centered in its safe portion. Check Side/Stack marks at the sharp creative's top corners and fitted creatives clear of frame curves. For full-screen Plain layouts at least 120 dp/pt high in the safe area, check marks above the listing and control at a safe-area corner; app open uses the return pill.
- Developers check app open with a black 50% backdrop and a one-line “Continue to app” exit pill: spinner while waiting, chevron when ready, without a separate X. Use `RedirectOnClose` for the pill's close behavior. Check 6 pt continuous app-icon corners on iOS.
- Developers position game UI using `PanelHeight`. Hosts clamp finite `HeightRatio` to `[0,1]` and use `0.5` for nonfinite values; whole-view height is capped to the screen and respects the 15 dp/pt safe-height and 32 dp/pt whole-view floors. Check platform rounding and floor warnings when testing small ratios; increase the ratio or select Image in AdMob for media that cannot fit.
- Maintainers check retained identity icons, smaller Row icons before content shedding, and 11 sp/pt listing text at the final tier. CTA labels remain text; constrained final-tier rows use `HeadlineScroll`/`ActionScroll` as needed. Check scrolling over time on each renderer.
- Maintainers populate control placement through `NativeLayoutInput.Control` and `ControlLeft`. Check drawing-font measurements, whole text lines, final-line ellipses and countdown values through relayouts. Use the 642 shared golden cases and Java 8 compilation check for solver comparison, and production captures for visual assessment.
- Developers check video clicks on device for the SDK store/link action. In Editor, use CTA for the AdMob preview URL and AdChoices for its explanation page; tapping creative/icon surfaces does not open a URL.
- Maintainers check Android overlay inputs against the full host window, including display cutouts, and verify SDK AdChoices and return-pill bounds in landscape. In Editor, check text, rounded edges and control strokes at the Game view's pixel density.

## [5.0.0] - 2026-12-05

### Change

- Dev uses Native AdMob to install Ads Core from 6.0.0 according to the current shared preview renderer.

- Dev build desktop/WebGL keeps package without configuring mobile ID; Native AdMob logs an error when initializing, does not create a native client, and does not repeat errors in each API. The overlay command shows an error that does not support callbacks, readiness remains false.
- Android build developers still have to select Standard in Google Mobile Ads Settings; Next-Gen still stops building with configuration errors.
- The maintainer finds a helper that creates an input preview right at the end of `Show` with an explicit context; The helper deletes the action and the caller is no longer removed after the owner changes the general layout.


### Changed

- Android, iOS and Editor native forms use the shared reference layout for interstitials, end cards, app open, collapsible panels and in-feed cells. Media uses a blurred backdrop and a complete fitted creative; icon stand-ins keep the identity icon, and compact controls use the returned tab.
- Production text measurement shares the renderer's fonts and whole-line settings. Java and Objective-C ports have 612 golden cases each; retired per-form layout searches and fallbacks are removed.
- Editor previews now require `com.riseon.ads` 6.0.0 for the shared solver and renderer. In-feed corner radius follows the 12 dp/pt recipe; `roundCornerPx` no longer changes AdMob Native cells. Existing slot sizes and positions remain in pixels.
- The maintainer released Native AdMob major 5.0.0 when merging the current layout: `RectAd.SetSize(..., roundCornerPx)` keeps the parameter but no longer changes the radius; dev uses recipe 12 dp/pt. Version package remains unchanged until release.

## [4.0.3] - 2026-12-05

### Release

- Maintainers use tooling and pinning workflow with revision b403a171, applying standard ignore to tool meta; dev continues to use the API and preview behavior of 4.0.2.

## [4.0.2] - 2026-12-05

### Fix

- Dev changes the full-screen preview direction to still interact with the new card; timer and resize do not access destroyed assets.
- Dev sees that the panel is still visible when touching when sliding, locks advertising actions in transitions and returns input to the game when the panel is hidden.


## [4.0.1] - 2026-12-05

### Fix

- Dev interactively previews via UIDocument/UI Toolkit in scene without EventSystem; uGUI drawing part holds form, callback, sorting order and panel movement. Background/space does not receive clicks, assets and controls receive clicks on the correct part that is currently displayed.
- Players see icons change media aspect-fit according to slots, safe areas and rounded corners on Android/iOS/Editor, not blocked by bitmap resolution.
- Dev sees the close/timer button avoiding creative, text, CTAs and accents; preview only strips when the position on the blur intersects the asset. Control follows the same theme palette in all forms, the scrim covers the entire panel.
- Dev sees the hidden timer column is returned and the content is rearranged right in the timer frame moving to the close button; The control's edge configuration is not currently occupied.
- Players see Android/iOS using a rail-covered surface theme, creative blur at the edges, uniform scrims, and CTAs following the same geometry.
- The preview maintainer reads comments to distinguish the default standalone 30000, configures NativeAdEditorLayers before creating the preview, and the mapping shares the same sorting order via the AdMob adapter.
- Devs using native native receive default 30000 for all three canvas previews in the OS range, under Consent 31000 and fake store IAP 32000. The AdMob adapter continues to assign the corresponding sorting order stub from Ads Core.
- Devs who set game canvases to default numbers near 32767 need to set them below 30000, or proactively reset NativeAdEditorLayers before creating previews; Native keeps the three-field API and is independent of Ads Core.

## [4.0.0] - 2026-12-04

### Implementation update

- Android dev builds enable Minify Release to receive consumer rules for JNI bridges and listeners from androidlib.
- The wrapper maintainer uses a static local at OnShowCompleted, keeping the lock, generation, and show completion order; local const in EditorAd uses PascalCase.
- The preview maintainer uses PascalCase for the five local consts in EditorAd.Card and uses consistent Gray for the Palette, initializer, caller, and comments; Color values ​​and geometry remain the same.
- Maintainers use tooling and workflow to pin and approve revisions, checking the package year before release; manifest has the repository in the correct directory and README has the installation block marked.

### Change

- The preview maintainer uses the static local helper at the owner function and the internal member in the correct scope; Forms, button operations, and preview content remain the same.

- Players see a unified layout on Android, iOS and Editor: interstitial/end card/app open uses creative with the same text group – CTA; The vertical screen centers the entire block when the creative has reached its maximum width, the horizontal screen reserves space for text next to the image.
- Half-screen panels use images on text, scripts or identity rows according to height; Rectangular box selects photos/videos next to or on the rail to use a reasonable area. The form lacks both an image and an icon centered on the text.
- The player sees the creative's own blur covering the empty area, keeping the brightness; The video uses SDK posters and vertical icons to replace aspect-fit images according to slots and geometric limits.
- Safe area contains creative, text, CTA, stamps and controls; just the background/blur overlaid below the notch. Headline, advertiser/copy then body use all complete lines before shortening; A line only scrolls when there is no line break left.
- Standard CTA is 48dp/pt, 16sp/pt letter, maximum width 360dp/pt; For tight rows, use 32–44dp/pt and keep the width for the text columns. Background/text/buttons follow light/dark theme.
- Players see an Ad and AdChoices badge in the creative corner or image change slot; form identity is used in Ads by the advertiser. Android uses square marks, iOS has rounded corners; Avoid rounded corners and safe areas.
- The clock/close button holds the place according to the current position, 4dp/pt away from the mark; When the time is up, return the place and rearrange the content. App opens without redirecting using the waiting bar and then "Continue to app".
- Dev uses UI Toolkit interactive preview and uGUI drawing, blur from synthetic creative, CTA and form-based elastic layout; mark according to build target Android/iOS, color according to Editor theme.

### Fix

- Players can no longer see the light border in the scrim panel, the gap between the creative and the background, or the text/CTA being pushed off the lower panel.
- Preview keeps the identity icon in square/rounded boxes and lower rows, keeping body lines complete when there is room; control does not keep empty columns after disappearing.

### Fix bridge and build

- Dev gets `OnAdLoadFailed` when iOS SDK returns error code 0; details keep domain, vendor code and description, do not emit successful load event.
- Dev uses `RectAd.Show(onDisplayed)` according to generation through C#/Android/iOS/Editor. Hide, resize and dispose cancel pending callbacks; The old callback/presentation error doesn't get the new callback.
- The Android/iOS pool keeps the entire set of sizes that don't fit according to the ad identity across pickup/return attempts, so that the ad doesn't return to a rejected size.
- AdMob.Native dev build for standalone use is tested to target Android/iOS and Standard Android SDK; AdMob adapter used with Next-Gen checker. The two transports compile together in the Editor and only bootstrap on the correct platform.
- Dev receives a clear error right in the constructor when bootstrap is not installed. The callback documentation describing the native thread is preserved.

### Upgrade to 4.0.0

- Dev gets `AdInfo` from `OnAdPaid` ; constructor changed to internal. The dev removed the call `new AdInfo(...)` from outside the package and used the game's data for the impression created by the game itself.
- Dev removes AdMob.Native from manifest when building players outside of Android/iOS; Editor preview is still usable.
- The maintainer updates both C# and native to the same version because the configure/show/hide and callback rect signatures carry generation. Do not mix bridges compiled from old versions.

## [3.1.0] - 2026-11-29

### Added

-  `AdError.PoolStalled` (-3): native pool stops loading after 5 consecutive ads that don't fit anywhere and are asking for ads on the machine, record the error log with the sizes tried, then report to `OnAdLoadFailed` with this code. Pool refills when there is room to ask for a size that has not been tried.

### Change

- Images are only visible in MediaView from 120dp. The ad does not have an image, or the image does not fit anywhere from 120dp, showing the icon in the image's place, with the same layout as when there is an image: the icon fills the box according to its proportions, without borders, on the blurred version of the icon itself. Applies to all formats. Full-screen ads and half-screen panels keep the icon box next to the name; Rectangular boxes do not, so the icon only appears once.
- The vertical icon that replaces the image is sized according to its own ratio, not according to the 1.91 range: the wide but low box puts the icon on the left almost at the top of the box instead of the upper band with small icons, and the text is fully visible before the icon gets bigger. Half-screen panels do not place icons next to text.
- The body of the rectangular box below the image and the edge of the image are no longer bare with 2-3 lines: if the box has space, the body will be fully visible instead of scrolling, the image will only grow into the remaining text. The icon standing next to the text is shrunk (not below the floor) so that the text is fully visible, instead of leaving the text scrolling or removing the body.
- Large images and icons come close to the board and control buttons. If the icon is far from the corner, it touches the edge of the card; If the image is narrower than the gap between the close button and the clock, it will reach the top. If it is wider, it will stop at the right corner where the button plate meets the button. The image on the app card opens vertically to the full width of the card, starting down to a radius of a radius; The narrower image rises higher to where the corner meets the arc.
- Icons should never be used as a script background: if the panel is not enough for icons on text, then leave the media box and the text stands alone on the theme background.
- If the video does not fit anywhere from 120dp, it returns the pool to another place and the error log advises setting the Media type of the ad unit to Image. Videos never appear smaller than 120dp or after text.
- Rectangular cells no longer have neat row and column templates: small cells use icons instead of images.
- Half screen panel: no more large icon layout and ticker. The panel is not enough for the image on the text, then use a scrim (the image covers the panel behind the dark layer, the text and buttons overlap). Panels lower than 120dp are one row on the theme background: icon, one line name (long, use text), button; Close button and clock are on both sides. The 48dp panel is still visible.
- On the script, the "Ad" and AdChoices badges are in the upper two corners of the panel, the close button and clock stand next to them, not overlapping each other.
- Badge "Ad": Android squares all 4 corners, iOS covers all 4 corners 4pt, everywhere. Preview in Editor according to the currently selected build target.
- "Ad" and AdChoices badges in the two upper corners of the media are displayed: the video corner in the rectangular box with the video, the icon corner when the icon stands in place of the image.
- The image in the rounded frame stands on its own matte copy (interstitial, end card, app open card, half screen panel, rectangular box), so that the rounded corners cut the matte version, not the creative. The cell has the image next to it and the button is in a separate row below: the watermark stops at the foot of the image row, not below the button. iOS: open app placed on dark game photo instead of black background; Horizontal cards leave enough rounded corners.
- The matte copy of the creative is no longer darkened, preserving the color of the creative. The closing button and watch stand on it have a translucent dark disc and white markings, readable on any color.
- The matte copy is concentric with the creative: the center of the copy coincides with the center of the image, the copy is as big as the image or larger enough to cover the background, instead of cutting in the middle according to the background (deviating from the image when the background runs to one side, like the banner of an end card). Preview in Editor is the same.

### Fix

- iOS: text and image side by side are narrower than Android; now as wide as Android.
- The rectangular box containing the text must be slightly shrunk to show enough time to display the text at the correct size. Previously, the real layout built the text at its original size, so the text was cut off, the layout was eliminated, and the cells fell to a poorer layout or did not appear.
- Android: buttons in narrow text columns no longer bulge forever. The text of the newline button makes the button taller, and the higher button makes the text larger, so the layout next to the image is unfairly eliminated.

## [3.0.0] - 2026-11-27

Large version: ad colors follow the light and dark theme of the device, color settings are no longer available.

### Change

-  `Interstitial` covers the entire screen, like full-screen ads on networks. Close button and clock in the upper two corners. The largest image can be in the middle: under the row of controls with full width, or reaching the top of the screen between the two columns of controls, whichever way makes the image larger (horizontal screen: image on the left). The app strip at the foot reads from the left: icon next to name, description, buttons. Text and buttons are up to 560dp wide on tablets. `AppOpen` is still the card in the middle of the screen, the game darkens in the background.
-  `EndCard` is the app's store page: creative as the top banner (maximum 40% height), placed on its own dark copy stretching from the top edge of the screen to the bottom of the image; Below the icon next to the name and advertiser, there is a row of stars | price | store (only what the ad has), description, button at the bottom. Horizontal screen: banner on the left, store page on the right. Android below 12 cannot dim ( `RenderEffect` from API 31): the background just dims.
-  `FullScreenAd.Settings.BackgroundColor` , `HalfScreenAd.Settings.BackgroundColor` , `RectAd.Settings.BackgroundColor` and `AdColor` are no longer available. Full-screen ads, half-screen panels, rectangular boxes and open app bars have the face color of the device's theme (light `#FFFFFF` , dark `#29292B` ), text and buttons follow the same theme; button `#0A57D1` in light theme, `#1A73E8` in dark theme.
- Photos (not videos) need to be at least 120dp each side in all formats: smaller cells or panels mean the ad currently has no images. If a box needs an image, make it at least 120dp.
- The open app card has a 20% white border, so that the dark card or dark image is still separate from the dark game.
- The open app bar is 48dp high, contains the icon, game name (maximum 40% of screen width) and status, anchors the right edge, the right end runs out of the screen.
- The half screen panel leaves a 42dp high control strip for the close button and clock.
- The ad's text fills the entire screen according to the device's font size, maximum 1.3 times; The app name on the card has a maximum of 3 lines.
- Rating is drawn the same way in every ad: the five stars are highlighted in yellow `#FBBC04` to the app's score, the last star is partially highlighted, the star is grayed out according to the theme, then the gray score, for example ★★★★☆ 4.3.
- Badge "Ad" is a gray box `#5F6368` with white letters, 4dp rounded corners (previously it was a yellow box with black letters); Bold font size 11 in full-screen and half-screen ads, size according to cell in rectangular box.
- The "Ad" badge and AdChoices mark are located close to the two upper corners of the image in full-screen ads, half-screen panels that arrange images on text, and left/right image templates of rectangular boxes; "Ad" is then square along both sides of the image corner, only rounding the corner protruding into the ad. Background image template for a rectangular cell: the name is shorter than the icon with enough space so the badge stands next to the icon, above the name, instead of in the corner of the cell.
- The image touching the rounded corner (app open tag, background image template of the rectangular box) stands back from the rounded corner by a distance of R(1−1/√2), 6dp with an angle of 20dp, so no pixels of the creative are cropped: native policy only allows the image to lose width, the video must not lose anything.
- The close button and the clock share the same disk, following the tone of what lies below: on a dark background (dark game around the open app card, blurry version of the end card on the vertical screen, dark theme) matte white disk, bright mark `#E3E3E3` ; on bright theme, matte black disc, dark mark `#444746` . The ✕ mark is the same size and sharpness in all formats, like Google's and `com.riseon.ads` 's fake ad.
- The AdChoices mark is not cut off by rounded corners. iOS: mark drawn in `GADAdChoicesView` of the pack, assigned to `GADNativeAdView.adChoicesView` .
- The preview in the Editor draws on the Editor's light and dark theme, the same color as the device.

### Upgrade from 2.1.0

1. Remove the lines assigning `BackgroundColor` in `FullScreenAd.Settings` , `HalfScreenAd.Settings` and `RectAd.Settings` , and all places where `AdColor` is used.
2. The rectangular box is now always opaque, taking on the color of the theme's face: if any game has a transparent box so that the game image can be seen through the ad, that image will no longer be visible. Placeholder for when there is no ad but still needed.
3. If the cell or panel is smaller than 120dp, if you need an image, expand it to at least 120dp.

## [2.1.0] - 2026-11-26

### Added

-  `FullScreenAd.Settings.Layout` ( `FullScreenLayout` ): `Interstitial` , `AppOpen` , `EndCard` . When `RedirectOnClose` is off, `AppOpen` has a "Continue to app" bar at the top of the screen with the game icon and name, replacing the close button and clock; Turn it on and it looks like `Interstitial` . `EndCard` puts the app in front of the photo.

### Change

- A full-screen ad is a white card with rounded corners in the middle of the screen: image, icon, name, centered description and pill-shaped button; Horizontal screens have images on the left, text on the right; If the screen rotates after the ad has loaded, or the window changes size while the ad is showing (rotate, fold, split screen), the card will re-arrange to the new size.
- Full-screen ads on Android rotate according to the game like on iOS, instead of always being vertical.
- The button is a borderless `#1A73E8` pill, cornered icon, rounded "Ad" badge, in all ad types. The close button and clock of full-screen and half-screen ads are circular.
- The blank star of the rating turns gray on a light background (previously white, disappears on a light background and on the card).
- Previews in the Editor draw the new style: cards, open app bar, AdChoices sign, and sample creative. Clicking on ad opens the AdMob page.

### Fix

- iOS: game crashes when retrieving a loaded native ad to use, usually right when a full-screen ad appears and loads the next ad: ad is released before being read.

## [2.0.1] - 2026-11-20

### Change

- Need Unity 6000.3, the version being used for development: `package.json` records `unity` , so Package Manager does not install the package into the older Unity project.

## [2.0.0] - 2026-11-20

### Change

- Need Odin Inspector like every RiseOn package: every assembly only compiles when `ODIN_INSPECTOR_4_1` is present, without Odin the project reports an error from `RiseOn.Ads.AdMob.Native.Requirements` . Pack does not use Odin; The general rule is that all packages install the same.

## [1.0.0] - 2026-11-20

First version.
