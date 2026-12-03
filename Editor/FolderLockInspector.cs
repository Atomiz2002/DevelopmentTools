using DevelopmentEssentials.Extensions.Unity;
using DevelopmentTools.Editor.ContextMenus;
using UnityEditor;
using Object = UnityEngine.Object;

namespace DevelopmentTools.Editor {

    [InitializeOnLoad]
    public static class FolderLockInspector {

        static FolderLockInspector() => Selection.selectionChanged += OnSelectionChanged;

        private static void OnSelectionChanged() {
            if (!GlobalContextMenu.FolderLock)
                return;

            Object current = Selection.activeObject;
            if (current == null) return;

            string path        = AssetDatabase.GetAssetPath(current);
            bool   blacklisted = AssetDatabase.IsValidFolder(path) || current.Is<SceneAsset>();

            if (ActiveEditorTracker.sharedTracker.isLocked != blacklisted)
                ActiveEditorTracker.sharedTracker.isLocked = blacklisted;
        }

    }

}