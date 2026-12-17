using System;
using System.Collections.Generic;
using System.Linq;
using AppLovinMax.Scripts.IntegrationManager.Editor;
using RiseOn.Ads.Editor;
using RiseOn.Core.Editor;
using UnityEditor;

namespace RiseOn.Ads.Max.Editor {
    /// <summary>
    /// The networks MAX mediates, as AppLovin's Integration Manager lists and installs them, through its public API: the list from AppLovin's server, each adapter added or removed as the Integration Manager does it, in the manifest when the plugin is a package, else in Assets.
    /// </summary>
    internal sealed class MaxNetworks : AdNetworkCatalog {
        protected override string Key => "RiseOn.Ads.Max.Networks";

        protected override string Tooltip => "The networks MAX mediates, as AppLovin's Integration Manager lists them: its adapters, installed and updated as there.";

        protected override string LoadingText => "Reading AppLovin's networks";

        // The Integration Manager's record behind each row, which its add and remove take.
        private readonly Dictionary<PackageRow, Network> sources = new();

        protected override void Load(Action<List<PackageRow>, string> done) {
            sources.Clear();
            AppLovinEditorCoroutine.StartCoroutine(AppLovinIntegrationManager.Instance.LoadPluginData(data => {
                if (data?.MediatedNetworks == null) {
                    done(new List<PackageRow>(), "Could not read AppLovin's network list: check the connection.");
                    return;
                }

                done(data.MediatedNetworks.Select(network => Row(this, network)).ToList(), null);
            }));

            static PackageRow Row(MaxNetworks context, Network network) {
                var installed = string.IsNullOrEmpty(network.CurrentVersions?.Unity) ? null : Text(network.CurrentVersions);
                var tooltip   = network.RequiresUpdate ? "AppLovin says this adapter does not work with the MAX plugin in the project: update it." : null;
                var row       = new PackageRow(
                    network.DisplayName, installed, Text(network.LatestVersions)
                  , () => context.Add(new[] { network }, $"{(installed == null ? "Installing" : "Updating")} {network.DisplayName}")
                  , () => context.Remove(new[] { network }, $"Uninstalling {network.DisplayName}")
                  , tooltip
                  , network.CurrentToLatestVersionComparisonResult is MaxSdkUtils.VersionComparisonResult.Lesser);
                context.sources[row] = network;
                return row;

                // An adapter has a version per platform; the Integration Manager shows them run together, as "android_25.5.0.0_ios_13.13.0.0".
                static string Text(Versions versions) {
                    if (versions == null) return null;

                    var platforms = new List<string>();
                    if (!string.IsNullOrEmpty(versions.Android)) platforms.Add($"Android {versions.Android}");
                    if (!string.IsNullOrEmpty(versions.Ios)) platforms.Add($"iOS {versions.Ios}");
                    return platforms.Count == 0 ? versions.Unity : string.Join(", ", platforms);
                }
            }
        }

        // One after another, as the Integration Manager's Upgrade All adds them.
        protected override void Install(IReadOnlyList<PackageRow> chosen, string what) {
            Add(chosen.Select(row => sources[row]).ToArray(), what);
        }

        protected override void Uninstall(IReadOnlyList<PackageRow> chosen, string what) {
            Remove(chosen.Select(row => sources[row]).ToArray(), what);
        }

        private void Add(Network[] networks, string what) {
            // AppLovin owns the network operation and its package metadata. Keep it an
            // explicit non-headless vendor step so the CLI never mutates vendor assets.
            AdsActionUi.External("ads.max.network-manager");
        }

        private void Remove(Network[] networks, string what) {
            AdsActionUi.External("ads.max.network-manager");
        }
    }
}