using System;
using System.Collections.Generic;
using RiseOn.Core.Editor;
using UnityEditor;
using UnityEngine;

namespace RiseOn.Ads.Editor {
    /// <summary>
    /// An SDK's own settings file, drawn in place under its mediation: the mediation's Editor assembly draws the fields the game decides, each under a short label with the SDK's own words in its tooltip; fields another pack writes, or the SDK's window keeps for itself, stay out.
    /// </summary>
    public static class AdsSdkSettingsGui {
        private static readonly Dictionary<UnityEngine.Object, SerializedObject> serializedObjects = new();

        /// <summary>Draws read-only serialized values. Edits must submit registered actions.</summary>
        public static void Draw(ScriptableObject settings, Action<SerializedObject> draw) {
            if (settings == null) {
                HelpBoxUtility.Draw("SDK settings file not found", MessageType.Warning);
                return;
            }

            if (!serializedObjects.TryGetValue(settings, out var serialized) || serialized.targetObject == null) {
                serialized                  = new SerializedObject(settings);
                serializedObjects[settings] = serialized;
            }

            serialized.Update();
            draw(serialized);
            serialized.Update();
        }

    }
}