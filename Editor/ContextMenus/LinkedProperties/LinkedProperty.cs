using System;
using System.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor.ContextMenus {

    [Serializable]
    public class LinkedProperty {

        private const string delimiter = "~~~";

        // GlobalObjectId isn't serializable by Unity: the string is the source of truth (survives domain reloads)
        public string GlobalIdString;
        public string PropertyPath;
        public string Type;
        public string DisplayType;
        public string LinkedId;
        public string PropertyName;
        public string DisplayName;

        [NonSerialized] private string         cachedIdString;
        [NonSerialized] private GlobalObjectId cachedId;

        public GlobalObjectId GlobalId {
            get {
                if (cachedIdString != GlobalIdString) {
                    cachedIdString = GlobalIdString;
                    GlobalObjectId.TryParse(GlobalIdString ?? string.Empty, out cachedId);
                }

                return cachedId;
            }
        }

        public LinkedProperty(SerializedProperty property) {
            GlobalIdString = property.serializedObject.targetObject.GlobalId().ToString();
            PropertyPath   = property.propertyPath;
            Type           = property.type;
            DisplayType    = Type.Replace("<", string.Empty).Replace(">", string.Empty).Replace("PPtr", string.Empty);
            LinkedId       = string.Join(delimiter, GlobalIdString, PropertyPath, Type);
            PropertyName   = property.displayName;
            UpdateObjectName();
        }

        public bool SameAs(LinkedProperty other) => other != null && GlobalIdString == other.GlobalIdString && PropertyPath == other.PropertyPath;

        public void UpdateObjectName() {
            Object obj = GlobalId.ToObject();
            DisplayName = $"{(obj ? obj.name : "<unloaded>")}.{PropertyName}.{PropertyPath}";
        }

        public bool SetPropertyValue(object value, bool? isArray = null, Object obj = null) {
            if (!obj)
                obj = GlobalId.ToObject();

            if (!obj)
                return false;

            try {
                using SerializedObject so = new(obj);
                SerializedProperty      sp = so.FindProperty(PropertyPath);

                if (sp == null)
                    return false;

                if (isArray.GetValueOrDefault(sp.isArray && sp.propertyType != SerializedPropertyType.String)) {
                    if (value is not IList list)
                        return false;

                    sp.arraySize = list.Count;

                    for (int i = 0; i < list.Count; i++)
                        sp.GetArrayElementAtIndex(i).boxedValue = list[i];
                }
                else {
                    sp.boxedValue = value;
                }

                so.ApplyModifiedProperties();
                return true;
            }
            catch (Exception e) {
                Debug.LogError($"🔗 Failed to set {DisplayName}: {e.Message}");
                return false;
            }
        }

        public object GetPropertyValue() {
            Object obj = GlobalId.ToObject();
            if (!obj)
                return null;

            using SerializedObject so = new(obj);
            SerializedProperty      sp = so.FindProperty(PropertyPath);

            return sp == null ? null : GetPropertyValue(sp, out _);
        }

        public object GetPropertyValue(SerializedProperty prop, out bool isArray) {
            isArray = prop.isArray && prop.propertyType != SerializedPropertyType.String;

            try {
                if (!isArray)
                    return prop.boxedValue;

                object[] values = new object[prop.arraySize];

                for (int i = 0; i < prop.arraySize; i++)
                    values[i] = prop.GetArrayElementAtIndex(i).boxedValue;

                return values;
            }
            catch (Exception) {
                return null; // boxedValue isn't supported for every property type
            }
        }

    }

}
