# RiseOn.Ads.AdMob.Native

AdMob's native ads display in three styles: full screen, half screen (collapsible) and game reservation box (list box, MRec). Runs on Android and iOS, with preview in Editor.

Package `com.riseon.ads.admob.native` , namespace `RiseOn.Ads.AdMob.Native` . Pack depends on Ads 6.0.6 and Google Mobile Ads plugin as required in the table below. Developers can use the renderer API directly to manage placements themselves, or use the Ads AdMob adapter to coordinate ads. Developers use AdsSdk.Boot when initializing via adapter; Installing a separate renderer does not automatically run mediation. Developer compares [class order ](#class-order) when stacking preview with other UI.

## Contents

- [Requirements](#requirements)
- [Installation](#installation)
- [Overview](#overview)
- [The interface the player sees](#the-interface-the-player-sees)
  - [Check size and fallback](#check-size-and-fallback)
- [Build and initialize](#build-and-initialize)
- [Quick start](#quick-start)
  - [Create placements](#create-placements)
  - [Half screen: height and slide](#half-screen-height-and-slide)
  - [Pause](#pause)
  - [The callback arrives on the native thread](#the-callback-arrives-on-the-native-thread)
  - [Rectangular box](#rectangular-box)
  - [In the Editor](#in-the-editor)
- [Class order](#class-order)
- [Components](#components)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

The following dependencies are automatically installed by Package Manager according to `package.json` ; project does not need to enable additional modules manually.

| Dependency | Version | Purpose |
| --- | --- | --- |
| `com.unity.modules.androidjni` | 1.0.0 | Runtime Android Java Bridge |
| `com.unity.modules.uielements` | 1.0.0 | UIDocument, preview and debugger |
| `com.unity.modules.imgui` | 1.0.0 | Inspector and configuration page in Editor |


| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 | | Version being used for development |
| [Odin Inspector](https://odininspector.com) | Install manually from Asset Store | The pack does not use Odin, but all RiseOn packs need it, for the same installation |
| `com.google.ads.mobile` 11.5.0 | Resolved automatically from `package.json` , from OpenUPM | Google Mobile Ads plugin for Unity. It includes the native SDKs (Android `play-services-ads`, iOS pod `Google-Mobile-Ads-SDK`) |
| `com.riseon.ads` 6.0.6 | Resolved automatically from `package.json` , from the RiseOn registry | Shared preview renderer |
| `com.unity.ugui` 2.7.0 | Resolved automatically from `package.json`  | Preview in Editor |

"Auto-install" means Package Manager automatically gets the version from the Unity Registry and the registry declared in the manifest, even when installing the package using git URL. Odin is not available on UPM so it must be installed into the project first. Without Odin, the project reports an error from `RiseOn.Ads.AdMob.Native.Requirements` .

## Installation

**Registry RiseOn** (recommended): add RiseOn registry with scope `com.riseon` , and OpenUPM with scopes `com.google` , `com.cysharp` (Core's Google Mobile Ads and UniTask plugin), to `Packages/manifest.json` , then add package:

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
      "scopes": ["com.google", "com.cysharp"]
    }
  ],
  "dependencies": {
    "com.riseon.ads.admob.native": "6.0.28"
  }
}
```
<!-- /riseon:self-install -->

**Git URL**: dependencies are still taken by version from the registry, so the manifest needs the RiseOn and OpenUPM registry as in the example above. Then *Package Manager → + → Add package from git URL*:

```
https://github.com/riseongamestudio/Ads.git?path=/AdMob.Native
```

**Local directory**: `"com.riseon.ads.admob.native": "file:D:/path/to/Ads/AdMob.Native"` .

## Overview

| Type | Class | Purpose |
|---|---|---|
| Full screen | `FullScreenAd` | App open, interstitial, end card |
| Half screen | `HalfScreenAd` | Collapsible on the bottom half of the screen; `HeightRatio` is the hidden part |
| Rectangular box | `RectAd` | A game cell places and sizes: a cell in the list (in-feed), a block like MRec; Each cell has one instance |

Ads are drawn using the operating system's native view, overlaying Unity. Assembly core holds the API and state machine; two Android/iOS assembly transports compiled together in the Editor; player only contains the target platform's transport. Dev uses preview UIDocument/UI Toolkit to interact, uGUI to draw in the Editor. Bootstrap automatically plugs the correct platform into the core at startup. Pack only takes care of loading and displaying; The game's policies (ad removal pack, frequency, remote config) are on the game side, before calling pack.

## The interface the player sees

Dev selects form by `FullScreenLayout` , `HeightRatio` or size of `RectAd` ; pack automatically arranges creative, listing (icon, text and CTA) in safe area. Dev checks the light/dark theme on the device; preview uses Editor's theme.

| Form | Dev checks when integrating |
|---|---|
| Interstitial / End card | Creative is located next to or above the listing according to usable area; Both the image and listing are in the safe area. |
| App open | Card on dark game background; pill “Continue to app” is the exit, there is a spinner when waiting and a chevron when waiting is over, no separate X. Dev uses `RedirectOnClose` to choose whether to open an ad when pressing pill. |
| Half screen panel/rectangular panel | Photos/videos located next to or on the listing; Still images can be used as background with scrim. Dev checks the Plain/Background corner and listing rules below. |
| Compact row | With a safe height below 120 dp/pt and Plain layout, the developer checks an icon-text-CTA row between two control groups. The video must fit into the media area; layout that does not fit is rejected. |

Dev checks fallback in order: media at recipe font size → media at last tier → icon changes image when `MediaAspect <= 0` and has icon → Plain (listing only), at recipe size then last tier. Each time you test media, consider Side/Stack, then the Background for the still image in the panel is high enough. Photos that do not fit will be discarded; icon does not replace an existing image. Dev checks that image replacement icon only appears in Side/Stack at recipe font size, uses 120 dp/pt each side as media and not as background. Dev checks the icon identity at the icon position in the listing, including Plain and when the icon also stands in place of the image.

When both Side and Stack fit, the developer checks that Stack prioritizes vertical frames, Side prioritizes horizontal or square frames, unless the other type gives creative area greater than ×1.2. With the same creative and content, the dev compares each frame size; Increase both width and height and you can change styles multiple times. Dev checks the stack to keep the image at 120 dp/pt each way before adding text; Icons in column-style listings must fit the width of the content area.

Dev checks the blurred background covering the empty area around the creative and keeping the brightness; videos use still images provided by the SDK, or theme colors when still images are missing. In Side, the blur covers the entire media column, including the outside of the safe area; The image is centered in the safe section of the column. Dev checks the image color to keep the whole image, avoiding rounded corners; just the background/blur overlaid below the notch.

### Check size and fallback

Dev checks the text, keeping the whole lines and the mark... on the last line beyond the frame. With a non-scrolling headline, the developer checks the first 25 characters with a punctuation mark… or the entire shorter name. Dev checks the Row to collect the icon before removing the content and the listing keeps the icon identity when the ad has an icon.

Dev checks CTA to keep text label when frame is narrow. In the last tier, the word listing uses 11 sp/pt; Row can shrink the CTA/icon by height and use `HeadlineScroll` / `ActionScroll` to scroll the headline one line and then scroll the CTA label as needed. Dev checks text movement in preview and on the device by observing over time.

Dev checks Ad/AdChoices in two corners of the creative color in Side/Stack, including the image change icon. With the Collapsible/InFeed panel in Plain and Background, the dev checks the two marks in the two corners of the panel in the safe area; X/timer below its mark. The two cut corners are equal and both make room for the control when there is a control, so that the listing keeps its position when the timer and X are on different sides. Marks and images avoid rounded corners of the frame.

Dev checks how to select the listing area of ​​the Plain/Background panel at each level of content removal:

1. Dev checks whether the listing is completely wide when centered and does not touch the two corner areas; If not touched, keep the tested content and display it in the middle of the panel under the corner strip.
2. If there are no results, the developer checks the narrow area between the two corners, the full height of the area in the panel, with the listing vertically centered.
3. If the narrow area does not fit, the dev checks the wide area under the two corners, centering it in that low part.

Dev checks enough attempts at each level before adding content. For Background, the dev checks the listing to be at least half the safe height and the image avoids both control positions, including the side opposite the currently displayed control. With the full screen Plain high enough, the dev checks the check mark above the listing and the control in the safe area corner; app open uses pill as the exit.

Dev checks the compact row to leave a gap between the content area and the control/mark group on each side. When there is no control, or the control is next to a mark, the two marks are centered vertically in the row. With a safe height of 32 dp/pt, the control is below the mark; Below this threshold, the control is either to the right of Ad or to the left of AdChoices. Dev checks marks, glyph controls and numbers according to frame; Vertical padding gives way to CTAs when rows are low. Dev uses `PanelHeight` to place the game UI close to the panel; Detailed dimensions and capture checks are in [tools/native-layout/README.md ](https://github.com/riseongamestudio/Ads/blob/6218b5a719053249f038dfeabb49d2eaeee2db63/tools/native-layout/README.md) .

Dev checks that X/timer has the same form on Android, iOS and Editor, reads the correct count immediately upon display and through reorders. Dev uses SDK's pause/sound button when watching real video; Touching the video means clicking to open the ad's store/link.

Developers use preview to check layout, theme, text length, safe area and canvas layer at Game view sizes; creative and AdChoices are synthetic content. Dev checks square Ad badge in Native preview; The app icon on the pill is 6 pt for iOS targets and round for other targets, the spinner uses theme font color. Dev checks actual creative on the device.

## Build and initialize

Dev plays real ads, choose Android or iOS. Dev build desktop or WebGL still retains the package, no need to configure mobile ID; pack logs an error when initializing before the first scene and does not create a native client. Subsequent API calls do not return platform errors, readiness remains false and the overlay command returns unsupported error events. Android uses **Standard** in Assets > Google Mobile Ads > Settings; Next-Gen lacks the native-ad classic class so it is blocked. When installing the AdMob adapter, the Ads page shows this error at the top of the page with the **Use Standard** button. Preview still runs in Editor. Dev creates ad after `SubsystemRegistration` and after Google Mobile Ads initializes; Missing bootstrap causes `InvalidOperationException` in constructor.

## Quick start

### Create placements

Each full-screen or half-screen placement is an instance that lives for the entire life of the app, created once at startup, after Google Mobile Ads has been initialized:

```csharp
using RiseOn.Ads.AdMob.Native;

var interstitial = new FullScreenAd(new FullScreenAd.Settings {
    AdUnitId = "ca-app-pub-xxxxxxxx/yyyyyyyy",
    Format   = "interstitial",                 // placement name, included with every OnAdPaid
    Close    = new CloseSettings { Cooldown = 3 },
});
interstitial.OnAdPaid   += info => LogRevenue(info.Format, info.Value, info.Currency);
interstitial.OnAdHidden += OnInterstitialClosed;
interstitial.Load();      // call once; pack refills automatically

// when needed
if (interstitial.IsReady()) interstitial.Show();
```

- Results are displayed via `OnAdDisplayed` , `OnAdDisplayFailed` , `OnAdHidden` .
-  `OnAdLoadFailed` with `AdError.PoolStalled` (-3): 5 consecutive ads of a unit that does not fit anywhere that is asking for an ad, so the pack stops loading that unit. The error log records the sizes tried. Loosen the box or panel to make enough room; If the unit sends a video where the ad display is under 120dp, set the Media type of the ad unit to Image on AdMob. The pack is refilled when there is room, please ad in a size that has not been tried.
- Colors cannot be set: background, text and buttons according to the light and dark theme of the device; If the app card is open, the game will be behind. Rectangular panels and half-screen panels also carry the theme's face color.
- For any placement that shows the second ad as soon as the first ad closes, set `CacheSize = 2` .
-  `CloseSettings` determines the close button: timeout ( `Cooldown` ), button placement edge ( `CloseSide` ), clock position ( `TimerSide` ), whether clicking close opens an ad ( `RedirectOnClose` ); Can be changed later with `SetClose` .
-  `Layout` select arrangement; leave blank as `Interstitial` . Set at creation time, do not change later.

  How to arrange each form and cases of missing media in [Player interface sees ](#the-interface-the-player-sees) . Ads rotate according to the game.

### Half screen: height and slide

```csharp
var collapsible = new HalfScreenAd(new HalfScreenAd.Settings {
    AdUnitId    = "ca-app-pub-xxxxxxxx/wwwwwwww",
    HeightRatio = .5f,
});

float height = collapsible.PanelHeight;   // Available immediately, before loading ads
collapsible.Show(slideIn: true, slideOutOnClose: true);
collapsible.Hide(slideOut: true);         // hidden by code
```

- Dev uses `PanelHeight` to place content tightly behind the panel, according to **platform units**: pixels on Android, points on iOS, pixels `Screen` in Editor. Get this number right: height does not depend on creativity. When comparing by dp/pt, the dev uses `min(screenHeight, max(requestedSafeHeight + bottomInset, 15 + bottomInset, 32))` , with `requestedSafeHeight = normalizedRatio * screenHeight` and `bottomInset` as the bottom safe inset. Dev normalizes `HeightRatio` before multiplication: finite values ​​are clamped to `[0,1]` , while `NaN` or infinity uses `0.5` as `normalizedRatio` . Distinguish between safe height floor 15 dp/pt ( `NativeLayout.PanelFloor` ) and full view floor 32 dp/pt ( `NativeLayout.AdMin` ). When reconciling pixels, take into account that Android rounds the requested height to the nearest pixel and that Android/Editor rounds each floor level to the pixel.
- Dev checks the panel at the resolved height when the creative is rendered. If the full view height lift platform requires a pre-limited step according to the screen, read the warning via `Log.w` on Android, `NSLog` on iOS or `Debug.LogWarning` in Editor. For example, with a safe height request of 20 pt and bottom inset of 20 pt, the dev receives `PanelHeight` 40 pt when the screen is high enough and there is no floor warning. Calculations with a normalized ratio that matches the most recent alarm ratio do not repeat the alarm; Another normalized ratio that generates warnings will allow the first ratio to warn again. Dev checks log with screen height 800 dp/pt, bottom inset 0, density/scale 1 and no warning ratio: string `0 -> 0.01 -> 0` gives `PanelHeight` 32 all three times and raises three warnings. Dev uses the nearest warning ratio rule when counting logs; The host does not save the set of all ratios reported during the session. The video does not fit these minimum heights so the panel is not displayed; dev increase `HeightRatio` to have enough room for at least 120 dp/pt media and content, or set the ad unit's Media type to Image on AdMob.
-  `slideIn` : panel slides up from the bottom edge. `OnAdDisplayed` fires when the slide is finished, the close button's timer starts counting from that moment; While sliding, every touch on the panel is swallowed.
-  `slideOutOnClose` : When the player presses close, the panel slides down. After sliding, the player fires `OnAdHidden` . Close style `RedirectOnClose` always hides immediately, does not slide.
- The panel does not change size when sliding, only the content is translated; The edge of the screen cuts off the exposed part.

### Pause

Full-screen ads behave like any advertising SDK: on Android it is an Activity so the system pauses itself in Unity; on iOS it calls `UnityPause(1)` when visible and `UnityPause(0)` when closed. `UnityPause` is a flag, not a count, so if anything else wants to keep the game paused through the ad, it must hold its own pause and reset it after the ad closes. Editor preview **doesn't change `Time.timeScale` . The ad has half the screen and the rectangular box doesn't pause at all.

### The callback arrives on the native thread

Events on the machine retain the native callback thread and are **not transferred** to the Unity thread; preview called directly on the Editor thread. Anything that touches Unity in the handler must be sent to the main thread ( `UniTask.Post` , `SynchronizationContext` ...). The value to be read in the callback is pre-calculated, do not let it be written through a post command to the main thread.

### Rectangular box

```csharp
var cell = new RectAd(new RectAd.Settings {
    AdUnitId  = "ca-app-pub-xxxxxxxx/zzzzzzzz",
    Format    = "in_feed",                                         // placement name, included with every OnAdPaid
    CacheSize = 2,                                                  // Admin asked the warehouse to keep it available
});

cell.SetSize(new Vector2Int(widthPx, heightPx));                    // dev calls when the cell is measured and when the cell is resized
cell.SetPosition(new Vector2Int(xPx, yPxFromTop));                   // pixel coordinates, top-left origin
cell.Show();
cell.Hide();                                                          // when the cell leaves the screen
cell.Dispose();                                                       // when removing cells from the interface
```

- Cells load automatically from the moment of creation, even if the size is not set; Create early so ads can be ready before the box appears. Cells with the same ad unit share the same inventory, keeping the largest number in their `CacheSize` : if three cells are displayed at the same time, set `CacheSize = 3` .
- Hidden cells do not keep undisplayed ads: `Hide` returns that ad to the inventory for another cell; If the ad has not appeared for 4 seconds, it will stay until the next time the same cell appears.
- Must be `SetSize` before `SetPosition` and `Show` ; `SetSize` again, the box is hidden, call `Show` again to display it at the new size. `Hide` , `SetSize` and `Dispose` cancel the pending callback `onDisplayed` ; The callback of the old show did not complete the new show.
- Only show when the cell is completely in the viewport. Packs do not draw anything without an ad, so keep a placeholder of the game below the box.
- Dev measures the cell from uGUI and converts the size and coordinates to pixels according to [integrated contract, section A11 ](Runtime/README.md#a11-integration) . Dev uses the radius determined by the InFeed recipe at 12 dp/pt; parameter `roundCornerPx` does not change the radius.

### In the Editor

Dev uses preview version with UIDocument/UI Toolkit to receive clicks, no need for game EventSystem. Drawing part uses canvas uGUI Screen Space Overlay; sorting order taken from `NativeAdEditorLayers` (see [class order ](#class-order) ), the panel receiving input stands right on the corresponding canvas (+0.5). The game's canvas must be below the smallest number in it. Dev clicks CTA to open AdMob, clicks AdChoices to open explanation page. Dev checks clicking video to open store/link on own device: touching creative/icon in preview does not open URL; Background and empty space do not receive clicks. Details: [Runtime/Platforms/Editor/README.md ](Runtime/Platforms/Editor/README.md) .

### Headless authoring

The package registers three offline Core actions for the project-owned Editor preview settings:

- `ads.admob.native.settings.create` creates `Assets/RiseOn/NativeAdMob/Resources/NativeAdMobPreviewSettings.asset` when no owner exists. It refuses duplicate owners or an occupied destination and never replaces an existing asset.
- `ads.admob.native.settings.validate` checks the owner, preview layer range and the local Google Mobile Ads SDK choice. It does not open the Google window, initialize an SDK, contact a network or touch a store.
- `ads.admob.native.sdk.use-standard` updates only the serialized Google Mobile Ads selector to Standard after preview; it is revision-bound and returns the changed asset hash. The vendor settings window remains an explicit external step.

Use the normal Core preview/apply protocol with the returned revision and plan. Vendor configuration remains an explicit external step; the headless actions never manufacture Google settings or silently switch a vendor asset.
## Class order

Many packages draw on Unity (this package, another package's screen, another SDK's banner...). No package calls any other package; The order is kept by a common table, each package places its own class according to the table:

| Class | iOS: rank in `layer.name`  | Editor: `NativeAdEditorLayers` | Android |
|---|---|---|---|
| Full-screen ad (this pack) | no hierarchy: controller is presented on all subviews | `FullScreen` | Activity |
| Full-screen cover | `3000` | The ad side now sets the same full-screen stub value | Activity |
| Half screen ads (this pack) | `2000` | `HalfScreen` | window `TYPE_APPLICATION_SUB_PANEL` |
| The screen covers half the screen | `1000` | The ad side now sets the same half-screen stub value | window `TYPE_APPLICATION_SUB_PANEL` |
| View without markup (e.g. banner of another SDK) | `0` | The ad side is placed according to the canvas stub | |
| Rectangular box (this pack) | `-1000` | `RectAd` | window `TYPE_APPLICATION_PANEL` |

- **iOS**: every layer is a direct subview of the Unity view. View set `layer.name = @"riseon.layer.<rank>"` and insert it right below the first subview (counting from bottom to top) with a **higher** rank; If not, then `addSubview` . View not marked as level `0` . On the same level, the one that comes later is on top. Each package writes its own insert function (here it is `RANLayerOrder.h` ).
- **Android**: windows are sorted by type then by add order, no insert API. The two half-screen layers are of the same type, so any window that wants to be under the half-screen ad must be **added before** advertising `Show` , and from then on until removed, it can only be hidden/shown, not added again. This contract is kept by the coordinator.
- **Editor**: dev places game canvas under fields `NativeAdEditorLayers` . Both `FullScreen` , `HalfScreen` and `RectAd` default to **30000** in the OS range. The AdMob adapter assigns the corresponding stub number from Ads Core; Developers using Native only can set three fields before creating a preview, within the 16-bit signed sorting order limit. The default preview is under the Consent box **31000** and fake store IAP **32000**.

## Components

| Document | Content |
|---|---|
| [Runtime/README.md](Runtime/README.md) | Contract integration: thread, callback, cache, error, build, layering and coordinates |
| [Runtime/Platforms/Android/README.md](Runtime/Platforms/Android/README.md) | Android only: Activity, window type, event flow, javac port, adb |
| [Runtime/Platforms/iOS/README.md](Runtime/Platforms/iOS/README.md) | iOS: ABI, pt/px, UIKit, revenue, subviews, and UnityPause |
| [Runtime/Platforms/Editor/README.md](Runtime/Platforms/Editor/README.md) | Preview Editor: UI Toolkit interaction, uGUI drawing, theme, control and sorting order |

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

Dev configures Ads initialization schedule in Bootstrap 6.0.6 profile. This adapter keeps its own mediation and SDK configuration; Core's Ads step initializes the selected mediations. Dev waits for `AdsSdk.Boot.WhenReady()` after activating boot to read the general results.

## License

MIT; see [LICENSE.md](LICENSE.md).
