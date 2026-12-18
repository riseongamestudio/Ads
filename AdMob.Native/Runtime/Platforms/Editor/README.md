# Preview AdMob.Native in the Editor

[← Integrated Contract ](../../README.md) · [← Main README ](../../../README.md)

Dev uses preview in Play mode to see form, text, theme and location in the game. UIDocument/UI Toolkit receives interactions; uGUI only draws, has no Button or GraphicRaycaster and does not need the game's EventSystem. The close button, CTA, creative, icon, AdChoices and app return bar keep the position to receive clicks according to the part being drawn, even when the panel slides, hides/re-shows, changes size or safe area. Preview creates synthetic creative right after the show; Does not simulate network, dwell, retry or ad rotation. Dev checks real network creative and video on separate devices. Forms that respond to screen/cell sizes like [interface description ](../../../README.md#the-interface-the-player-sees) ; The two native transports are still independent implementations, and do not take preview pixels as native certification.

## Assembly and threads

The maintainer holds the preview as the runtime assembly with the constraints `UNITY_EDITOR` and `ODIN_INSPECTOR_4_1` , `includePlatforms` empty. Unity needs assembly runtime to attach MonoBehaviour uGUI using AddComponent; constraint removes preview from player. Bootstrapper only installs when running the Editor. Callback runs directly on the Editor thread.

## Layering

Dev sets the game's canvas under the smallest number in `NativeAdEditorLayers` , or proactively resets the three fields before creating the ad according to the application's canvas order:

| Floor | Field | Default |
|---|---|---|
| Full-screen | `FullScreen` | `30000` |
| Half screen | `HalfScreen` | `30000` |
| Rect | `RectAd` | `30000` |

Dev uses the default to receive previews in the OS range, under Consent 31000 and fake store IAP 32000. PanelSettings receives input using canvas order +0.5. The AdMob adapter sets these numbers using the corresponding sorting order stub of Ads Core, without adding offset. Preview unchanged `Time.timeScale` ; The game dispatcher class automatically pauses. The sliding panel only moves the position, keeping the size; The callback is displayed and the cooldown begins when the slide in is completed.

## Visuals and controls

Developers view colors according to Editor theme, Android square marks or iOS rounded corners according to build target. Creative composite featuring gradients, bright discs and lettering; blur taken from the same image, keeping the brightness. The safe area only contains the content, while the background/blur covers the outside. Standard CTAs and narrow rows use the same priority order of headline → advertiser/star → body as native forms. Icon identity appears in square/rounded box and lower row; The small cell does not hold the tiny media slot. Multi-line text only displays complete lines, single-line text scrolls in the frame when there is no new line space. The timer expires to clear the space for content; markers/controls avoid each other.

Dev clicks creative, icon or CTA to open the AdMob page, click AdChoices to open the explanation page. Backgrounds and empty spaces do not trigger ads. When the panel is sliding in/out, the part of the panel that is still visible is kept touching so that the game UI below does not receive operations; Advertising actions only work after sliding in. When the panel is hidden, the touch hold area is removed. Dev changes the direction of the full-screen preview to receive a new input area according to the newly reconstructed card; control and app return bar keep their own lifecycle. This is an operation to check Editor integration and not create real advertising impressions.

The maintainer keeps the themed round control on all forms, even on blur. Control only holds the place while it is active; When the timer expires, the content will be rearranged in that frame. Preview the position on the blur first, reserve a strip of 42 units when controlling the asset; The trace step does not drag the control back to creative. Icon media aspect-fit according to slot and geometry, not limited by number of bitmap pixels. Scrim dim all panels.
