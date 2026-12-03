using DevelopmentEssentials.Extensions.Unity;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.ContextMenus {

    [CustomPropertyDrawer(typeof(LinkedProperty))]
    public class LinkedPropertyDrawer : PropertyDrawer {

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUIUtility.singleLineHeight;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            string name = property.FindPropertyRelative(nameof(LinkedProperty.DisplayName))?.stringValue;

            if (GUI.Button(position, string.IsNullOrEmpty(name) ? "<unnamed>" : name)) {
                Object obj = property.FindPropertyRelative(nameof(LinkedProperty.GlobalIdString))?.stringValue.ToGlobalObjectId().ToObject();
                if (obj)
                    obj.Select();
            }
        }

    }

}
