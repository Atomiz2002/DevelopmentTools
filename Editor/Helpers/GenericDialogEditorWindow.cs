using System;
using System.Collections.Generic;
using System.Linq;
using DevelopmentEssentials.Extensions.CS;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor.Helpers {

    public sealed class GenericDialogEditorWindow : EditorWindow {

        private List<FieldEntry>                   fields = new();
        private string                             info;
        private Action<Dictionary<string, object>> onConfirm;
        private string                             okText, cancelText;
        private bool                               focusedFirstControl;

        public static void Show(string title, FieldEntry field, Action<object> onConfirm, string info = "", string ok = "Ok", string cancel = "Cancel")
            => Show(title, new() { field }, dict => onConfirm.InvokeSafe(dict.TryGetValue(field?.label ?? string.Empty, out object v) ? v : null), info, ok, cancel);

        public static void Show(string title, List<FieldEntry> fields, Action<Dictionary<string, object>> onConfirm, string info = "", string ok = "Ok", string cancel = "Cancel") {
            GenericDialogEditorWindow window = CreateInstance<GenericDialogEditorWindow>();
            window.titleContent = new(title);
            window.fields       = fields?.Where(f => f != null).ToList() ?? new();
            window.onConfirm    = onConfirm;
            window.info         = info;
            window.okText       = ok;
            window.cancelText   = cancel;
            window.ShowUtility();
        }

        private void OnGUI() {
            if (!info.IsNullOrEmpty())
                EditorGUILayout.HelpBox(info, MessageType.Info);

            FieldEntry[] visibleFields = fields.Where(f => f.visible).ToArray();

            for (int i = 0; i < visibleFields.Length; i++) {
                FieldEntry f = visibleFields[i];

                if (!f.info.IsNullOrEmpty())
                    EditorGUILayout.HelpBox(f.info, MessageType.Info);
                if (f.errored)
                    EditorGUILayout.HelpBox(f.error?.InvokeSafe(f.value) ?? "Invalid", MessageType.Error);

                f.value = DrawDynamicField(f, i);
            }

            if (GUILayout.Button(okText)) {
                bool allValid = true;

                foreach (FieldEntry f in visibleFields) {
                    if (f.validation != null && !f.validation.InvokeSafe(f.value)) {
                        f.errored = true;
                        allValid  = false;
                    }
                    else {
                        f.errored = false;
                    }
                }

                if (allValid) {
                    // duplicate labels: last one wins (ToDictionary would throw)
                    Dictionary<string, object> result = new();
                    foreach (FieldEntry f in fields)
                        result[f.label ?? string.Empty] = f.value;

                    onConfirm.InvokeSafe(result);
                    Close();
                }
            }

            if (!cancelText.IsNullOrEmpty() && GUILayout.Button(cancelText))
                Close();
        }

        private object DrawDynamicField(FieldEntry entry, int index) {
            string controlName = nameof(GenericDialogEditorWindow) + index;
            object obj         = entry.value;
            Type   type        = obj?.GetType() ?? entry.type;

            if (!focusedFirstControl)
                GUI.SetNextControlName(controlName);

            GUIContent content = new(entry.label);

            if (obj == null) {
                if (type != null && typeof(Object).IsAssignableFrom(type))
                    return EditorGUILayout.ObjectField(content, null, type, true);

                if (type == typeof(string))
                    return EditorGUILayout.TextField(content, string.Empty);

                EditorGUILayout.LabelField(content, new GUIContent("null (unknown type)"));
                return null;
            }

            object field = obj switch {
                int i             => EditorGUILayout.IntField(content, i),
                string s          => EditorGUILayout.TextField(content, s),
                float f           => EditorGUILayout.FloatField(content, f),
                double d          => EditorGUILayout.DoubleField(content, d),
                bool b            => EditorGUILayout.Toggle(content, b),
                Color c           => EditorGUILayout.ColorField(content, c),
                Vector2 v2        => EditorGUILayout.Vector2Field(content, v2),
                Vector3 v3        => EditorGUILayout.Vector3Field(content, v3),
                Vector4 v4        => EditorGUILayout.Vector4Field(content, v4),
                Rect r            => EditorGUILayout.RectField(content, r),
                Bounds b          => EditorGUILayout.BoundsField(content, b),
                AnimationCurve ac => EditorGUILayout.CurveField(content, ac),
                Enum e            => EditorGUILayout.EnumPopup(content, e),
                LayerMask lm      => (LayerMask) UnityEditorInternal.InternalEditorUtility.ConcatenatedLayersMaskToLayerMask(
                    EditorGUILayout.MaskField(content, UnityEditorInternal.InternalEditorUtility.LayerMaskToConcatenatedLayersMask(lm), UnityEditorInternal.InternalEditorUtility.layers)),
                Object o          => EditorGUILayout.ObjectField(content, o, entry.type ?? obj.GetType(), true),
                Vector2Int v2i    => EditorGUILayout.Vector2IntField(content, v2i),
                Vector3Int v3i    => EditorGUILayout.Vector3IntField(content, v3i),
                _                 => DrawUnsupported(content, obj)
            };

            if (!focusedFirstControl) {
                GUI.FocusControl(controlName);
                focusedFirstControl = true;
            }

            return field;
        }

        private static object DrawUnsupported(GUIContent content, object obj) {
            EditorGUILayout.LabelField(content, new GUIContent($"{obj} ({obj.GetType().Name} not supported)"));
            return obj;
        }

    }

}