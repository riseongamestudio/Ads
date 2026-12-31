# Mediations

For installation and setup, see [RiseOn Ads](../../README.md).

Things that are not obvious from reading each file.

## Write a mediation

A mediation is a plain `[Serializable]` C# class that implements `IAdMediation` and the format interfaces it serves, has an empty constructor, and lives in a runtime assembly. The settings page adds one instance of each such class to the Mediations list. The settings save it with `SerRef<IAdMediation>`, so if you rename its class, namespace or assembly, update the asset in every project.

- `Id` is how priority lists and Remote Config name the mediation. If you change it, the saved lists point to nothing.
- `InitializeAsync` receives only the formats whose priority list names this mediation: on a device, the running platform's lists; in the Editor, if the lists are split by platform, those of the current build target (iOS, or Android for every other target). Load only those formats. `AdUnitId.Value` returns the unit id of the running platform; in the Editor, the Android one, or the iOS one when Android's is empty.
- Format looks (banner position, adaptive ...) belong to the Formats section of the page, not to the mediation: read `IAdMediationContext.Formats` and translate it to your SDK's style. Do not declare your own fields for them. `Formats` is the same on both platforms.
- A native ad's close button comes with each show, through the `close` parameter of `IAdMediationFullScreen.Show` and `IAdMediationNativeCollapsible.ShowCollapsible`: the `close` your game passed, or the format's **Close** on the page. Set the close button from this parameter, not from **Close** in `Formats`. Non-native formats ignore it.
- The native ad's color has no setting: it follows the device's light or dark theme.
- If you are given a format your SDK does not support, log an error telling the user to take it off the priority list; do not throw.
- Every show ends with exactly one `OnClosed` or `OnFailed`, even when it is refused because it is not ready. A reward calls `OnRewarded` before `OnClosed`.
- Retry after a load error with 2, 4, 8 ... up to 32 seconds. The native ads of `com.riseon.ads.admob.native` retry on their own, so the adapter must not add another retry.
- Report every successful load, refresh and preloaded ad through `IAdMediationContext.ReportLoaded(in LoadedAd ad)`. Supply the format, your mediation id, the SDK's network name and its per-ad id. Use no configured unit id as a substitute; `LoadedAd` converts null network names and ids to empty strings. `AdsSdk.Loaded` delivers that snapshot on Unity's thread.
- Report revenue in real money (not micros) through `IAdMediationContext.ReportPaid`, from any thread; the pack moves it to the Unity thread and raises `AdsSdk.Paid`. Fill `AdImpression.Placement` with the placement passed to the show: take it from the SDK's impression if the SDK receives it at show time (like MAX), else remember the placement of the format's last show.
- For `CallsBackOffLoop` and `ShowsFromAnyThread`, see [Chain](../Chain/README.md). A format whose SDK sends events through the player loop gets no cover and cannot be chained.
- In the Editor the pack does not give non-native formats (banner, MRec, interstitial, rewarded, rewarded interstitial, app open) to the mediation: `InitializeAsync` receives only native formats, and the pack draws fake ads for the rest. So a mediation with no native format does not get `InitializeAsync` in the Editor.

## SDK debugging tools

If the SDK has a debugging tool, implement `IAdMediationDebugger`, and [`AdsDebugger`](../Debugger/README.md) shows a button for it.

- `DebuggerName` is the tool's name as the SDK docs call it ("Ad Inspector").
- `OpenDebugger(done)` is called on the Unity thread. If the tool opens, call `done(null)`; otherwise call `done` with what the tester must do first ("AdMob has not started"). You can call `done` from any thread.

## Draw the SDK settings

The runtime cannot reference the SDK's settings types (they are in the Editor assembly), so the mediation calls `AdsEditorHooks.DrawMediation(this)` in `[OnInspectorGUI]`, and the adapter's Editor assembly registers the drawer with `AdsEditorHooks.RegisterMediationDrawer`. `AdsSdkSettingsGui` (Core editor) draws the SDK settings file in place. Keep out fields that conflict with the pack's consent, and report them as errors with a **Disable** button when they are on.
