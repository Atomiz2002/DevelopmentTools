using UnityEditor;
using UnityEngine;

namespace DevelopmentTools.Editor {

    [InitializeOnLoad]
    public static class FolderLockInspector {

        private static Object _lastSelection;

        static FolderLockInspector() {
            Selection.selectionChanged += OnSelectionChanged;
        }

        private static void OnSelectionChanged() {
            Object current = Selection.activeObject;
            if (current == null) return;

            string path = AssetDatabase.GetAssetPath(current);

            if (AssetDatabase.IsValidFolder(path)) {
                Selection.activeObject = _lastSelection;
                EditorApplication.delayCall += () => {
                    ActiveEditorTracker.sharedTracker.isLocked = true;
                    Selection.activeObject                     = current;
                };
            }
            else {
                _lastSelection = current;
            }
        }

    }

}