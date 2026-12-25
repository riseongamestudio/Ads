using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
using RiseOn.Core.Network;
#if ADS_SUPPORT_REMOTECONFIG
using RiseOn.RemoteConfig;
#endif

namespace RiseOn.Ads {
    internal enum AdsBootStage { Initialize }

    internal sealed class AdsBootStep : BootStep {
        public override BootStepSettings CreateDefaults() {
            // Ads pay for the game, so it waits for them. After the third failure the player may go on: a broken setup is not the player's to fix.
            return new() {
                Stages  = { new("Initialize", "Starting advertising services") },
                Options = new BootFailureOptions { OnFailure = BootFailureAction.AskPlayer, Title = "Can't connect", ContinueFromAttempt = 3 }
            };
        }
        public override string Name => "Ads";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Requires(ConsentSdk.Boot);
#if ADS_SUPPORT_REMOTECONFIG
            declaration.After(RemoteConfigSdk.Boot);
#endif
            declaration.Stages<AdsBootStage>();
        }
        // Long enough for a slow connection. A dead one answers well before.
        private const float OnlineTimeoutSeconds = 10;
        internal static async UniTask<bool> IsOnlineAsync(CancellationToken token) => Connectivity.IsNetworkReachable && await Connectivity.HasNetworkAsync(OnlineTimeoutSeconds, token);
        public override async UniTask<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(AdsBootStage.Initialize);
                context?.Indeterminate();
                token.ThrowIfCancellationRequested();
                // The SDKs start without internet too, and then no ad ever shows.
                if (ConsentSdk.State is { CanRequestAds: true } && !await IsOnlineAsync(token)) return BootResult.Failed(new BootFailure("RiseOn.Ads", "Offline", "Initialize", "Ads could not start", "There is no internet connection.", offline: true));
                return await AdsSdk.StartAsync(token);
            } catch (OperationCanceledException) {
                AdsSdk.StopStartup();
                return BootResult.Canceled("Ads startup canceled.");
            } catch (Exception error) {
                AdsSdk.StopStartup();
                return BootResult.Failed(new BootFailure("RiseOn.Ads", error.GetType().Name, "Initialize", "Ads could not start", string.IsNullOrWhiteSpace(error.Message) ? error.GetType().Name : error.Message, exception: error));
            }
        }
    }
}