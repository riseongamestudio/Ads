using System;
using Cysharp.Threading.Tasks;
using GoogleMobileAds.Api;
using RiseOn.Core;
using Sirenix.OdinInspector;
using UnityEngine;

namespace RiseOn.Ads.AdMob {
    internal sealed partial class AdMobMediation {
        [SerializeField, AdUnitTest("ca-app-pub-3940256099942544/9214589741", "ca-app-pub-3940256099942544/2435281174"), AdFormatSection("Banner", nameof(banner))]
        private AdUnitId banner;

        [SerializeField, AdUnitTest("ca-app-pub-3940256099942544/6300978111", "ca-app-pub-3940256099942544/2934735716"), AdFormatSection("MRec", nameof(mRec))]
        private AdUnitId mRec;

        private BannerSlot bannerSlot;
        private BannerSlot mRecSlot;

        public void ShowBanner() {
            bannerShown = true;
            bannerSlot?.Show();
        }

        public void HideBanner() {
            bannerShown = false;
            bannerSlot?.Hide();
        }
        public void ShowMRec()   => mRecSlot?.Show();
        public void HideMRec()   => mRecSlot?.Hide();

        public void RefreshBanner() {
            bannerSlot?.Dispose();
            bannerSlot = null;
            context.ReportBannerHeight(null);
            if (!IsInitialized || banner.IsEmpty) return;

            StartBanner();
            if (bannerShown) bannerSlot?.Show();
        }

        private bool bannerShown;

        private void StartBanner() {
            if (banner.IsEmpty) {
                LogNoUnitId(AdFormat.Banner);
                context.ReportBannerHeight(null);
                return;
            }

            var settings = context.Formats.Banner;
            var scale = BannerViewport.PixelsPerUnit;
            var size = settings.Adaptive ? AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(BannerViewport.SafeWidth(scale)) : AdSize.Banner;
            bannerSlot = new BannerSlot(this, AdFormat.Banner, banner.Value, size, ToGma(settings.Position));
            bannerSlot.Load();
        }

        private void StartMRec() {
            mRecSlot = StartBannerSlot(AdFormat.MRec, mRec, AdSize.MediumRectangle, ToGma(context.Formats.MRec.Position));
        }

        private static AdPosition ToGma(AdScreenPosition position) {
            switch (position) {
                case AdScreenPosition.TopLeft:     return AdPosition.TopLeft;
                case AdScreenPosition.Top:         return AdPosition.Top;
                case AdScreenPosition.TopRight:    return AdPosition.TopRight;
                case AdScreenPosition.Center:      return AdPosition.Center;
                case AdScreenPosition.BottomLeft:  return AdPosition.BottomLeft;
                case AdScreenPosition.Bottom:      return AdPosition.Bottom;
                case AdScreenPosition.BottomRight: return AdPosition.BottomRight;
                default:                           throw new ArgumentOutOfRangeException(nameof(position), position, null);
            }
        }

        private BannerSlot StartBannerSlot(AdFormat format, AdUnitId unitId, AdSize size, AdPosition position) {
            if (unitId.IsEmpty) {
                LogNoUnitId(format);
                return null;
            }

            var slot = new BannerSlot(this, format, unitId.Value, size, position);
            slot.Load();
            return slot;
        }

        private void DisposeBanners() {
            bannerSlot?.Dispose();
            mRecSlot?.Dispose();
            bannerSlot = null;
            mRecSlot   = null;
        }

        /// <summary>A banner view that refreshes itself, hidden until shown. Lives on Unity's thread; the SDK's events are posted there.</summary>
        private sealed class BannerSlot {
            private readonly AdMobMediation owner;
            private readonly AdFormat        format;
            private readonly string          unitId;
            private readonly AdSize          size;
            private readonly AdPosition      position;

            private BannerView view;
            private bool       shown;
            private bool       disposed;
            private int        attempt;

            public BannerSlot(AdMobMediation owner, AdFormat format, string unitId, AdSize size, AdPosition position) {
                this.owner    = owner;
                this.format   = format;
                this.unitId   = unitId;
                this.size     = size;
                this.position = position;
            }

            public void Show() {
                shown = true;
                view?.Show();
            }

            public void Hide() {
                shown = false;
                view?.Hide();
            }

            public void Load() {
                if (disposed) return;

                Destroy();
                view = new BannerView(unitId, size, position);
                if (format is AdFormat.Banner) {
                    try {
                        // The native slot exists before LoadAd. C# adaptive AdSize.Height is zero in GMA 11.5.0.
                        var heightPx = view.GetHeightInPixels();
                        if (heightPx <= 0) throw new InvalidOperationException("AdMob: the native banner slot has no size");

                        var scale = BannerViewport.PixelsPerUnit;
                        var density = BannerViewport.NativePixelsPerUnit();
                        if (density <= 0) throw new InvalidOperationException("AdMob: the native display has no scale");

                        var height = heightPx / density;
                        // GMA's position presets already anchor inside the native safe area on Android and iOS.
                        owner.context.ReportBannerHeight(height * scale);
                    } catch {
                        owner.context.ReportBannerHeight(null);
                        Destroy();
                        throw;
                    }
                }

                var loading = view;
                loading.OnBannerAdLoaded     += () => {
                    var ad = ReadLoaded(format, loading.GetResponseInfo());
                    UniTask.Post(() => HandleLoaded(loading, ad));
                };
                loading.OnBannerAdLoadFailed += error => UniTask.Post(() => HandleLoadFailed(loading, error));
                loading.OnAdPaid             += value => owner.ReportPaid(format, unitId, value, loading.GetResponseInfo());

                loading.LoadAd(owner.NewRequest());

                // A loaded view shows itself; this one waits for Show.
                if (!shown) loading.Hide();
            }

            public void Dispose() {
                disposed = true;
                Destroy();
            }

            private void Destroy() {
                view?.Destroy();
                view = null;
            }

            private void HandleLoaded(BannerView loaded, LoadedAd ad) {
                if (loaded != view) return;

                attempt = 0;
                if (!shown) loaded.Hide();
                owner.context?.ReportLoaded(ad);
            }

            private void HandleLoadFailed(BannerView failed, LoadAdError error) {
                if (failed != view) return;

                owner.context?.ReportLoadFailed(format, new ResultError("Load", error.GetMessage(), MediationId, error.GetCode().ToString()));
                owner.RetryLater(ref attempt, Load);
            }
        }
    }
}