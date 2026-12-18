using System;
using System.Threading;
using System.Threading.Tasks;
using RiseOn.Bootstrap;
using RiseOn.Consent;
#if ADS_SUPPORT_REMOTECONFIG
using RiseOn.Firebase.RemoteConfig;
#endif

namespace RiseOn.Ads {
    internal enum AdsBootStage { Initialize }

    internal sealed class AdsBootStep : BootStep {
        public override BootStepSettings CreateDefaults() { return new() { Background = true, Stages = { new("Initialize", "Starting advertising services") }, FailureTitle = "Ads unavailable", FailureMessage = "Advertising services could not start." }; }
        public override string Name => "Ads";
        public override bool CanRetry => true;
        public override void Declare(BootDeclaration declaration) {
            declaration.Requires(ConsentSdk.Boot);
#if ADS_SUPPORT_REMOTECONFIG
            declaration.Requires(FirebaseRemoteConfigSdk.Boot);
#endif
            declaration.Stages<AdsBootStage>();
        }
        public override async Task<BootResult> ExecuteAsync(BootContext context, CancellationToken token) {
            try {
                context?.Begin(AdsBootStage.Initialize);
                context?.Indeterminate();
                token.ThrowIfCancellationRequested();
                return await AdsSdk.StartAsync(token);
            } catch (OperationCanceledException) {
                AdsSdk.StopStartup();
                return BootResult.Canceled("Ads startup canceled.");
            } catch (Exception error) {
                AdsSdk.StopStartup();
                return BootResult.Failed(new BootFailure("RiseOn.Ads", error.GetType().Name, "Initialize", CreateDefaults().FailureTitle, CreateDefaults().FailureMessage, new[] { BootAction.Retry }, exception: error));
            }
        }
        public override Task<BootResult> RecoverAsync(BootAction action, BootContext context, CancellationToken token) {
            if (action is not BootAction.Retry) throw new InvalidOperationException("Ads startup only supports Retry.");
            return ExecuteAsync(context, token);
        }
    }
}