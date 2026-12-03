#if DEVELOPMENT_TOOLS_EDITOR_ODIN_INSPECTOR
using System;
using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.AttributeDrawers;
using DevelopmentTools.Editor.Debugging.DebugFields;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor.ContextMenus {

    [InitializeOnLoad]
    public static class GlobalContextMenu {

        private static EditorWindow inspector;

        private const string folderLocked64   = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAABoSURBVDhP3ZLLDYAwDEMNc2WNdsiwhvcqFxSBoZFaLoh3dNMn5QO8ZNEAAEgWAC5xNbNNsrvg9LnKk/ckF0i2Q6J5Idk0XzUY5UMC6dF7s1BiC08DSohtzLYQNzIrCH4m0NvPGKnN2QFS3CnIVWfyGwAAAABJRU5ErkJggg==";
        private const string folderUnlocked64 = "iVBORw0KGgoAAAANSUhEUgAAABAAAAAQCAYAAAAf8/9hAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAABySURBVDhP3ZFBDoAgDARX47P6DXgkfGP/hRc0pQUjcnNOZCmT0AUW2WwAACQDgGTiKCLZZF6gHkdzlUaSBpKlSmweSBabv2Yk2G0wy7LguA4zm9fcLZAsItK00vtzxYsfhh16dnkHPxDoFno1jvAtfOUEETQ2b7qwkSUAAAAASUVORK5CYII=";

        private static bool ConstantRepaint => EditorPrefs.GetBool(nameof(ConstantRepaint), false);
        public static  bool FolderLock      => EditorPrefs.GetBool(nameof(FolderLock), false);

        private static readonly byte[]    locked       = Convert.FromBase64String(folderLocked64);
        private static readonly byte[]    unlocked     = Convert.FromBase64String(folderUnlocked64);
        private static readonly Texture2D lockedIcon   = LoadImage(locked);
        private static readonly Texture2D unlockedIcon = LoadImage(unlocked);

        static GlobalContextMenu() {
            EditorApplication.contextualPropertyMenu += OnContextMenu;
            EditorApplication.update += () => {
                if (!ConstantRepaint)
                    return;

                if (inspector == null) {
                    Type inspectorType = Type.GetType("UnityEditor.InspectorWindow, UnityEditor.dll");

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

                bool repaint    = ConstantRepaint;
                bool folderLock = FolderLock;

                GUILayout.BeginHorizontal();

                if (repaint)
                    GUIHelper.PushColor(Color.red);

                if (GUILayout.Button("Constant Repaint"))
                    EditorPrefs.SetBool(nameof(ConstantRepaint), !repaint);

                if (repaint)
                    GUIHelper.PopColor();

                if (GUILayout.Button(new GUIContent(folderLock ? lockedIcon : unlockedIcon, "Lock folders out"), GUI.skin.label, GUILayout.Width(22), GUILayout.ExpandHeight(true))) {
                    EditorPrefs.SetBool(nameof(FolderLock), !FolderLock);
                    ActiveEditorTracker.sharedTracker.isLocked = !folderLock;
                }

                GUILayout.EndHorizontal();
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

        private static Texture2D LoadImage(byte[] data) {
            Texture2D icon = new(16, 16);
            icon.LoadImage(data);
            return icon;
        }

    }

}
#endif