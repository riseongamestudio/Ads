using System.Linq;
using System.Reflection;
using NUnit.Framework;
using RiseOn.Ads.Editor;
using UnityEngine;

namespace RiseOn.Ads.Tests {
    public sealed class AdsSettingsLabelTests {
        [Test] public void RemoveAdsLabelHasRoomForLongestFormat() {
            var field = typeof(DefaultAdsManager).GetField("removeAds", BindingFlags.NonPublic | BindingFlags.Instance);
            var width = field.GetCustomAttributesData().Single(a => a.AttributeType.Name == "LabelWidthAttribute");
            Assert.That(System.Convert.ToSingle(width.ConstructorArguments[0].Value), Is.EqualTo(180));
        }

        [Test] public void SortingFieldsShareOneInitiallyFoldedSectionAndKeepDefaults() {
            var debugger = typeof(AdsSettings).GetField("debuggerSortingOrder", BindingFlags.NonPublic | BindingFlags.Instance);
            var previews = typeof(AdsSettings).GetField("editorSortingOrder", BindingFlags.NonPublic | BindingFlags.Instance);
            var group = debugger.GetCustomAttributesData().Single(a => a.AttributeType.Name == "SectionGroupAttribute");
            Assert.That(group.ConstructorArguments[0].Value, Is.EqualTo("Sorting Order"));
            Assert.That(group.NamedArguments.Single(a => a.MemberName == "Foldable").TypedValue.Value, Is.EqualTo(true));
            Assert.That(group.NamedArguments.Single(a => a.MemberName == "Closed").TypedValue.Value, Is.EqualTo(true));
            Assert.That(previews.GetCustomAttributesData().Single(a => a.AttributeType.Name == "SectionGroupAttribute").ConstructorArguments[0].Value, Is.EqualTo("Sorting Order"));
            var settings = ScriptableObject.CreateInstance<AdsSettings>();
            try {
                Assert.That(settings.debuggerSortingOrder, Is.EqualTo(25000));
                Assert.That(settings.editorSortingOrder, Is.EqualTo(30000));
                Assert.That(debugger.GetCustomAttributesData().Any(a => a.AttributeType.Name == "PropertyRangeAttribute"), Is.True);
                Assert.That(previews.GetCustomAttributesData().Any(a => a.AttributeType.Name == "ValidateInputAttribute"), Is.True);
            } finally { Object.DestroyImmediate(settings); }
        }

        [TestCase(null, "A long remote setting")]
        [TestCase("", "A long remote setting")]
        [TestCase("Explanation", "A long remote setting\nExplanation")]
        [TestCase("A long remote setting", "A long remote setting")]
        [TestCase("A long remote setting\nExplanation", "A long remote setting\nExplanation")]
        public void EllipsisTooltipKeepsFullNameAndExplanationWithoutMutatingSharedContent(string tooltip, string expected) {
            var source = new GUIContent("A long remote setting", tooltip);
            var original = source.tooltip;
            var result = AdSettingLabel.WithTooltip(source);
            Assert.That(result, Is.Not.SameAs(source));
            Assert.That(result.text, Is.EqualTo(source.text));
            Assert.That(result.tooltip, Is.EqualTo(expected));
            Assert.That(source.tooltip, Is.EqualTo(original));
            Assert.That(AdSettingLabel.WithTooltip(result).tooltip, Is.EqualTo(expected));
        }

        [Test] public void UnlabelledRowsRemainUnlabelled() {
            Assert.That(AdSettingLabel.WithTooltip(null), Is.Null);
            var label = new GUIContent("", "Explanation");
            Assert.That(AdSettingLabel.WithTooltip(label).tooltip, Is.EqualTo("Explanation"));
        }
    }
}