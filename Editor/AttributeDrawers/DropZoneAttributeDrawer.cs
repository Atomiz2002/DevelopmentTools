#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using System.Reflection;
using DevelopmentTools.Attributes;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor.AttributeDrawers {

    public class DropZoneAttributeDrawer<T> : OdinAttributeDrawer<DropZoneAttribute, T> where T : Object {

        private const float DropZoneHeight = 50f;
        private const float Spacing        = 5f;

        private static Texture2D inspectorBg; // shared: one texture per drawer instance leaked every inspector rebuild
        private        GUIStyle  dropAreaStyle;

        protected override void Initialize() {
            if (!inspectorBg) {
                inspectorBg = new(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                inspectorBg.SetPixel(0, 0, new(0.2f, 0.2f, 0.2f));
                inspectorBg.Apply();
            }

            dropAreaStyle = new(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter,
                fontSize  = 14,
                fontStyle = FontStyle.Bold,
                normal    = { textColor = Color.white, background = inspectorBg },
                border    = new()
            };
        }

        protected override void DrawPropertyLayout(GUIContent label) {
            CallNextDrawer(label);

            Rect dropZoneRect = EditorGUILayout.GetControlRect(GUILayout.Height(DropZoneHeight + Spacing));

            dropZoneRect.y      += Spacing;
            dropZoneRect.height =  DropZoneHeight;

            GUILayout.Space(Spacing);

            EditorHelper.DrawDropZone<T>(dropZoneRect, draggedObjects => {
                // the method lives on the object declaring the field (can be a nested non-UnityObject)
                object owner        = Property.ParentValues.Count > 0 ? Property.ParentValues[0] : null;
                Object targetObject = Property.Tree.WeakTargets.Count > 0 ? Property.Tree.WeakTargets[0] as Object : null;

                if (owner == null) {
                    Debug.LogError("DropZone: owner object not found");
                    return;
                }

                DropZoneAttribute dropZoneAttr = Attribute;

                MethodInfo addMethod = owner.GetType().GetMethod(
                    dropZoneAttr.AddMethodName ?? string.Empty,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(T) }, null) ?? owner.GetType().GetMethod(
                    dropZoneAttr.AddMethodName ?? string.Empty,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (addMethod == null || addMethod.GetParameters().Length != 1) {
                    Debug.LogError($"DropZone: invalid add method name: {dropZoneAttr.AddMethodName} (needs one parameter) on {owner.GetType().Name}");
                    return;
                }

                if (targetObject)
                    Undo.RecordObject(targetObject, "DropZone: Add Item");

                foreach (T draggedObject in draggedObjects)
                    try {
                        addMethod.Invoke(owner, new object[] { draggedObject });
                    }
                    catch (TargetInvocationException e) {
                        Debug.LogException(e.InnerException ?? e);
                    }

                if (targetObject)
                    EditorUtility.SetDirty(targetObject);

                Property.Tree.UpdateTree();
            });

            GUI.Box(dropZoneRect, "Drop items here", dropAreaStyle);
            EditorHelper.DrawDashedBorder(dropZoneRect, 10f, 5f, 5f, Color.grey);
        }

    }

}
#endif