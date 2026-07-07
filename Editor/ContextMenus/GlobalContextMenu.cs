#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.AttributeDrawers;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.ContextMenus {

    [InitializeOnLoad]
    public static class GlobalContextMenu {

        private static EditorWindow inspector;

        private static bool ConstantRepaint => EditorPrefs.GetBool(nameof(ConstantRepaint), false);

        static GlobalContextMenu() {
            EditorApplication.contextualPropertyMenu += OnContextMenu;
            EditorApplication.update += () => {
                if (!ConstantRepaint)
                    return;

                if (inspector == null) {
                    System.Type inspectorType = System.Type.GetType("UnityEditor.InspectorWindow, UnityEditor.dll");

                    if (inspectorType == null)
                        return;

                    inspector = EditorWindow.GetWindow(inspectorType, false, null, false);

                    if (inspector == null)
                        return;
                }

                inspector.Repaint();
            };
            UnityEditor.Editor.finishedDefaultHeaderGUI += editor => {
                if (editor.target == null)
                    return;

                bool repaint = ConstantRepaint;

                if (repaint)
                    GUIHelper.PushColor(Color.red);

                if (GUILayout.Button("Constant Repaint"))
                    EditorPrefs.SetBool(nameof(ConstantRepaint), !repaint);

                if (repaint)
                    GUIHelper.PopColor();
            };
        }

        private static void OnContextMenu(GenericMenu menu, SerializedProperty prop) {
            if (prop.isArray)
                return;

            switch (prop.boxedValue) {
                case Sprite sprite:   menu.AddItem(new("- Preview Sprite -"), false, () => PreviewTexture2DWindow.Create(sprite.ToTexture2D())); break;
                case Texture texture: menu.AddItem(new("- Preview Texture -"), false, () => PreviewTexture2DWindow.Create(texture)); break;
            }
        }

    }

}
#endif