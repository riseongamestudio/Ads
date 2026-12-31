# RiseOn.Ads.AdMob.Native

AdMob native ads in three styles: full screen, half screen (collapsible) and a rect slot that your game places (a list item or an MRec). Runs on Android and iOS, with a preview in the Editor.

Package `com.riseon.ads.admob.native`, namespace `RiseOn.Ads.AdMob.Native`. The pack depends on Ads and the Google Mobile Ads plugin, as listed in the table below. You can use the renderer API directly and manage placements yourself, or use the Ads AdMob adapter to coordinate ads. With the adapter, you initialize through `AdsSdk.Boot`; installing only the renderer does not run mediation. If you stack other UI with the Editor preview, see [Layer order](#layer-order).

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
  - [Callback thread](#callback-thread)
  - [Rect slots](#rect-slots)
  - [In the Editor](#in-the-editor)
- [Layer order](#layer-order)
- [Components](#components)
- [Change log](#change-log)
- [Startup profile](#startup-profile)
- [License](#license)

## Requirements

| Dependency | Installation | Purpose |
|---|---|---|
| Unity 6000.7.0f1 or newer | Unity Hub | Editor and builds |
| [Odin Inspector](https://odininspector.com) 4.1 | By hand from the Asset Store, before this package | Editor controls; every RiseOn package requires it |
| `com.google.ads.mobile` | Automatic, OpenUPM registry | Google Mobile Ads SDK |
| `com.riseon.ads` | Automatic, RiseOn registry | Shared preview renderer |
| `com.unity.ugui` | Automatic, built into Unity | Editor preview |
| `com.unity.modules.androidjni` | Automatic, built into Unity | Android bridge |
| `com.unity.modules.uielements` | Automatic, built into Unity | Preview and debugger |
| `com.unity.modules.imgui` | Automatic, built into Unity | Editor settings pages |

## Installation

Install Odin Inspector first. Then add this to `Packages/manifest.json`. Keep the registries and packages the project already has.

<!-- riseon:self-install -->
```json
{
  "scopedRegistries": [
    { "name": "RiseOn", "url": "https://upm.riseongamestudio.com", "scopes": ["com.riseon"] },
    { "name": "OpenUPM", "url": "https://package.openupm.com", "scopes": ["com.google", "com.cysharp", "com.annulusgames"] }
  ],
  "dependencies": {
    "com.riseon.ads.admob.native": "9.0.0"
  }
}
```
<!-- /riseon:self-install -->

Git: in Package Manager, choose **Add package from git URL** and enter `https://github.com/riseongamestudio/Ads.git?path=/AdMob.Native`. Keep the registries above: the dependencies come from them.

Local: set the dependency to a `file:` path, `"com.riseon.ads.admob.native": "file:D:/path/to/Ads/AdMob.Native"`. Keep the registries above: the dependencies come from them.

## Overview

`LoadedAdInfo.Network` and `AdId` snapshot the ad source name and response id of the native ad that just loaded, before the pool starts the next request. This applies to full-screen, app open, end card, collapsible, MRec and in-feed, including preloads. The Editor reports `Editor Stand-in` and an empty id. The AdMob mediation forwards these values through `AdsSdk.Loaded`. See [Google response info](https://developers.google.com/admob/unity/response-info).

| Type | Class | Purpose |
|---|---|---|
| Full screen | `FullScreenAd` | App open, interstitial, end card |
| Half screen | `HalfScreenAd` | Collapsible over the bottom of the screen; `HeightRatio` is the covered part |
| Rect slot | `RectAd` | A slot your game places and sizes: a list item (in-feed) or a block such as an MRec; one instance per slot |

Ads are drawn with native operating system views on top of Unity. The core assembly holds the API and the state machine. The Android and iOS transport assemblies both compile in the Editor; a player build contains only the one for its platform. The Editor preview takes clicks through UIDocument/UI Toolkit and draws with uGUI. A bootstrap connects the right platform to the core at startup. The pack only loads and shows ads: your game's rules (remove-ads purchase, frequency, remote config) run in your game, before it calls the pack.

## The interface the player sees

You choose the form with `FullScreenLayout`, `HeightRatio` or the size of the `RectAd`. The pack arranges the creative and the listing (icon, text and call-to-action button, CTA) inside the safe area. Check the light and dark themes on a device; the preview uses the Editor theme.

| Form | What to check when you integrate |
|---|---|
| Interstitial / End card | The creative is beside or above the listing, depending on the usable area. Both the image and the listing are inside the safe area. |
| App open | A card over a dark game background. The “Continue to app” pill is the way out: it shows a spinner while waiting and a chevron when the wait is over. There is no separate X. `RedirectOnClose` decides whether pressing the pill opens the ad. |
| Half screen panel / rect slot | The photo or video is beside or above the listing. A still image can also be a background under a scrim. See the Plain and Background rules below. |
| Compact row | With a safe height under 120 dp/pt and the text-only (Plain) layout, you get one icon-text-CTA row between two groups of controls. A video must fit the media area; a layout that cannot fit it is rejected. |

The pack tries, in order: media at the normal font size, media at the smallest size, the icon as the picture (only when `MediaAspect <= 0` and there is an icon), then Plain (listing only) at the normal and then the smallest size. For media it tries beside (Side) or above (Stack) the listing, then, for a still image in a tall enough panel, a background. A photo that does not fit is dropped; the icon never replaces an existing image. The icon stands in for the image only in Side/Stack at the normal font size; it is at least 120 dp/pt per side and is never a background. The listing keeps the small app icon, including in Plain and when the icon is also the picture.

When both Side and Stack fit, a tall frame uses Stack and a wide or square frame uses Side, unless the other one gives the creative more than 1.2 times the area. So the same ad can switch arrangement more than once as a frame grows. Stack keeps the image at least 120 dp/pt each way before it adds text. In column-style listings the icon fits the width of the content area.

A blurred copy of the image fills the empty area around the creative and keeps its brightness. For video, it uses the still image the SDK provides, or theme colors when there is none. In Side, the blur fills the whole media column, including outside the safe area, and the image is centered in the safe part of the column. The whole image is kept, without rounded corners; only the background or blur runs under the notch.

### Check size and fallback

Text keeps whole lines, with “…” on the last line that does not fit. A headline that does not scroll keeps its first 25 characters followed by “…”, or the whole name if shorter. A Row shrinks the icon before it drops content, and keeps an icon when the ad has one.

The CTA keeps its text label in a narrow frame. At the smallest size the listing uses 11 sp/pt text; a Row can shrink the CTA and icon with its height, and uses `HeadlineScroll` / `ActionScroll` to scroll a one-line headline, then the CTA label, as needed. Watch the scrolling over time in the preview and on a device.

In Side/Stack, the Ad badge and AdChoices sit in two corners of the creative, including when the icon is the picture. In a Collapsible or in-feed panel with Plain or Background, they sit in the two safe-area corners of the panel, with X/timer below its mark. When there is a control, the two corners are cut equally, so the listing stays put when the timer and X are on different sides. Marks and images stay clear of the frame's rounded corners.

How the pack picks the listing area of a Plain or Background panel, at each level of content removal:

1. The listing takes the full width, centered, if it then stays clear of both corner areas; it is shown in the middle of the panel below the corner strip.
2. Otherwise it goes in the narrow area between the two corners, over the full height of the panel, centered vertically.
3. If that does not fit, it takes the full width below the two corners, centered in that lower part.

All three places are tried before more content is dropped. A background listing covers at most half the safe height, and the image stays clear of both control positions, including the side without the current control. In a tall Plain full-screen ad, the marks sit above the listing and the control in a safe-area corner; app open uses the pill as its way out.

A compact row leaves a gap between the content and the control/mark group on each side. With no control, or with the control beside a mark, both marks are centered vertically in the row. At a safe height of 32 dp/pt or more the control is below the mark; below 32, it is right of Ad or left of AdChoices. Marks, control glyphs and numbers scale with the frame. When rows are low, vertical padding gives way to the CTA. Use `PanelHeight` to place your UI against the panel. Detailed dimensions and capture checks are in [tools/native-layout/README.md](https://github.com/riseongamestudio/Ads/blob/6218b5a719053249f038dfeabb49d2eaeee2db63/tools/native-layout/README.md).

X/timer look the same on Android, iOS and in the Editor, and show the correct count as soon as they appear and after re-layouts. With real video, use the SDK's pause and sound buttons; touching the video counts as a click and opens the ad's store or link.

Use the preview to check layout, theme, text length, safe area and canvas layer at different Game view sizes; the creative and AdChoices there are made-up content. The Ad badge is square. The app icon on the pill has 6 pt corners for an iOS build target and is round otherwise; the spinner uses the theme text color. Check real creatives on a device.

## Build and initialize

Real ads need an Android or iOS build. A desktop or WebGL build still includes the package and needs no mobile ID: the pack logs one error at startup and creates no native client. Later calls log no platform errors, `IsReady` stays `false`, and `Show` of an overlay ad raises `DisplayFailed`. On Android, use **Standard** in Assets > Google Mobile Ads > Settings: the Next-Gen SDK lacks the classic native ad classes, so it is blocked. With the AdMob adapter installed, the Ads page shows the same error at the top. The preview still runs in the Editor. Create ads after `SubsystemRegistration` and after Google Mobile Ads has initialized; a missing bootstrap makes the constructor throw `InvalidOperationException`.

## Quick start

### Create placements

Each full-screen or half-screen placement is one instance that lives as long as the app. Create it once at startup, after Google Mobile Ads has initialized:

```csharp
using RiseOn.Ads.AdMob.Native;
using UnityEngine;

public sealed class InterstitialExample : MonoBehaviour {
    private void Start() {
        var interstitial = new FullScreenAd(new FullScreenAd.Settings {
            AdUnitId = "ca-app-pub-xxxxxxxx/yyyyyyyy",   // your ad unit
            Format   = "interstitial",                   // placement name, included with every Paid
            Close    = new CloseSettings { Cooldown = 3 },
        });
        interstitial.Paid   += info => Debug.Log($"{info.Format}: {info.Value} {info.Currency}");
        interstitial.Hidden += () => Debug.Log("closed");
        interstitial.Load();      // call once; the pack refills by itself

        // when needed
        if (interstitial.IsReady()) interstitial.Show();
    }
}
```

- The result arrives through `Displayed`, `DisplayFailed` and `Hidden`.
- `LoadFailed` with `AdError.PoolStalled` (-3): 5 ads in a row from one unit did not fit any slot asking for an ad, so the pack stops loading that unit. The error log records the sizes tried. Make the slot or panel bigger; if the unit serves video to a place whose ad area is under 120 dp, set the unit's Media type to Image on AdMob. Loading starts again when a slot asks for a size those ads were not tried at.
- You cannot set colors: background, text and buttons follow the device light or dark theme (the app open card sits over your game). Half screen panels and rect slots also use the theme surface color.
- For a placement that shows a second ad as soon as the first closes, set `CacheSize = 2`.
- `CloseSettings` sets up the close button: wait time (`Cooldown`), button side (`CloseSide`), timer position (`TimerSide`) and whether close also opens the ad (`RedirectOnClose`). Change it later with `SetClose`.
- `Layout` picks the arrangement; left empty it is `Interstitial`. Set it when you create the ad; it cannot change.

  See [The interface the player sees](#the-interface-the-player-sees) for how each form is arranged and what happens when media is missing. Your game decides how often ads show.

### Half screen: height and slide

```csharp
using RiseOn.Ads.AdMob.Native;
using UnityEngine;

public sealed class PanelExample : MonoBehaviour {
    private void Start() {
        var collapsible = new HalfScreenAd(new HalfScreenAd.Settings {
            AdUnitId    = "ca-app-pub-xxxxxxxx/wwwwwwww",   // your ad unit
            HeightRatio = .5f,
        });

        float height = collapsible.PanelHeight;   // available at once, before an ad loads
        collapsible.Show(slideIn: true, slideOutOnClose: true);
        collapsible.Hide(slideOut: true);         // hidden by code
    }
}
```

- Use `PanelHeight` to place content right against the panel. It is in **platform units**: pixels on Android, points on iOS, `Screen` pixels in the Editor. It depends only on the ratio and the screen, never on the creative. In dp/pt it equals `min(screenHeight, max(requestedSafeHeight + bottomInset, 15 + bottomInset, 32))`, where `requestedSafeHeight = normalizedRatio * screenHeight` and `bottomInset` is the bottom safe inset. A finite `HeightRatio` is clamped to `[0,1]`; `NaN` or infinity becomes `0.5`. The 15 dp/pt floor is the safe height (`NativeLayout.PanelFloor`), the 32 dp/pt floor is the whole view (`NativeLayout.AdMin`). Android rounds the requested height to whole pixels, and Android and the Editor round each floor up to whole pixels.
- When a floor raises the height, a warning is logged (`Log.w` on Android, `NSLog` on iOS, `Debug.LogWarning` in the Editor). For example, a 20 pt request with a 20 pt bottom inset gives a `PanelHeight` of 40 pt on a tall enough screen, with no warning. Only the last warned ratio is remembered, so on an 800 dp/pt screen with no inset (scale 1), ratios `0 -> 0.01 -> 0` give a `PanelHeight` of 32 each time and three warnings. A video does not fit at these minimum heights, so the panel is not shown: raise `HeightRatio` to make room for at least 120 dp/pt of media plus text, or set the unit's Media type to Image on AdMob.
- `slideIn`: the panel slides up from the bottom edge. `Displayed` fires when the slide ends, and the close timer starts then; touches on the panel are swallowed while it moves.
- `slideOutOnClose`: the panel slides down when the player presses close, then `Hidden` fires. A close with `RedirectOnClose` hides at once, without sliding.
- The panel keeps its size while it slides; only the content moves, and the screen edge clips the part that is out.

### Pause

Full-screen ads behave like any ad SDK: on Android the ad is an Activity, so the system pauses Unity; on iOS the pack calls `UnitySetPlayerPause` when the ad shows and `UnitySetPlayerPause` when it closes. `UnitySetPlayerPause` is a flag, not a counter: if something else must keep the game paused through the ad, it must hold its own pause and restore it after the ad closes. The Editor preview does not change `Time.timeScale`. Half screen ads and rect slots never pause.

### Callback thread

Events and `onDisplayed` callbacks arrive on Unity's main thread, in the order native reported them. Unity is paused behind a full-screen ad, so they arrive once it resumes.

Set `RaisesEventsOnNativeThread = true` on a placement only to act while Unity is still paused. All of its events and callbacks then arrive on the native thread, where the handler must not touch Unity.

### Rect slots

```csharp
using RiseOn.Ads.AdMob.Native;
using UnityEngine;

public sealed class RectExample : MonoBehaviour {
    public void Place(int widthPx, int heightPx, int xPx, int yPxFromTop) {
        var cell = new RectAd(new RectAd.Settings {
            AdUnitId  = "ca-app-pub-xxxxxxxx/zzzzzzzz",   // your ad unit
            Format    = "in_feed",                        // placement name, included with every Paid
            CacheSize = 2,                                // ads kept ready
        });

        cell.SetSize(new Vector2Int(widthPx, heightPx));       // when the cell is measured or resized
        cell.SetPosition(new Vector2Int(xPx, yPxFromTop));     // pixels, top-left origin
        cell.Show();
        cell.Hide();                                           // when the cell leaves the screen
        cell.Dispose();                                        // when the cell is removed
    }
}
```

- A slot starts loading as soon as it is created, even before it has a size; create it early so an ad is ready when the slot appears. Slots with the same ad unit share one stock of ads, which keeps the largest `CacheSize` among them: if three slots show at once, set `CacheSize = 3`.
- A hidden slot keeps no ad it has not displayed: `Hide` returns it to the stock for another slot. An ad that was on screen for less than 4 seconds stays for the next time this slot shows.
- Call `SetSize` before `SetPosition` and `Show`. Calling `SetSize` again hides the slot; call `Show` again to display it at the new size. `Hide`, `SetSize` and `Dispose` cancel a pending `onDisplayed`; a callback from an old show never completes a new one.
- Show a slot only when it is fully inside the viewport. The pack draws nothing without an ad, so keep your own placeholder under the slot.
- To measure a uGUI slot and convert it to pixels, see [Integration](Runtime/README.md#integration). The corner radius is fixed at 12 dp/pt by the in-feed layout.

### In the Editor

The preview takes clicks through UIDocument/UI Toolkit; your game needs no EventSystem. It draws with a uGUI Screen Space Overlay canvas whose sorting order comes from `NativeAdEditorLayers` (see [Layer order](#layer-order)); the input panel sits just above that canvas (+0.5). Keep your game canvases below the smallest of those values. Clicking the CTA opens AdMob's site inside the Game view, and AdChoices its explanation page; the ad's countdown waits until you close the page. Touching the creative or icon in the preview opens nothing, and neither do the background and empty space: check on a device that touching a video opens the store or link. Details: [Runtime/Platforms/Editor/README.md](Runtime/Platforms/Editor/README.md).

### Headless authoring

The package registers three offline Core actions for the project's Editor preview settings:

- `ads.admob.native.settings.create` creates `Assets/RiseOn/NativeAdMob/Resources/NativeAdMobPreviewSettings.asset` when there is none. It refuses duplicates or an occupied destination and never replaces an existing asset.
- `ads.admob.native.settings.validate` checks the settings owner, the preview layer range and the local Google Mobile Ads SDK choice. It does not open the Google window, initialize an SDK, use the network or touch a store.
- `ads.admob.native.sdk.use-standard` changes only the Google Mobile Ads SDK selector to Standard, after a preview; it is bound to a revision and returns the hash of the changed asset.

Use the normal Core preview/apply protocol with the returned revision and plan. Vendor configuration stays an explicit external step: these actions never create Google settings or silently switch a vendor asset.

## Layer order

Many packages draw over Unity (this pack, another package's screen, another SDK's banner and so on). No package calls another; each one places its own layer according to this shared table:

| Layer | iOS: rank in `layer.name` | Editor: `NativeAdEditorLayers` | Android |
|---|---|---|---|
| Full-screen ad (this pack) | No rank: the controller is presented above all subviews | `FullScreen` | Activity |
| Full-screen cover | `3000` | Ads Core uses the full-screen ad value | Activity |
| Half screen ad (this pack) | `2000` | `HalfScreen` | Window `TYPE_APPLICATION_SUB_PANEL` |
| Cover behind a half screen ad | `1000` | Ads Core uses the half screen ad value | Window `TYPE_APPLICATION_SUB_PANEL` |
| Unmarked view (e.g. another SDK's banner) | `0` | Ads Core's value for views over the game | |
| Rect slot (this pack) | `-1000` | `RectAd` | Window `TYPE_APPLICATION_PANEL` |

- **iOS**: every layer is a direct subview of the Unity view. Set `layer.name = @"riseon.layer.<rank>"` and insert the view just below the first subview, counting from the bottom, that has a **higher** rank; if there is none, `addSubview`. An unmarked view counts as rank `0`. Within one rank, the later view is on top. Each package writes its own insert function (here `RANLayerOrder.h`).
- **Android**: windows are sorted by type, then by the order they were added; there is no insert API. The two half-screen layers have the same type, so a window that must stay under the half screen ad has to be **added before** the ad's `Show`, and from then until it is removed it can only be hidden and shown, not added again. The coordinator keeps this contract.
- **Editor**: put your game canvases below the values in `NativeAdEditorLayers`. `FullScreen`, `HalfScreen` and `RectAd` default to **30000**. The AdMob adapter sets them from Ads Core's layers; if you use only the renderer, you can set the three fields before you create a preview (values from 30000 to 30999). The default preview is below the Consent box (**31000**) and the fake store IAP (**32000**).

## Components

| Document | Content |
|---|---|
| [Runtime/README.md](Runtime/README.md) | Integration contract: threads, callbacks, cache, errors, build, layering and coordinates |
| [Runtime/Platforms/Android/README.md](Runtime/Platforms/Android/README.md) | Android only: Activity, window types, event flow, repairing the bridge |
| [Runtime/Platforms/iOS/README.md](Runtime/Platforms/iOS/README.md) | iOS: ABI, pt/px, UIKit, revenue, subviews and `UnitySetPlayerPause` |
| [Runtime/Platforms/Editor/README.md](Runtime/Platforms/Editor/README.md) | Editor preview: UI Toolkit input, uGUI drawing, theme, controls and sorting order |

## Change log

See [CHANGELOG.md](CHANGELOG.md).

## Startup profile

You set when Ads initializes in the Bootstrap profile. With the AdMob adapter, Core's Ads step initializes the selected mediations; after you start boot, await `AdsSdk.Boot.WhenReady()` to read the overall result.

## License

MIT; see [LICENSE.md](LICENSE.md).