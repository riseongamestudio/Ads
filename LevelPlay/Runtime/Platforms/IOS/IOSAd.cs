using System;
using UnityEngine;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AOT;

namespace RiseOn.Ads.LevelPlay {
    internal sealed class IOSAd : LevelPlayFullScreenAd {
        private delegate void Callback(IntPtr owner, int ev, int code, string first, string second, double revenue);

        private static readonly Dictionary<IntPtr, ILevelPlayFullScreenEvents> owners = new();
        private static int lastOwner;

        private readonly IntPtr ad;
        private readonly IntPtr owner;

        public IOSAd(string adUnitId, bool rewarding, ILevelPlayFullScreenEvents events) {
            owner = (IntPtr) System.Threading.Interlocked.Increment(ref lastOwner);
            lock (owners) owners[owner] = events;
            ad = ROLevelPlayFullScreenAdCreate(adUnitId, rewarding, owner, Receive);
        }

        public override void Load() => ROLevelPlayFullScreenAdLoad(ad);
        public override bool IsReady() => ROLevelPlayFullScreenAdIsReady(ad);
        public override void Show(string placement) => ROLevelPlayFullScreenAdShow(ad, placement);

        public override void Destroy() {
            lock (owners) owners.Remove(owner);
            ROLevelPlayFullScreenAdDestroy(ad);
        }

        // In step with ROLevelPlayEvent of ROLevelPlayFullScreenAd.m.
        [MonoPInvokeCallback(typeof(Callback))]
        private static void Receive(IntPtr owner, int ev, int code, string first, string second, double revenue) {
            ILevelPlayFullScreenEvents events;
            lock (owners) {
                if (!owners.TryGetValue(owner, out events)) return;
            }

            switch (ev) {
                case 0: events.OnLoaded(first, second); break;
                case 1: events.OnLoadFailed(code, first); break;
                case 2: events.OnDisplayed(); break;
                case 3: events.OnDisplayFailed(code, first); break;
                case 4: events.OnRewarded(); break;
                case 5: events.OnClosed(); break;
                case 6: events.OnPaid(first, second, revenue); break;
                default: Debug.LogError($"{nameof(LevelPlayFullScreenAd)}: unknown event {ev}"); break;
            }
        }

        [DllImport("__Internal")]
        private static extern IntPtr ROLevelPlayFullScreenAdCreate(string adUnitId, bool rewarding, IntPtr owner, Callback callback);

        [DllImport("__Internal")]
        private static extern void ROLevelPlayFullScreenAdLoad(IntPtr ad);

        [DllImport("__Internal")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool ROLevelPlayFullScreenAdIsReady(IntPtr ad);

        [DllImport("__Internal")]
        private static extern void ROLevelPlayFullScreenAdShow(IntPtr ad, string placement);

        [DllImport("__Internal")]
        private static extern void ROLevelPlayFullScreenAdDestroy(IntPtr ad);
    }
}