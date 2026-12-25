# Preview AdMob.Native in the Editor

[← Integration contract](../../README.md) · [← Main README](../../../README.md)

Use the preview in Play mode to see the form, text, theme and position in your game. UIDocument/UI Toolkit takes the input; uGUI only draws: the canvas has no GraphicRaycaster, so no EventSystem of your game is needed. The close button, CTA, AdChoices and app return bar stay clickable where they are drawn, even while the panel slides, hides and shows again, or the size or safe area changes. The creative and icon do not react. The preview shows made-up creative as soon as you call show; it does not simulate network, dwell, retry or ad rotation. Check real creatives and video on devices. The forms adapt to screen and slot size as in [The interface the player sees](../../../README.md#the-interface-the-player-sees). The two native transports are separate implementations, so preview pixels do not certify native rendering.

## Assembly and threads

The preview is a runtime assembly constrained to `UNITY_EDITOR` and `ODIN_INSPECTOR_4_1`, with an empty `includePlatforms`. Unity needs a runtime assembly to add uGUI MonoBehaviours with AddComponent; the constraint keeps the preview out of player builds. The bootstrap installs only in the Editor. Callbacks run directly on the Editor thread.

## Layering

Keep your game canvases below the smallest value in `NativeAdEditorLayers`, or set the three fields before you create the ad (values from 30000 to 30999):

| Layer | Field | Default |
|---|---|---|
| Full screen | `FullScreen` | `30000` |
| Half screen | `HalfScreen` | `30000` |
| Rect | `RectAd` | `30000` |

With the defaults the preview sits in the OS range, below Consent (31000) and the fake store IAP (32000). The input PanelSettings uses the canvas order +0.5. The AdMob adapter sets these fields from Ads Core's layers, without adding offsets. The preview does not change `Time.timeScale`; if your game must pause, it pauses itself. A sliding panel only moves and keeps its size; `Displayed` fires and the cooldown starts when the slide-in ends.

## Visuals and controls

Colors follow the Editor theme. The Ad badge is square; the app icon on the return bar has rounded corners for an iOS build target and is round otherwise. The made-up creative has gradients, bright discs and lettering; the blur comes from the same image and keeps its brightness. Only the content stays inside the safe area; the background or blur covers the outside. The CTA and narrow rows use the same order as the native forms: headline, then advertiser or star rating, then body. The app icon appears in a square or rounded box and in the compact row; a small slot has no tiny media area. Multi-line text shows only whole lines; single-line text scrolls in its box when there is no room for another line. When the timer ends, its space is given back to the content; marks and controls do not overlap.

Click the CTA to open the AdMob page inside the Game view, and AdChoices to open its explanation page; the countdown waits until you close the page. The background and empty space do nothing. While the panel slides in or out, its visible part blocks touches so your UI underneath does not get them; ad actions work only after the slide-in. A hidden panel blocks nothing. When you rotate a full-screen preview, the card is rebuilt with new click areas; the control and app return bar keep their own lifecycle. All of this checks Editor integration and creates no real ad impressions.

The round close control looks the same on every form, including over blur. It takes space only while active; when the timer ends, the content is laid out again in that space. If the control would overlap the creative in a stacked layout, a strip of 46 units is reserved for it, and it never moves onto the creative. The icon is aspect-fitted to its slot and is not limited by its bitmap size. When a still image is the background, a scrim dims the whole panel.
