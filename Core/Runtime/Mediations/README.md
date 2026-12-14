# Mediations

Integration Dev see [RiseOn Ads ](../../README.md) for general installation and configuration.

Things that are not immediately apparent when reading each file.

## Write a mediation

A mediation is the pure C# class `[Serializable]` , which implements `IAdMediation` and the format interfaces it serves, has an empty constructor, and resides in the assembly runtime: the settings page automatically adds an instance of each such class to the Mediations list. Settings saves it with `SerRef<IAdMediation>` , so renaming the class, namespace or assembly of mediation must edit the assets of each project.

-  `Id` is the priority list string and Remote Config used; Instead, the saved lists point to empty space.
-  `InitializeAsync` can only receive formats with the name mediation in the priority list: on the machine is the list of the running platform; In Editor, the platform separation list is the list of the currently selected build target (iOS, or Android for all other targets). Mediation only loads those formats. `AdUnitId.Value` returns the unit id of the running platform; in Editor is for Android, the empty Android box is for iOS.
- The current formatting (position, adaptive of the banner...) belongs to the Formats section of the page, not to mediation: mediation reads `IAdMediationContext.Formats` and changes to the SDK style, do not declare separate fields for those things. `Formats` is the same on both platforms.
- The native ad's close button comes with each display, via the parameter `close` of `IAdMediationFullScreen.Show` and `IAdMediationNativeCollapsible.ShowCollapsible` : is `close` the game passes into the display call, if not then **Close** of the format on the page. Mediation sets the close button according to this parameter, not reading **Close** from `Formats` . Non-native formats ignore it.
- Ad native color has no setting: according to the light and dark theme of the device.
- Any format that the SDK does not support but is still delivered will log the "take it off the priority list" error, not throw it.
- Every time the show ends with exactly one `OnClosed` or `OnFailed` , even if the show is rejected because it's not ready. If there is a reward, `OnRewarded` comes before `OnClosed` .
- Retry when loading error: 2, 4, 8... up to 32 seconds. Native of `com.riseon.ads.admob.native` retries internally, the adapter does not retry the stack.
- Revenue reported in real money (not micros) via `IAdMediationContext.ReportPaid` , from any thread; pack returned to the Unity thread and reported `AdsSdk.Paid` . Placement passed to the show comes with `AdImpression.Placement` : SDK receives placement when showing (like MAX) it is taken from the SDK's impression, otherwise mediation remembers the placement of the most recent show of the format.
-  `CallsBackOffLoop` , `ShowsFromAnyThread` : see [Chain ](../Chain/README.md) . Any SDK that indicates events through the player loop does not have a mask and cannot be connected.
- In the Editor, the pack does not assign non-native formats (banner, MRec, interstitial, rewarded, rewarded interstitial, app open) to mediation: `InitializeAsync` only accepts native formats, and the pack draws fake ads instead of the rest. Mediation does not have any native format so `InitializeAsync` is not called in the Editor.

## SDK debugging tools

If the SDK has its own debugging tool, mediation installs `IAdMediationDebugger` , and [ `AdsDebugger` ](../Debugger/README.md) shows a button for it.

-  `DebuggerName` is the tool name according to the SDK documentation ("Ad Inspector").
-  `OpenDebugger(done)` is called on the Unity thread. If you can open it, call `done(null)` , otherwise `done` with what the tester needs to do first ("AdMob has not started"); `done` can be called from any thread.

## Draw the SDK settings

The runtime cannot reference the SDK's type settings (they are located in the assembly Editor), so mediation calls `AdsEditorHooks.DrawMediation(this)` in `[OnInspectorGUI]` , and the adapter's assembly Editor registers the drawing as `AdsEditorHooks.RegisterMediationDrawer` . `AdsSdkSettingsGui` (Core editor) draws the SDK settings file, hides cells that conflict with pack consent and displays errors with the **Disable** button when they are enabled.
