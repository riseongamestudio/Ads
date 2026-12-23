# Chain

For installation and setup, see [RiseOn Ads](../../README.md).

Things that are not obvious from reading each file.

## Why is there a thread rule?

The full-screen cover stops the Unity engine (sound included), so the game does not run under the ad and only the packs put anything on top of it. So between two ads of a chain, Unity's player loop does not run: the previous step's "ad closed" callback must arrive on the SDK's thread, and the next step must be shown from that same thread.

A mediation therefore declares two things for each format:

| | Meaning | Who needs it? |
|---|---|---|
| `CallsBackOffLoop` | The listener is called directly on the SDK thread, without waiting for the player loop | Every step that has a next step |
| `ShowsFromAnyThread` | `IsReady` and `Show` can run on any thread | Every step but the first |

| Mediation | Format | `CallsBackOffLoop` | `ShowsFromAnyThread` |
|---|---|---|---|
| AdMob | Google formats (except rewarded on iOS) | yes | no |
| AdMob | Rewarded, rewarded interstitial on iOS | no | no |
| AdMob | Native (`com.riseon.ads.admob.native`) | yes | yes |
| MAX | all | yes | no |
| LevelPlay | Interstitial, rewarded on Android, iOS | yes | yes |
| Fake ads in Editor | all | yes | yes |

AdMob rewarded on iOS cannot be followed by another step: since GMA 11.1 the plugin sends the reward event to the Unity thread, so under the cover it only arrives after the ad has ended.

Unity's LevelPlay API sends every event through the player loop. So LevelPlay interstitial and rewarded go through the pack's own bridge to LevelPlay's native API (`RiseOnAdsLevelPlay.androidlib`, `ROLevelPlayFullScreenAd.m`): events arrive in order on the bridge's own thread (on iOS, a serial queue), and the bridge holds the close event for up to 1 second, waiting for the network to report a reward that comes after the close.

The chain drops whatever cannot run. If the first step is not `CallsBackOffLoop`, the following steps are dropped (with a log). If a later step's mediation does not meet both requirements, it is skipped and the next mediation in the priority list is tried. For example, an AdMob interstitial followed by a native end card runs in full; AdMob on iOS shows only the rewarded ad.

## Covers

If the first step is `CallsBackOffLoop`, the cover goes up before it, also for a one-step chain (`ShowAsync(format)`), and always comes down after the last step, even when a step fails or throws. Without `CallsBackOffLoop` there is no cover: the SDK stops the game as usual.

A chain with only one App Open ad has no cover either: that ad has no background, so the game shows around it. While it is up, the banner, MRec and native slots leave the screen, and come back as your game wants them when it closes.

## Result

`AdChainResult.Skip` is `NotReady` when the first step is not ready: the chain shows nothing. A later step that is not ready is skipped and the chain continues. `Rewarded` is true when any rewarded step pays a reward.

A chain from `AdsSdk.Chain()` leaves out a step, when you add it, if its format is suppressed (`AdsSdk.SetSuppressed`). If no step is left, `Skip` is `Suppressed` when a step was blocked, or `NoStep` when the chain had no steps. A blocked rewarded step still sets `Rewarded`: blocking takes away the ad, not the reward.

## How to close ad native

Each native step has its own `AdCloseSettings` (countdown, close button, redirect), taken when you call `Then`: `AdChain.Then(format, close)` and `AdCollapsibleChain.Then(close)` use the `close` you pass; `AdChain.Then(format)` and `AdCollapsibleChain.Then()` use the format's **Close** in the Formats section. Non-native formats ignore `close`.

## Collapsible

`AdCollapsibleChain` takes the first mediation in the priority list that has an ad ready and shows the whole chain with it. The first ad slides in, and its `onDisplayed` comes after the slide finishes. The last ad slides out when the player closes it; closing with a redirect does not slide. The half-screen cover appears only under an ad that another one will replace, so the next ad takes its place without showing the game. `Run()` returns the number of ads shown. `AdsSdk.HideCollapsible()` ends the running chain.
