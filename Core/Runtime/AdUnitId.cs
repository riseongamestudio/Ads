using System;
using UnityEngine;

namespace RiseOn.Ads {
    /// <summary>
    /// One ad unit id per platform.<br/>
    /// The Editor uses the Android one, or the iOS one when Android's is empty; it loads none of the formats it fakes.<br/>
    /// A platform whose Test is on uses the network's test unit instead of the id written for it: the one the field's <see cref="AdUnitTestAttribute"/> names, which the settings page stores here.
    /// </summary>
    [Serializable]
    public struct AdUnitId {
        [SerializeField] internal string android;
        [SerializeField] internal string ios;
        [SerializeField] internal bool   androidTest;
        [SerializeField] internal bool   iosTest;
        [SerializeField] internal string androidTestId;
        [SerializeField] internal string iosTestId;

        public AdUnitId(string android, string ios) {
            this.android  = android;
            this.ios      = ios;
            androidTest   = false;
            iosTest       = false;
            androidTestId = null;
            iosTestId     = null;
        }

        public string Value => Application.platform switch {
            RuntimePlatform.IPhonePlayer => IOS
          , RuntimePlatform.Android      => Android
          , _                            => string.IsNullOrEmpty(Android) ? IOS : Android
        };

        internal string Android => androidTest ? androidTestId : android;
        internal string IOS => iosTest ? iosTestId : ios;

#if UNITY_EDITOR
        /// <summary>The selected platform's effective ID, including its test unit.</summary>
        public string ForBuildTarget(UnityEditor.BuildTarget target) {
            return target is UnityEditor.BuildTarget.iOS ? IOS : Android;
        }
#endif

        public bool IsEmpty => string.IsNullOrEmpty(Value);
    }
}