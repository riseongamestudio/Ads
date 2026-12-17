# Chain

Integration Dev see [RiseOn Ads ](../../README.md) for general installation and configuration.

Things that are not immediately apparent when reading each file.

## Why is there a thread rule?

The full-screen cover completely stops the Unity engine (including sound) so that the game does not run under the ad and nothing but packs interfere on top of it. As a result: between the two ads of the chain, Unity's player loop is not running, so the "ad closed" callback of the previous step must come on the SDK thread, and the next step must be visible from that same thread.

So mediation declares two things for each format:

| | Meaning | Who needs it? |
|---|---|---|
| `CallsBackOffLoop` | The listener is called directly on the SDK thread, without waiting for the player loop | Every step has a next step |
| `ShowsFromAnyThread` |  `IsReady` and `Show` can run on any thread | Every step is not the first step |

| Mediation | Format | `CallsBackOffLoop` | `ShowsFromAnyThread` |
|---|---|---|---|
| AdMob | Google format (except rewarded on iOS) | yes | no |
| AdMob | Rewarded, rewarded interstitial on iOS | no | no |
| AdMob | Native (`com.riseon.ads.admob.native`) | yes | yes |
| MAX | all | yes | no |
| LevelPlay | Interstitial, rewarded on Android, iOS | yes | yes |
| Fake ads in Editor | all | yes | yes |

AdMob's Rewarded on iOS does not have the following step: from GMA 11.1 the plugin sends the reward event to the Unity thread, so under the hood it only comes after the thread has ended.

Unity's LevelPlay API passes all events through the player loop. LevelPlay's intermediate and rewarded thus go through the pack's own bridge to LevelPlay's native API ( `RiseOnAdsLevelPlay.androidlib` , `ROLevelPlayFullScreenAd.m` ): the events arrive in the correct order on the bridge's own thread (iOS: sequential queue), and the bridge keeps the event closed for up to 1 second waiting for the network's reward event to report the reward after closing.

The chain automatically discards anything that cannot run: if the first step is not `CallsBackOffLoop` , the following steps will be abandoned (with log); If the following step does not meet two requirements, that mediation is skipped and the next mediation sequence is tried in the priority list. For example, interstitial AdMob and then end card native run enough; AdMob on iOS only shows rewarded.

## Covers

The initial step `CallsBackOffLoop` turns on the curtain before the first step, including the one-step sequence ( `Show(format)` ), and is always removed after the last step, even if any step fails or throws an exception. Initially without `CallsBackOffLoop` there is no curtain: the SDK automatically stops the game as usual.

The sequence has only one App Open ad that also has no cover: that ad has no background, the game is exposed around it. While it's active, the banner, MRec, and native tiles leave the screen, then return as the game requests when it closes.

## Result

 `AdChainResult.Skip` is `NotReady` when the initial step is not ready: the string shows nothing. If the next step is not ready, it will be skipped and the chain will continue to run. `Rewarded` is true when any rewarded step pays a reward.

The string taken from `AdsSdk.Chain()` is skipped at the moment of insertion when its format is being suppressed ( `AdsSdk.SetSuppressed` ). There are no more steps then `Skip` is `Suppressed` if there are blocked steps, `NoStep` if the sequence has no steps. If the bonus step is blocked, `Rewarded` is still correct: blocking takes away the ads, not the rewards.

## How to close ad native

Each native step has its own `AdCloseSettings` (countdown, close button, redirect), taken when calling `Then` : `AdChain.Then(format, close)` and `AdCollapsibleChain.Then(close)` use `close` to pass in; `AdChain.Then(format)` and `AdCollapsibleChain.Then()` use the **Close** of format in the Formats section of the page. Non-native formats ignore `close` .

## Collapsible

 `AdCollapsibleChain` takes the first mediation in the priority list that has an available ad and displays the entire string on that mediation. Ad head slides in; `onDisplayed` of the incoming step after sliding is complete. The last ad slides out when the player closes it. Closing with a redirect doesn't slide. The half-screen cover only appears under the last ad, allowing the next ad to take its place without the game being exposed. `Run()` returns the displayed ad number. `AdsSdk.HideCollapsible()` cuts the running thread.
