using RiseOn.Core.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>
    /// An ad unit id as every Android and iOS pair of the settings pages draws: <see cref="PlatformFieldUtility"/>.<br/>
    /// A field with an <see cref="AdUnitTestAttribute"/> has a Test toggle after each platform's id, and keeps the attribute's test units stored in the value.
    /// </summary>
    internal sealed class AdUnitIdDrawer : OdinValueDrawer<AdUnitId> {
        private static readonly GUIContent test = new("Test", "Serve the network's test ads on this platform from its test unit, not from the id written here");

        protected override void DrawPropertyLayout(GUIContent label) {
            var ids = new Ids(Property);
            var changed = ids.Test == null
                ? PlatformFieldUtility.Draw(label, ref ids.Android, ref ids.IOS)
                : PlatformFieldUtility.Draw(label, ref ids.Android, ref ids.IOS, test, ref ids.AndroidTest, ref ids.IOSTest);
            if (changed) ids.Write(Property);
        }

        /// <summary>The ids of <paramref name="property"/>, an <see cref="AdUnitId"/>, in one row of <paramref name="rect"/>: a format section's bar.</summary>
        internal static void Draw(Rect rect, InspectorProperty property) {
            var ids = new Ids(property);
            var changed = ids.Test == null
                ? PlatformFieldUtility.Draw(rect, ref ids.Android, ref ids.IOS)
                : PlatformFieldUtility.Draw(rect, ref ids.Android, ref ids.IOS, test, ref ids.AndroidTest, ref ids.IOSTest);
            if (changed) ids.Write(property);
        }

        // The value's fields, read once per draw.
        private sealed class Ids {
            public readonly AdUnitTestAttribute Test;
            public string Android;
            public string IOS;
            public bool   AndroidTest;
            public bool   IOSTest;

            public Ids(InspectorProperty property) {
                Android     = (string) property.Children[nameof(AdUnitId.android)].ValueEntry.WeakSmartValue;
                IOS         = (string) property.Children[nameof(AdUnitId.ios)].ValueEntry.WeakSmartValue;
                AndroidTest = (bool) property.Children[nameof(AdUnitId.androidTest)].ValueEntry.WeakSmartValue;
                IOSTest     = (bool) property.Children[nameof(AdUnitId.iosTest)].ValueEntry.WeakSmartValue;
                Test        = property.GetAttribute<AdUnitTestAttribute>();
                StoreTestIds(property);
            }

            public void Write(InspectorProperty property) {
                property.Children[nameof(AdUnitId.android)].ValueEntry.WeakSmartValue     = Android;
                property.Children[nameof(AdUnitId.ios)].ValueEntry.WeakSmartValue         = IOS;
                property.Children[nameof(AdUnitId.androidTest)].ValueEntry.WeakSmartValue = AndroidTest;
                property.Children[nameof(AdUnitId.iosTest)].ValueEntry.WeakSmartValue     = IOSTest;
                StoreTestIds(property);
            }

            // Only for a platform switched on, so that a page merely shown changes no asset; the attribute's units change with the pack, and
            // the value keeps the ones a build serves.
            private void StoreTestIds(InspectorProperty property) {
                if (Test == null) return;

                if (AndroidTest) Store(property, nameof(AdUnitId.androidTestId), Test.Android);
                if (IOSTest) Store(property, nameof(AdUnitId.iosTestId), Test.IOS);

                static void Store(InspectorProperty property, string name, string id) {
                    var entry = property.Children[name].ValueEntry;
                    if ((string) entry.WeakSmartValue != id) entry.WeakSmartValue = id;
                }
            }
        }
    }
}