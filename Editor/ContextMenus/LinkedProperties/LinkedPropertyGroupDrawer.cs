using UnityEditor;
using UnityEngine;
#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace DevelopmentTools.Editor.ContextMenus {

#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
    public class LinkedPropertyGroupDrawer : OdinValueDrawer<LinkedPropertyGroup> {

        protected override void Initialize() {
            if (ValueEntry.SmartValue?.LinkedProperties == null)
                return;

            foreach (LinkedProperty property in ValueEntry.SmartValue.LinkedProperties)
                property?.UpdateObjectName();
        }

        protected override void DrawPropertyLayout(GUIContent label) {
            CallNextDrawer(label);
            Rect rect = GUILayoutUtility.GetLastRect();
            rect.y      += EditorGUIUtility.standardVerticalSpacing / 2;
            rect.height =  EditorGUIUtility.singleLineHeight;
            rect.width  /= 3;
            rect.x      += rect.width;

            LinkedPropertyGroup group = ValueEntry.SmartValue;

            if (group?.LinkedProperties is not { Count: > 1 } || group.LinkedProperties[0] == null)
                return;

            if (GUI.Button(rect, "▼ Push 1st to all ▼")) {
                object value = group.LinkedProperties[0].GetPropertyValue();

                for (int i = 1; i < group.LinkedProperties.Count; i++)
                    group.LinkedProperties[i]?.SetPropertyValue(value);
            }
        }
#else
    [CustomPropertyDrawer(typeof(LinkedPropertyGroup))]
    public class LinkedPropertyGroupDrawer : PropertyDrawer {

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            EditorGUI.BeginProperty(position, label, property);

            float h = EditorGUIUtility.singleLineHeight;
            float y = position.y;

            EditorGUI.PropertyField(new(position.x, y, position.width, h), property.FindPropertyRelative("Name"));
            y += h + 2;
            EditorGUI.PropertyField(new(position.x, y, position.width, h), property.FindPropertyRelative("LinkedProperties"), true);

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => EditorGUI.GetPropertyHeight(property.FindPropertyRelative("LinkedProperties"), true) + EditorGUIUtility.singleLineHeight + 4;

#endif

    }

}