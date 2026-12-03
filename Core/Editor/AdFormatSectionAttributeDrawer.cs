using System.Collections.Generic;
using System.Linq;
using RiseOn.Utils.Editor;
using Sirenix.OdinInspector.Editor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>Draws <see cref="AdFormatSectionAttribute"/>: a <see cref="Section"/> with the format's ids on its bar.</summary>
    internal sealed class AdFormatSectionAttributeDrawer : OdinGroupDrawer<AdFormatSectionAttribute> {
        protected override void Initialize() {
            Section.Restore(Property, !Attribute.Closed);
        }

        protected override void DrawPropertyLayout(GUIContent label) {
            var members = Property.Children.ToList();
            var ids = members.FirstOrDefault(member => member.Name == Attribute.UnitMember);
            if (ids == null && members.Count == 1) {
                members = members[0].Children.ToList();
                ids = members.FirstOrDefault(member => member.Name == Attribute.UnitMember);
            }

            var unit = ids;
            var rest = members.Where(member => member != unit).ToList();
            using var section = rest.Count > 0
                ? Section.Foldout(Property, Attribute.GroupName, barValue: ids != null)
                : new Section(Attribute.GroupName, barValue: ids != null, barOnly: true);
            if (ids != null) AdUnitIdDrawer.Draw(section.BarValue, ids);
            if (!section.Open) return;

            foreach (var child in rest) child.Draw();
        }

    }
}